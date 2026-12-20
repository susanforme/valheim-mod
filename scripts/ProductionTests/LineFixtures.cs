namespace AllInOne;

internal static class LineSettings
{
    internal static bool Active = true;
}
internal static class LineNetwork
{
    internal static bool Ready = true;
    internal static bool TryReadNode(ZPackage packet, out ZDOID id) => (id = packet.ReadZDOID()) != default;
}
internal static class BaseDetection
{
    internal static BaseCoverage MembershipAt(UnityEngine.Vector3 point) => new();
}

internal sealed class ZPackage
{
    internal readonly Queue<object> Data = new();
    public byte[] GetArray() => BitConverter.GetBytes((int)Data.Peek());
    public int Size() => Data.Sum(v => v is ZDOID ? 12 : v is long ? 8 : 4);
    public int GetPos() => 0;
    public void Write(object value) => Data.Enqueue(value);
    public string ReadString() => (string)Data.Dequeue();
    public ZDOID ReadZDOID() => (ZDOID)Data.Dequeue();
    public int ReadInt() => (int)Data.Dequeue();
    public long ReadLong() => (long)Data.Dequeue();
    public bool ReadBool() => (bool)Data.Dequeue();
}
