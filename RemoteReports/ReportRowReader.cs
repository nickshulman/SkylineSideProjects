using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using pwiz.SkylineAlgorithms.Formats.Sky;

namespace RemoteReports;

/// <summary>
/// Streams a Skyline .sky document and produces the rows of the PRISM report (row source Transition,
/// sublist Results!*): one row per transition per peak, or a single row with empty result columns for
/// a transition with no peaks.
///
/// The document is read by ProteoWizard.SkylineAlgorithms' <see cref="SkyDocumentReader"/>. The work
/// is split the way Skyline's DocumentReader.PeptideProcessor splits it: one thread reads the XML, a
/// &lt;peptide&gt; at a time, and a pool of worker threads parses each peptide and turns it into rows.
/// The rows come back in document order. At most <c>4 × threads</c> peptides are in flight, so memory
/// stays bounded regardless of document size.
///
/// Not handled: small molecules (the reader skips &lt;molecule&gt;), crosslinked peptides (linked
/// peptides and crosslinkers are left out of Peptide and UnimodIds), and custom ion names.
/// </summary>
public static class ReportRowReader
{
    /// <summary>Yields each peptide's rows, in document order.</summary>
    /// <param name="skyStream">The .sky XML; read on a dedicated thread with blocking reads.</param>
    /// <param name="threadCount">The number of worker threads that make rows from peptides.</param>
    public static async IAsyncEnumerable<List<ReportRow>> ReadPeptideRowsAsync(Stream skyStream, int threadCount,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = cancel.Token;
        // The parser adds each peptide to both queues: workers take them from "work" in any order, and
        // the caller takes them from "ordered" in document order. "ordered" being bounded is what
        // keeps the parser from running ahead of the Parquet writer.
        var work = new BlockingCollection<PeptideWorkItem>();
        var ordered = Channel.CreateBounded<PeptideWorkItem>(new BoundedChannelOptions(Math.Max(16, threadCount * 4))
        {
            SingleReader = true,
            SingleWriter = true,
        });

        var parser = Task.Factory.StartNew(() => Parse(skyStream, work, ordered.Writer, token),
            token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var workers = Enumerable.Range(0, threadCount).Select(_ => Task.Factory.StartNew(() =>
        {
            foreach (var item in work.GetConsumingEnumerable(token))
                item.Run();
        }, token, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        try
        {
            await foreach (var item in ordered.Reader.ReadAllAsync(token))
                yield return await item.Rows.WaitAsync(token);
            // The parser completes "ordered" whether or not it succeeded; this rethrows its error, such
            // as a download failure or bad XML, after the rows before it have been handed out.
            await parser;
        }
        finally
        {
            // Stop everything on an early exit: a blocked parser or worker sees the cancellation. The
            // parser's stream keeps delivering data (or ends) until disposed, so this wait is short.
            cancel.Cancel();
            try
            {
                await Task.WhenAll(workers.Append(parser));
            }
            catch
            {
                // Already reported above, or a consequence of the cancellation.
            }
            work.Dispose();
        }
    }

    /// <summary>
    /// The report rows for one peptide. Rows are ordered by transition, then by replicate, and by
    /// document order within a replicate.
    /// </summary>
    public static List<ReportRow> GetRows(SkyPeptide peptide, SkyDocumentSettings settings)
    {
        var rows = new List<ReportRow>();
        var group = peptide.Group;
        string unimodIds = peptide.GetUnimodIdSequence(settings);
        foreach (var precursor in peptide.Precursors)
        {
            // The first precursor peak for each replicate, file and step
            var precursorPeaks = new Dictionary<SkyResultKey, SkyPrecursorPeak>();
            foreach (var precursorPeak in precursor.Peaks)
                precursorPeaks.TryAdd(precursorPeak.Key, precursorPeak);
            foreach (var transition in precursor.Transitions)
            {
                var row = new ReportRow
                {
                    Protein = group.DisplayName,
                    ProteinAccession = group.DisplayAccession,
                    ProteinGene = group.DisplayGene,
                    Peptide = peptide.Sequence,
                    PeptideModifiedSequenceUnimodIds = unimodIds,
                    PrecursorCharge = precursor.Charge,
                    PrecursorMz = precursor.PrecursorMz,
                    FragmentIon = transition.FragmentIon,
                    ProductCharge = transition.ProductCharge,
                    ProductMz = transition.ProductMz,
                };
                if (transition.Peaks.Count == 0)
                {
                    rows.Add(row);
                    continue;
                }
                // OrderBy is stable, keeping document order within a replicate
                foreach (var peak in transition.Peaks.OrderBy(p => p.Key.ReplicateIndex))
                {
                    var replicate = settings.Replicates[peak.Key.ReplicateIndex];
                    var file = replicate.Files[peak.Key.FileIndex];
                    var resultRow = row;
                    if (precursorPeaks.TryGetValue(peak.Key, out var precursorPeak))
                    {
                        resultRow.IsotopeDotProduct = precursorPeak.IsotopeDotProduct;
                        resultRow.DetectionQValue = precursorPeak.QValue;
                    }
                    resultRow.Area = peak.Area;
                    resultRow.Background = peak.Background;
                    resultRow.RetentionTime = peak.RetentionTime;
                    resultRow.StartTime = peak.StartTime;
                    resultRow.EndTime = peak.EndTime;
                    resultRow.Fwhm = peak.Fwhm;
                    resultRow.ShapeCorrelation = peak.ShapeCorrelation;
                    resultRow.Truncated = peak.Truncated;
                    resultRow.ReplicateName = replicate.Name;
                    resultRow.FileName = file.FileName;
                    resultRow.TicArea = file.TicArea;
                    resultRow.AcquiredTime = file.AcquiredTime;
                    rows.Add(resultRow);
                }
            }
        }
        return rows;
    }

    private static void Parse(Stream skyStream, BlockingCollection<PeptideWorkItem> work,
        ChannelWriter<PeptideWorkItem> ordered, CancellationToken token)
    {
        try
        {
            using var reader = new SkyDocumentReader(skyStream);
            foreach (var entry in reader.ReadPeptides())
            {
                var item = new PeptideWorkItem(entry);
                // Wait for room in "ordered" first, so that "work" never holds more than it does.
                ordered.WriteAsync(item, token).AsTask().GetAwaiter().GetResult();
                work.Add(item, token);
            }
        }
        finally
        {
            work.CompleteAdding();
            ordered.Complete();
        }
    }

    /// <summary>One peptide, waiting for a worker to turn it into rows.</summary>
    private sealed class PeptideWorkItem(SkyPeptideEntry entry)
    {
        private SkyPeptideEntry? _entry = entry;
        private readonly TaskCompletionSource<List<ReportRow>> _rows =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<List<ReportRow>> Rows => _rows.Task;

        public void Run()
        {
            try
            {
                _rows.SetResult(GetRows(_entry!.Parse(), _entry.Settings));
            }
            catch (Exception e)
            {
                _rows.SetException(e);
            }
            // The rows may wait a while for the writer; the XML is no longer needed.
            _entry = null;
        }
    }
}
