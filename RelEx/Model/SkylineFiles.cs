using System.IO.Compression;

namespace RelEx.Model
{
    /// <summary>
    /// Chromatogram pairs from the files of a Skyline document, as the user chose them: the
    /// document (.sky) and its results (.skyd), a .sky.zip with both (File > Share in Skyline),
    /// or a .skyd on its own, whose labels are guessed from m/z.
    /// </summary>
    public static class SkylineFiles
    {
        public static List<ChromatogramPair> Read(IReadOnlyList<(string Name, byte[] Bytes)> chosen)
        {
            var files = new List<(string Name, byte[] Bytes)>();
            foreach (var file in chosen)
            {
                if (file.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    files.AddRange(Unzip(file.Bytes));
                }
                else
                {
                    files.Add(file);
                }
            }
            var sky = First(files, ".sky");
            var skyd = First(files, ".skyd");
            if (skyd == null)
            {
                throw new InvalidDataException(sky == null
                    ? "Choose a Skyline document (.sky) and its results (.skyd), or a .sky.zip"
                    : $"Choose {Path.GetFileNameWithoutExtension(sky.Value.Name)}.skyd with the document: it has the chromatograms");
            }
            if (sky == null)
            {
                return SkydPairs.Read(new MemoryStream(skyd.Value.Bytes));
            }
            var labelPairs = SkylineDocument.ReadLabelPairs(new MemoryStream(sky.Value.Bytes));
            if (labelPairs.Count == 0)
            {
                throw new InvalidDataException("The document has no peptides with both a light and an isotope-labeled precursor");
            }
            return SkydPairs.Read(new MemoryStream(skyd.Value.Bytes), labelPairs);
        }

        private static IEnumerable<(string Name, byte[] Bytes)> Unzip(byte[] bytes)
        {
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            var entries = new List<(string, byte[])>();
            foreach (var entry in zip.Entries)
            {
                if (entry.Name.EndsWith(".sky", StringComparison.OrdinalIgnoreCase) ||
                    entry.Name.EndsWith(".skyd", StringComparison.OrdinalIgnoreCase))
                {
                    using var stream = entry.Open();
                    var memory = new MemoryStream();
                    stream.CopyTo(memory);
                    entries.Add((entry.Name, memory.ToArray()));
                }
            }
            return entries;
        }

        /// <summary>The first file with the extension (a Skyline zip has one of each)</summary>
        private static (string Name, byte[] Bytes)? First(List<(string Name, byte[] Bytes)> files, string extension)
        {
            foreach (var file in files)
            {
                if (file.Name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }
            return null;
        }
    }
}
