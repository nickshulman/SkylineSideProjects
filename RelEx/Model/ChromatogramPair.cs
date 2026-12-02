using pwiz.SkylineAlgorithms.Chromatograms;

namespace RelEx.Model
{
    /// <summary>
    /// A peptide's chromatogram (the sample) and its isotope-labeled internal standard's (the
    /// reference), point for point, with the ratio RelEx finds between them.
    /// </summary>
    public class ChromatogramPair
    {
        public string Peptide { get; set; }
        /// <summary>The protein locus or gene; empty when not known</summary>
        public string Protein { get; set; } = string.Empty;
        /// <summary>The data file the chromatograms came from, when known</summary>
        public string FileName { get; set; }
        public int[] Scans { get; set; }
        public double[] Sample { get; set; }
        public double[] Reference { get; set; }
        /// <summary>The scan of the MS/MS spectrum that identified the peptide, when known</summary>
        public int? MsMsScan { get; set; }
        /// <summary>A peak the user dragged out, first and last point; null for the one RelEx finds</summary>
        public (int Start, int End)? ManualPeak { get; set; }
        public IonCurrentRatio Result { get; private set; }

        /// <summary>The proteins summary groups by protein, or by peptide when the protein is unknown</summary>
        public string ProteinKey => string.IsNullOrEmpty(Protein) ? Peptide : Protein;

        public void Calculate(IonCurrentRatioCalculator calculator)
        {
            if (ManualPeak.HasValue)
            {
                Result = calculator.CalculateInRange(Sample, Reference, ManualPeak.Value.Start, ManualPeak.Value.End);
            }
            else
            {
                Result = calculator.Calculate(Sample, Reference, MsMsIndex);
            }
        }

        private int? MsMsIndex
        {
            get
            {
                if (!MsMsScan.HasValue || Scans.Length == 0)
                {
                    return null;
                }
                int nearest = 0;
                for (int i = 1; i < Scans.Length; i++)
                {
                    if (Math.Abs(Scans[i] - MsMsScan.Value) < Math.Abs(Scans[nearest] - MsMsScan.Value))
                    {
                        nearest = i;
                    }
                }
                return nearest;
            }
        }
    }
}
