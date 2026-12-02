using System.Globalization;

namespace RelEx.Model
{
    /// <summary>
    /// A tab-delimited file of chromatogram pairs, in the spirit of the .chr files EXTRACT-CHRO
    /// wrote for RelEx (not their exact layout). A line "P, peptide, protein, MS/MS scan" starts a
    /// pair, and each line after it is "scan, sample intensity, reference intensity". A file of
    /// only data lines is one pair named after the file. Lines starting with # are comments.
    /// </summary>
    public static class ChrFile
    {
        public static List<ChromatogramPair> Read(TextReader reader, string fileName)
        {
            var pairs = new List<ChromatogramPair>();
            ChromatogramPair current = null;
            var scans = new List<int>();
            var sample = new List<double>();
            var reference = new List<double>();
            int lineNumber = 0;

            void Finish()
            {
                if (current != null && scans.Count > 0)
                {
                    current.Scans = scans.ToArray();
                    current.Sample = sample.ToArray();
                    current.Reference = reference.ToArray();
                    pairs.Add(current);
                }
                scans.Clear();
                sample.Clear();
                reference.Clear();
            }

            string line;
            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                {
                    continue;
                }
                var fields = line.Split('\t');
                if (fields[0] == "P")
                {
                    Finish();
                    current = new ChromatogramPair
                    {
                        Peptide = Field(fields, 1) ?? Path.GetFileNameWithoutExtension(fileName),
                        Protein = Field(fields, 2) ?? string.Empty,
                        MsMsScan = int.TryParse(Field(fields, 3), NumberStyles.Integer, CultureInfo.InvariantCulture, out int msms) ? msms : null,
                        FileName = fileName,
                    };
                    continue;
                }
                if (fields.Length < 3 ||
                    !int.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int scan) ||
                    !double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double sampleIntensity) ||
                    !double.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double referenceIntensity))
                {
                    if (lineNumber == 1)
                    {
                        // A header line
                        continue;
                    }
                    throw new FormatException($"Line {lineNumber} of {fileName} is not \"scan, sample, reference\": {line}");
                }
                current ??= new ChromatogramPair { Peptide = Path.GetFileNameWithoutExtension(fileName), FileName = fileName };
                scans.Add(scan);
                sample.Add(sampleIntensity);
                reference.Add(referenceIntensity);
            }
            Finish();
            return pairs;
        }

        private static string Field(string[] fields, int index)
        {
            return index < fields.Length && !string.IsNullOrWhiteSpace(fields[index]) ? fields[index].Trim() : null;
        }
    }
}
