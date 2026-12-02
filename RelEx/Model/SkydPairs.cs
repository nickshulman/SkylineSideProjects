using System.Globalization;
using pwiz.SkylineAlgorithms.Chromatograms;
using pwiz.SkylineAlgorithms.Formats.Skyd;

namespace RelEx.Model
{
    /// <summary>
    /// Chromatogram pairs from a Skyline results file (.skyd) of a document with isotope-labeled
    /// precursors: for each peptide in each data file, the light precursor (the sample) and the
    /// heavy one (the reference).
    /// <para>
    /// The document (.sky) says which precursors to pair. A .skyd file on its own does not say
    /// which precursor carries which label, and files from older Skyline versions do not even say
    /// which peptide a precursor belongs to. So without the document, precursors (of the same
    /// peptide, when known) are paired in order of m/z when the heavier is between
    /// <see cref="MIN_LABEL_SHIFT"/> and <see cref="MAX_LABEL_SHIFT"/> above the lighter: the
    /// shift of a SILAC or 15N label at a common charge state. A precursor without a peptide is
    /// named by its m/z. Each precursor's chromatogram is the sum of its MS1 chromatograms, or of
    /// all its transitions when it has none, and the reference is put on the sample's times.
    /// </para>
    /// </summary>
    public static class SkydPairs
    {
        public const double MIN_LABEL_SHIFT = 0.9;
        public const double MAX_LABEL_SHIFT = 20;

        /// <summary>How far a chromatogram group's precursor m/z may be from the document's</summary>
        public const double MZ_TOLERANCE = 0.01;

        /// <summary>
        /// The pairs of a document's precursors (<see cref="SkylineDocument.ReadLabelPairs"/>) in
        /// each data file of its .skyd. A precursor's chromatograms are the group with the nearest
        /// m/z, preferring groups of the same peptide when the file records peptides.
        /// </summary>
        public static List<ChromatogramPair> Read(Stream stream, IReadOnlyList<LabelPair> labelPairs)
        {
            var skyd = SkydFile.Read(stream);
            var groupIds = skyd.GetGroupIds();
            var groupsByFile = skyd.GroupHeaders
                .Select(header => (Header: header, Id: header.TextIdIndex >= 0 ? groupIds[header.TextIdIndex] : null))
                .Where(group => group.Id?.QcTraceName == null && group.Header.NumTransitions > 0)
                .ToLookup(group => (int) group.Header.FileIndex);
            var pairs = new List<ChromatogramPair>();
            for (int fileIndex = 0; fileIndex < skyd.Files.Count; fileIndex++)
            {
                var groups = groupsByFile[fileIndex].ToList();
                foreach (var labelPair in labelPairs)
                {
                    var light = FindGroup(groups, labelPair.LightMz, labelPair.Peptide);
                    var heavy = FindGroup(groups, labelPair.HeavyMz, labelPair.Peptide);
                    if (light == null || heavy == null)
                    {
                        continue;
                    }
                    var pair = MakePair(skyd, stream, light.Value, heavy.Value);
                    if (pair != null)
                    {
                        pair.Peptide = labelPair.DisplayName;
                        pair.Protein = labelPair.Protein ?? string.Empty;
                        pair.FileName = FileName(skyd.Files[fileIndex].FilePath);
                        pairs.Add(pair);
                    }
                }
            }
            return pairs;
        }

        private static ChromGroupHeader? FindGroup(List<(ChromGroupHeader Header, SkydGroupId Id)> groups, double mz, string peptide)
        {
            var candidates = groups.Where(group => Math.Abs(group.Header.Precursor - mz) <= MZ_TOLERANCE).ToList();
            // The file's modified sequences may be written with other precision than the
            // document's, so a peptide that matches none of them does not rule them out
            var samePeptide = candidates.Where(group => group.Id?.Target?.ModifiedPeptideSequence == peptide).ToList();
            if (samePeptide.Count > 0)
            {
                candidates = samePeptide;
            }
            if (candidates.Count == 0)
            {
                return null;
            }
            return candidates.MinBy(group => Math.Abs(group.Header.Precursor - mz)).Header;
        }

