using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace ValheimCN;

internal static class EmbeddedAssets
{
    private const string ArchiveName = "ValheimCN.Assets.zip";
    private const string ConfigPrefix = "config/";
    private const string PreviousDictionariesEntry = "superseded-dictionaries.sha256";

    internal static void SeedMissing(string configPath)
    {
        using Stream stream = typeof(EmbeddedAssets).Assembly.GetManifestResourceStream(ArchiveName)
            ?? throw new InvalidDataException("找不到内置的 ValheimCN 资源包。");
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var previousDictionaries = ReadPreviousDictionaries(archive);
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
            string? previousHash = null;
            if (File.Exists(target) &&
                (!previousDictionaries.TryGetValue(name, out previousHash) || !MatchesHash(target, previousHash)))
                continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            // A failed copy must not leave a partial file that would be mistaken for a user override.
            string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (Stream source = entry.Open())
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                    source.CopyTo(output);

                if (previousHash != null)
                {
                    // A local edit made during extraction still takes precedence.
                    if (MatchesHash(target, previousHash))
                        File.Replace(temporary, target, null);
                    continue;
                }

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

    private static Dictionary<string, string> ReadPreviousDictionaries(ZipArchive archive)
    {
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        ZipArchiveEntry? entry = archive.GetEntry(PreviousDictionariesEntry);
        if (entry == null)
            return hashes;

        using var reader = new StreamReader(entry.Open());
        while (reader.ReadLine() is string line)
        {
            int separator = line.IndexOf("  ", StringComparison.Ordinal);
            if (separator != 64)
                throw new InvalidDataException("旧版内置词典的 SHA-256 记录无效。");
            hashes.Add(line.Substring(separator + 2), line.Substring(0, separator));
        }
        return hashes;
    }

    private static bool MatchesHash(string path, string expected)
    {
        try
        {
            using var input = File.OpenRead(path);
            using var sha = SHA256.Create();
            string actual = BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }
}
