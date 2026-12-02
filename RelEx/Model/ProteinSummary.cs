namespace RelEx.Model
{
    /// <summary>
    /// A protein's ratio from its peptides' ratios, as RelEx estimated it: an outlier removed with
    /// Dixon's Q-test, then the mean and standard deviation of the rest.
    /// </summary>
    public class ProteinSummary
    {
        // Critical Q at 95% confidence for 3 to 10 values (Rorabacher, Anal. Chem. 1991, 63, 139).
        // More than 10 values use the value for 10, which removes fewer outliers than a larger
        // table would.
        private static readonly double[] Q_CRITICAL = { 0.970, 0.829, 0.710, 0.625, 0.568, 0.526, 0.493, 0.466 };

        public string Protein { get; private set; }
        public int PeptideCount { get; private set; }
        public List<double> Ratios { get; private set; }
        public List<double> Outliers { get; private set; }
        public double Mean { get; private set; }
        public double StandardDeviation { get; private set; }

        /// <summary>
        /// The mean as a "factor change": the ratio when at least 1, otherwise -1/ratio, so that a
        /// two-fold decrease and a two-fold increase are the same distance from no change.
        /// </summary>
        public double FactorChange => Mean >= 1 ? Mean : -1 / Mean;

        public static List<ProteinSummary> Summarize(IEnumerable<ChromatogramPair> pairs, double normalization)
        {
            var summaries = new List<ProteinSummary>();
            foreach (var protein in pairs.GroupBy(pair => pair.ProteinKey))
            {
                var ratios = protein.Where(pair => pair.Result?.Ratio != null)
                    .Select(pair => pair.Result.Ratio.Value / normalization).ToList();
                if (ratios.Count == 0)
                {
                    continue;
                }
                var outliers = RemoveOutliers(ratios);
                double mean = ratios.Average();
                double sd = ratios.Count > 1
                    ? Math.Sqrt(ratios.Sum(ratio => (ratio - mean) * (ratio - mean)) / (ratios.Count - 1))
                    : double.NaN;
                summaries.Add(new ProteinSummary
                {
                    Protein = protein.Key,
                    PeptideCount = protein.Count(),
                    Ratios = ratios,
                    Outliers = outliers,
                    Mean = mean,
                    StandardDeviation = sd,
                });
            }
            return summaries.OrderBy(summary => summary.Protein).ToList();
        }

        /// <summary>The median of the peptide ratios, for normalizing them</summary>
        public static double MedianRatio(IEnumerable<ChromatogramPair> pairs)
        {
            var ratios = pairs.Where(pair => pair.Result?.Ratio != null).Select(pair => pair.Result.Ratio.Value)
                .OrderBy(ratio => ratio).ToList();
            if (ratios.Count == 0)
            {
                return 1;
            }
            int middle = ratios.Count / 2;
            return ratios.Count % 2 == 1 ? ratios[middle] : (ratios[middle - 1] + ratios[middle]) / 2;
        }

        /// <summary>
        /// Removes from ratios the value furthest from its neighbor, if its gap over the range
        /// exceeds the critical Q. Tests once: repeating the test on what is left removes more and
        /// more as the rest draws closer together. Returns what was removed.
        /// </summary>
        private static List<double> RemoveOutliers(List<double> ratios)
        {
            var removed = new List<double>();
            if (ratios.Count < 3)
            {
                return removed;
            }
            var sorted = ratios.OrderBy(ratio => ratio).ToList();
            double range = sorted[^1] - sorted[0];
            if (range <= 0)
            {
                return removed;
            }
            double lowGap = sorted[1] - sorted[0];
            double highGap = sorted[^1] - sorted[^2];
            double q = Math.Max(lowGap, highGap) / range;
            if (q > Q_CRITICAL[Math.Min(ratios.Count, 10) - 3])
            {
                double suspect = lowGap > highGap ? sorted[0] : sorted[^1];
                ratios.Remove(suspect);
                removed.Add(suspect);
            }
            return removed;
        }
    }
}