        /// <summary>
        /// The pairs of a .skyd file on its own, guessing the labels from m/z (see the class
        /// description).
        /// </summary>
        public static List<ChromatogramPair> Read(Stream stream)
        {
            var skyd = SkydFile.Read(stream);
            var groupIds = skyd.GetGroupIds();
            var precursors = new List<(int FileIndex, string Peptide, ChromGroupHeader Header)>();
            foreach (var header in skyd.GroupHeaders)
            {
                var groupId = header.TextIdIndex >= 0 ? groupIds[header.TextIdIndex] : null;
                if (groupId?.QcTraceName == null && header.NumTransitions > 0)
                {
                    var target = groupId?.Target;
                    precursors.Add((header.FileIndex, target?.ModifiedPeptideSequence ?? target?.Name, header));
                }
            }
            var pairs = new List<ChromatogramPair>();
            foreach (var peptide in precursors.GroupBy(p => (p.FileIndex, p.Peptide)))
            {
                var byMz = peptide.OrderBy(p => p.Header.Precursor).ToList();
                for (int i = 0; i + 1 < byMz.Count; i++)
                {
                    var light = byMz[i].Header;
                    var heavy = byMz[i + 1].Header;
                    double shift = heavy.Precursor - light.Precursor;
                    if (shift < MIN_LABEL_SHIFT || shift > MAX_LABEL_SHIFT)
                    {
                        continue;
                    }
                    var pair = MakePair(skyd, stream, light, heavy);
                    if (pair != null)
                    {
                        pair.Peptide = peptide.Key.Peptide ??
                                       "m/z " + light.Precursor.ToString("0.000", CultureInfo.InvariantCulture);
                        pair.FileName = FileName(skyd.Files[peptide.Key.FileIndex].FilePath);
                        pairs.Add(pair);
                    }
                    // Each precursor in one pair only
                    i++;
                }
            }
            return pairs.OrderBy(pair => pair.Peptide).ThenBy(pair => pair.FileName).ToList();
        }

        /// <summary>
        /// The file name of a path Skyline recorded, usually a Windows path, which Path.GetFileName
        /// does not split in the browser. What follows a '?' (such as a sample in a multi-sample
        /// file) is not part of the name.
        /// </summary>
        private static string FileName(string path)
        {
            int query = path.IndexOf('?');
            if (query >= 0)
            {
                path = path.Substring(0, query);
            }
            return path.Substring(path.LastIndexOfAny(new[] { '/', '\\' }) + 1);
        }

        private static ChromatogramPair MakePair(SkydFile skyd, Stream stream, ChromGroupHeader light, ChromGroupHeader heavy)
        {
            var (lightTimes, lightIntensities) = SumChromatograms(skyd, stream, light);
            var (heavyTimes, heavyIntensities) = SumChromatograms(skyd, stream, heavy);
            if (lightTimes == null || heavyTimes == null)
            {
                return null;
            }
            var reference = ChromatogramInterpolation.Interpolate(heavyTimes, heavyIntensities, null, null, lightTimes, false)
                .Intensities;
            return new ChromatogramPair
            {
                Scans = Enumerable.Range(1, lightTimes.Length).ToArray(),
                Sample = lightIntensities.Select(value => (double) value).ToArray(),
                Reference = reference.Select(value => (double) value).ToArray(),
            };
        }

        private static (float[] Times, float[] Intensities) SumChromatograms(SkydFile skyd, Stream stream, ChromGroupHeader header)
        {
            var group = skyd.ReadChromatograms(stream, header).Interpolate();
            var transitions = skyd.GetTransitions(header);
            var indexes = Enumerable.Range(0, group.Chromatograms.Count)
                .Where(i => transitions[i].Source == ChromSource.ms1).ToList();
            if (indexes.Count == 0)
            {
                indexes = Enumerable.Range(0, group.Chromatograms.Count).ToList();
            }
            if (indexes.Count == 0)
            {
                return (null, null);
            }
            var times = group.Chromatograms[indexes[0]].Times;
            var sum = new float[times.Length];
            foreach (int i in indexes)
            {
                var intensities = group.Chromatograms[i].Intensities;
                for (int j = 0; j < sum.Length && j < intensities.Length; j++)
                {
                    sum[j] += intensities[j];
                }
            }
            return (times, sum);
        }
    }
}
