using UnityEngine;
namespace UnityEngine { readonly record struct Vector3(float X); }

record struct ZDOID(long Id);
enum ZDOVars { s_health, s_pvp, s_dead }
class ZDO(long id)
{
    public ZDOID m_uid = new(id);
    public float Health = 100;
    public bool Pvp, Dead;
    public float GetFloat(ZDOVars key, int fallback) => Health;
    public bool GetBool(ZDOVars key) => key == ZDOVars.s_dead ? Dead : Pvp;
}
class ZNetPeer(long id, float x)
{
    public readonly long Id = id;
    public readonly ZRpc m_rpc = new();
    public ZDOID m_characterID => Data.m_uid;
    public Vector3 Position = new(x);
    public ZDO Data = new(id);
}
class ZNet
{
    public static readonly ZNet instance = new();
    readonly List<ZNetPeer> peers = new();
    public List<ZNetPeer> GetPeers() => peers;
    public ZNetPeer Server;
    public bool IsServer() => Server == null;
    public ZNetPeer GetServerPeer() => Server;
    public long GetWorldUID() => 42;
}
class Player
{
    public static Player m_localPlayer => throw new Exception("Headless touched local player");
    public static implicit operator bool(Player p) => p != null;
    public Player m_nview => this;
    public bool IsValid() => true;
    public bool IsOwner() => true;
    public long GetPlayerID() => 0;
    public Player transform => this;
    public Vector3 position => default;
    public ZDO GetZDO() => throw new NotSupportedException();
}
static class WorldAccess
{
    public static bool RescueCharacter(ZNetPeer p, out long id, out Vector3 position, out ZDO data)
    {
        (id, position, data) = (p.Id, p.Position, p.Data);
        return ZNet.instance.GetPeers().Contains(p);
    }
    public static bool Within(Vector3 a, Vector3 b, int range) => Math.Abs(a.X - b.X) <= range;
}
class ZRpc
{
    public readonly List<byte[]> Inbox = new();
    public void Invoke(string _, ZPackage packet) => Inbox.Add(packet.Bytes());
}
static class PeerSession
{
    public static ZNetPeer GetClient(ZRpc rpc) => ZNet.instance.GetPeers().Find(p => p.m_rpc == rpc);
}
class ZPackage
{
    readonly MemoryStream stream;
    readonly BinaryReader read;
    readonly BinaryWriter write;
    public ZPackage(byte[] bytes = null)
    {
        stream = bytes == null ? new() : new(bytes);
        read = new(stream);
        write = new(stream);
    }
    public byte[] Bytes() => stream.ToArray();
    public int Size() => (int)stream.Length;
    public int GetPos() => (int)stream.Position;
    public void SetPos(int n) => stream.Position = n;
    public void Write(int value) => write.Write(value);
    public void Write(byte value) => write.Write(value);
    public void Write(long value) => write.Write(value);
    public void Write(ZDOID id) { Write(id.Id); Write(0); }
    public void Write(Vector3 point) { write.Write(point.X); Write(0); Write(0); }
    public int ReadInt() => read.ReadInt32();
    public long ReadLong() => read.ReadInt64();
    public byte ReadByte() => read.ReadByte();
    public ZDOID ReadZDOID() { var id = new ZDOID(ReadLong()); ReadInt(); return id; }
    public Vector3 ReadVector3() { float x = read.ReadSingle(); ReadInt(); ReadInt(); return new(x); }
}
namespace AllInOne.Networking
{
    static class WorldUpdates { public static bool Valid(Vector3 point) => float.IsFinite(point.X); }
}
static class Settings { public static bool Dedicated => true; }
class AllInOnePlugin
{
    public static AllInOnePlugin Log => new();
    public void LogError(string message) => throw new Exception(message);
}
static class FileHelpers { public enum FileSource { Local } }
static class Utils
{
    public static readonly DirectoryInfo Scratch = Directory.CreateTempSubdirectory("rescue-");
    public static string GetSaveDataPath(FileHelpers.FileSource _) => Scratch.FullName;
}
namespace AllInOne
{
static class RescueSettings
{
    internal class Option<T>(T value) { public T Value = value; }
    internal static readonly Option<bool> TeamRescue = new(true), InterruptOnDamage = new(false);
    internal static readonly Option<int> AllyRange = new(100), BleedoutSeconds = new(45),
        BleedoutMultiplier = new(10), RescueSeconds = new(4), RescueContributionPercent = new(50), WoundedSeconds = new(30);
}

}
