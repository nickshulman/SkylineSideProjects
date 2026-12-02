using System.Globalization;
using System.Xml;

namespace RelEx.Model
{
    /// <summary>
    /// A light precursor and a labeled one of the same peptide and charge, from a Skyline document
    /// (.sky): what RelEx correlates, and what to look for in the document's .skyd.
    /// </summary>
    public class LabelPair
    {
        public string Protein { get; set; }
        /// <summary>The light precursor's modified sequence</summary>
        public string Peptide { get; set; }
        public int Charge { get; set; }
        /// <summary>The labeled precursor's isotope label, such as "heavy"</summary>
        public string Label { get; set; }
        public double LightMz { get; set; }
        public double HeavyMz { get; set; }
        /// <summary>The name to show: the peptide, with the label when the peptide has more than one</summary>
        public string DisplayName { get; set; }
    }

    /// <summary>
    /// Reads the proteins, peptides and precursors of a Skyline document (.sky), in any of its
    /// format versions: whether a precursor is light or carries an isotope label, and its m/z.
    /// Small molecules are skipped.
    /// </summary>
    public static class SkylineDocument
    {
        private const string LIGHT = "light";

        private class Precursor
        {
            public int PeptideIndex;
            public string Protein;
            public string Peptide;
            public int Charge;
            public string Label;
            public double Mz = double.NaN;
        }

        public static List<LabelPair> ReadLabelPairs(Stream stream)
        {
            var precursors = ReadPrecursors(stream);
            var pairs = new List<LabelPair>();
            foreach (var peptide in precursors.GroupBy(p => (p.PeptideIndex, p.Charge)))
            {
                var light = peptide.FirstOrDefault(p => p.Label == LIGHT);
                if (light == null)
                {
                    continue;
                }
                var labeled = peptide.Where(p => p.Label != LIGHT).ToList();
                foreach (var heavy in labeled)
                {
                    pairs.Add(new LabelPair
                    {
                        Protein = light.Protein,
                        Peptide = light.Peptide,
                        Charge = light.Charge,
                        Label = heavy.Label,
                        LightMz = light.Mz,
                        HeavyMz = heavy.Mz,
                        DisplayName = labeled.Count > 1 ? $"{light.Peptide} ({heavy.Label})" : light.Peptide,
                    });
                }
            }
            return pairs;
        }

        private static List<Precursor> ReadPrecursors(Stream stream)
        {
            var precursors = new List<Precursor>();
            var settings = new XmlReaderSettings { IgnoreWhitespace = true, IgnoreComments = true, DtdProcessing = DtdProcessing.Ignore };
            using var reader = XmlReader.Create(stream, settings);
            string protein = null;
            string peptide = null;
            int peptideIndex = 0;
            Precursor current = null;

            void Finish()
            {
                if (current != null && !double.IsNaN(current.Mz))
                {
                    precursors.Add(current);
                }
                current = null;
            }

            reader.MoveToContent();
            while (!reader.EOF)
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    switch (reader.Name)
                    {
                        case "protein":
                        case "peptide_list":
                            protein = reader.GetAttribute("name") ?? reader.GetAttribute("label_name");
                            break;
                        case "peptide":
                            peptideIndex++;
                            peptide = reader.GetAttribute("modified_sequence") ?? reader.GetAttribute("sequence");
                            break;
                        case "molecule":
                            peptide = null;
                            break;
                        case "precursor" when peptide != null:
                            Finish();
                            current = new Precursor
                            {
                                PeptideIndex = peptideIndex,
                                Protein = protein,
                                Peptide = peptide,
                                Charge = int.TryParse(reader.GetAttribute("charge"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int charge) ? charge : 0,
                                Label = reader.GetAttribute("isotope_label") ?? LIGHT,
                            };
                            // Older documents have the m/z only in each transition (below)
                            if (double.TryParse(reader.GetAttribute("precursor_mz"), NumberStyles.Float, CultureInfo.InvariantCulture, out double mz))
                            {
                                current.Mz = mz;
                            }
                            // The light precursor's modified sequence is the peptide's in older documents
                            if (current.Label == LIGHT && reader.GetAttribute("modified_sequence") is { } modifiedSequence)
                            {
                                current.Peptide = modifiedSequence;
                            }
                            if (reader.IsEmptyElement)
                            {
                                Finish();
                            }
                            break;
                        case "precursor_mz" when current != null && double.IsNaN(current.Mz):
                            if (double.TryParse(reader.ReadElementContentAsString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double transitionMz))
                            {
                                current.Mz = transitionMz;
                            }
                            // ReadElementContentAsString has moved to the next node
                            continue;
                    }
                }
                else if (reader.NodeType == XmlNodeType.EndElement)
                {
                    switch (reader.Name)
                    {
                        case "precursor":
                            Finish();
                            break;
                        case "peptide":
                            Finish();
                            peptide = null;
                            break;
                    }
                }
                reader.Read();
            }
            return precursors;
        }
    }
}
