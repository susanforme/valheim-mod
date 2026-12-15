using System.Collections.Generic;
using System.IO;
using System.Reflection;
using YamlDotNet.Serialization;

namespace ValheimCommon;

public static class EmbeddedFiles
{
    public static Stream Open(Assembly owner, string name, string missingMessage = null) =>
        owner.GetManifestResourceStream(name) ?? throw new FileNotFoundException(missingMessage ?? name, name);

    public static byte[] ReadBytes(Assembly owner, string name, string missingMessage = null)
    {
        using var input = Open(owner, name, missingMessage);
        using var output = new MemoryStream();
        input.CopyTo(output);
        return output.ToArray();
    }

    public static Dictionary<string, string> ReadWords(Assembly owner, string name)
    {
        using var reader = new StreamReader(Open(owner, name));
        return new DeserializerBuilder().Build().Deserialize<Dictionary<string, string>>(reader);
    }
}
