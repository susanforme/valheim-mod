using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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

    internal static IEnumerable<string> DictionaryNames()
    {
        foreach (ZipArchiveEntry entry in Archive.Value.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (name.StartsWith(DictionaryPrefix, StringComparison.Ordinal) &&
                name.EndsWith(".zh-cn.json", StringComparison.OrdinalIgnoreCase))
                yield return name.Substring(DictionaryPrefix.Length);
        }
    }

    internal static string ReadDictionary(string fileName)
    {
        using StreamReader reader = OpenDictionary(fileName);
        return reader.ReadToEnd();
    }

    internal static string ReadDictionaryTargetGuid(string fileName)
    {
        // Read only the metadata. The rest of the dictionary is parsed when its target loads.
        using var reader = new JsonTextReader(OpenDictionary(fileName));
        if (!reader.Read() || reader.TokenType != JsonToken.StartObject)
            return null;

        while (reader.Read() && reader.Depth > 0)
        {
            if (reader.TokenType != JsonToken.PropertyName)
                continue;
            bool isMetadata = (string)reader.Value == "meta";
            if (!reader.Read())
                break;
            if (isMetadata && reader.TokenType == JsonToken.StartObject)
                return (string)JObject.Load(reader)["targetGuid"];
            reader.Skip();
        }
        return null;
    }

    private static StreamReader OpenDictionary(string fileName)
    {
        string name = DictionaryPrefix + fileName;
        ZipArchiveEntry entry = Archive.Value.GetEntry(name) ?? Archive.Value.GetEntry(name.Replace('/', '\\'))
            ?? throw new InvalidDataException("缺少内置词典：" + fileName);
        return new StreamReader(entry.Open());
    }

    internal static void SyncConfigFiles(string configPath)
    {
        string root = Path.GetFullPath(configPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        foreach (ZipArchiveEntry entry in Archive.Value.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (!name.StartsWith(ConfigPrefix, StringComparison.Ordinal) ||
                name.StartsWith(DictionaryPrefix, StringComparison.Ordinal) || name.EndsWith("/", StringComparison.Ordinal))
                continue;

            string target = Path.GetFullPath(Path.Combine(root, name.Substring(ConfigPrefix.Length)));
            if (!target.StartsWith(root, StringComparison.Ordinal))
                throw new InvalidDataException("内置配置文件的路径无效：" + name);
            // Some mods read their translations from BepInEx/config themselves.
            bool translation = name.EndsWith(".Chinese.yml", StringComparison.OrdinalIgnoreCase) ||
                Path.GetExtension(name).ToLowerInvariant() is ".json" or ".loc" or ".txt";
            if (File.Exists(target) && !translation)
                continue;

            using Stream source = entry.Open();
            using var contents = new MemoryStream();
            source.CopyTo(contents);
            byte[] bundled = contents.ToArray();
            if (File.Exists(target) && File.ReadAllBytes(target).SequenceEqual(bundled))
                continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, bundled);
                if (translation && File.Exists(target))
                    File.Replace(temporary, target, null);
                else
                    File.Move(temporary, target);
            }
            catch (IOException) when (!translation && File.Exists(target))
            {
                // Another instance supplied the config first.
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
