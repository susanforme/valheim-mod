namespace AllInOne;

internal static class LineSettings
{
    internal static bool Active = true;
    internal static readonly BepInEx.Configuration.ConfigEntry<float> Range = new(10);
}
internal static class LineNetwork { internal static bool Ready = true; }
internal static class BaseDetection
{
    internal static BaseCoverage MembershipAt(UnityEngine.Vector3 point) => new();
}

internal sealed class ZPackage
{
    internal readonly Queue<object> Data = new();
    public void Write(object value) => Data.Enqueue(value);
    public string ReadString() => (string)Data.Dequeue();
    public ZDOID ReadZDOID() => (ZDOID)Data.Dequeue();
    public int ReadInt() => (int)Data.Dequeue();
    public long ReadLong() => (long)Data.Dequeue();
    public bool ReadBool() => (bool)Data.Dequeue();
}
