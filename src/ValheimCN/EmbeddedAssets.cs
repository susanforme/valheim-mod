using System;
using System.IO;
using System.IO.Compression;

namespace ValheimCN;

internal static class EmbeddedAssets
{
    private const string ArchiveName = "ValheimCN.Assets.zip";
    private const string ConfigPrefix = "config/";

    internal static void SeedMissing(string configPath)
    {
        using Stream stream = typeof(EmbeddedAssets).Assembly.GetManifestResourceStream(ArchiveName)
            ?? throw new InvalidDataException("找不到内置的 ValheimCN 资源包。");
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        string root = Path.GetFullPath(configPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        foreach (ZipArchiveEntry entry in archive.Entries)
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
