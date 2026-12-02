namespace RelEx.Model
{
    /// <summary>
    /// Simulated chromatogram pairs for trying RelEx without data: unlabeled yeast mixed about
    /// 2.4:1 with a 15N-labeled standard, as in the paper's Figure 3. The five peptides of the
    /// paper's figures are there, each with its trouble: an interference (TVMIAAHGNSLR) and a
    /// deuterium-labeled ICAT pair whose standard elutes two scans early. The other sequences are
    /// random, and every chromatogram is made up.
    /// </summary>
    public static class SimulatedData
    {
        public const string FILE_NAME = "Simulated 2.4 to 1.chr";
        private const int SCAN_COUNT = 100;
        private const double TRUE_RATIO = 2.4;

        public static List<ChromatogramPair> Create()
        {
            var random = new Random(2003);
            var pairs = new List<ChromatogramPair>
            {
                Simulate(random, "SKEWFQLDDEDFDLLNK", "FAS1", 2.312, 0.08),
                Simulate(random, "GVEVVLPVDFIIADAFSADANTK", "PGK1", 2.413, 0.02),
                Simulate(random, "TVMIAAHGNSLR", "GPM1", TRUE_RATIO, 0.05, interference: true),
                Simulate(random, "VINDAFGIEEGLMTTVHSLTATQK", "TDH3", TRUE_RATIO, 0.03),
                Simulate(random, "VNLDTDCICATQYAYLTGIR", "ICAT", 1.0, 0.03, shift: -2),
            };
            var paperProteins = pairs.Select(pair => pair.Protein).ToHashSet();
            foreach (var protein in new[] { "FAS1", "PGK1", "GPM1", "TDH3", "TSA1", "SSA1", "ADH1", "ENO2" })
            {
                // The other proteins have their own responses, as in the paper's Figure 7
                double response = paperProteins.Contains(protein) ? 1 : Math.Exp(0.25 * Normal(random));
                int count = random.Next(4, 9);
                for (int i = 0; i < count; i++)
                {
                    double ratio = TRUE_RATIO * response * Math.Exp(0.12 * Normal(random));
                    if (i == 0 && protein == "SSA1")
                    {
                        // An outlier for Dixon's Q-test
                        ratio *= 3;
                    }
                    pairs.Add(Simulate(random, RandomPeptide(random), protein, ratio, 0.02 + 0.08 * random.NextDouble(),
                        interference: random.NextDouble() < 0.08));
                }
            }
            return pairs.OrderBy(pair => pair.Protein).ToList();
        }

        private static ChromatogramPair Simulate(Random random, string peptide, string protein, double ratio,
            double noiseLevel, bool interference = false, int shift = 0)
        {
            double referenceHeight = Math.Pow(10, 5 + 3 * random.NextDouble());
            double background = referenceHeight * (0.01 + 0.05 * random.NextDouble());
            double apex = 40 + 20 * random.NextDouble();
            double width = 1.5 + 2 * random.NextDouble();
            double tailing = 1 + random.NextDouble();
            int firstScan = 1000 + random.Next(20000);
            var sample = new double[SCAN_COUNT];
            var reference = new double[SCAN_COUNT];
            for (int i = 0; i < SCAN_COUNT; i++)
            {
                double referenceShape = Shape(i - shift, apex, width, tailing);
                double sampleShape = Shape(i, apex, width, tailing);
                reference[i] = Noisy(random, background + referenceHeight * referenceShape, referenceHeight * noiseLevel);
                sample[i] = Noisy(random, background * 1.3 + ratio * referenceHeight * sampleShape, referenceHeight * noiseLevel);
            }
            if (interference)
            {
                // Something isobaric with the standard elutes on the side of the peak
                double interferenceApex = apex + 2.5 * width;
                for (int i = 0; i < SCAN_COUNT; i++)
                {
                    reference[i] += 8 * referenceHeight * Shape(i, interferenceApex, 1.2, 1);
                }
            }
            // A few unrelated peaks elsewhere
            for (int k = 0; k < 3; k++)
            {
                double otherApex = random.Next(SCAN_COUNT);
                if (Math.Abs(otherApex - apex) < 12)
                {
                    continue;
                }
                double otherHeight = referenceHeight * 0.4 * random.NextDouble();
                var target = random.Next(2) == 0 ? sample : reference;
                for (int i = 0; i < SCAN_COUNT; i++)
                {
                    target[i] += otherHeight * Shape(i, otherApex, 1.5, 1);
                }
            }
            return new ChromatogramPair
            {
                Peptide = peptide,
                Protein = protein,
                FileName = FILE_NAME,
                Scans = Enumerable.Range(firstScan, SCAN_COUNT).ToArray(),
                Sample = sample,
                Reference = reference,
                MsMsScan = firstScan + (int) Math.Round(apex + 3 * Normal(random)),
            };
        }

        /// <summary>A Gaussian peak with a longer tail after its apex</summary>
        private static double Shape(double x, double apex, double width, double tailing)
        {
            double sigma = x < apex ? width : width * tailing;
            return Math.Exp(-0.5 * Math.Pow((x - apex) / sigma, 2));
        }

        private static double Noisy(Random random, double value, double noise)
        {
            return Math.Max(0, value + noise * Normal(random) + 0.05 * Math.Sqrt(value) * Normal(random));
        }

        private static double Normal(Random random)
        {
            return Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
        }

        private static string RandomPeptide(Random random)
        {
            const string aminoAcids = "ACDEFGHILMNPQSTVWY";
            var chars = Enumerable.Range(0, random.Next(7, 20)).Select(_ => aminoAcids[random.Next(aminoAcids.Length)]);
            return new string(chars.ToArray()) + (random.Next(2) == 0 ? "K" : "R");
        }
    }
}
