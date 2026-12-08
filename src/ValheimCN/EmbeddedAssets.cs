using System;
using System.IO;
using System.IO.Compression;

namespace ValheimCN;

internal static class EmbeddedAssets
{
    private const string ArchiveName = "ValheimCN.Assets.zip";
    private const string ConfigPrefix = "config/";
    private const string DictionaryPrefix = ConfigPrefix + "ValheimCN/";

    private static readonly Lazy<ZipArchive> Archive = new Lazy<ZipArchive>(() =>
    {
        Stream stream = typeof(EmbeddedAssets).Assembly.GetManifestResourceStream(ArchiveName)
            ?? throw new InvalidDataException("找不到内置的 ValheimCN 资源包。");
        return new ZipArchive(stream, ZipArchiveMode.Read);
    });

    internal static string ReadDictionary(string fileName)
    {
        try
        {
            string name = DictionaryPrefix + fileName;
            ZipArchiveEntry entry = Archive.Value.GetEntry(name) ?? Archive.Value.GetEntry(name.Replace('/', '\\'));
            if (entry == null)
                return null;

            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        }
        catch (InvalidDataException)
        {
            // An unavailable archive should not prevent an installed dictionary from loading.
            return null;
        }
    }

    internal static void SeedMissing(string configPath)
    {
        string root = Path.GetFullPath(configPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        foreach (ZipArchiveEntry entry in Archive.Value.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (!name.StartsWith(ConfigPrefix, StringComparison.Ordinal) || name.EndsWith("/", StringComparison.Ordinal))
                continue;

            string target = Path.GetFullPath(Path.Combine(root, name.Substring(ConfigPrefix.Length)));
            if (!target.StartsWith(root, StringComparison.Ordinal))
                throw new InvalidDataException("内置配置文件的路径无效：" + name);
            if (File.Exists(target))
                continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            // A failed copy must not leave a partial file that would be mistaken for a user override.
            string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (Stream source = entry.Open())
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                    source.CopyTo(output);

                try
                {
                    File.Move(temporary, target);
                }
                catch (IOException) when (File.Exists(target))
                {
                    // Another instance supplied the file first.
                }
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
