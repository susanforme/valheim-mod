using UnityEngine;

namespace BepInEx
{
    internal static class Paths { internal static string ConfigPath; }
}

namespace UnityEngine
{
    internal readonly record struct Vector3(float X, float Y, float Z);
}

namespace AllInOne
{
    internal static class LineNetwork { internal const int MaxPlans = 1024; }
    internal static class AllInOnePlugin
    {
        internal const string PluginName = "AllInOne";
        internal static class Log { internal static void LogWarning(string message) { } }
    }
    internal static class LineBoxes { internal static void Reset() { } }
    internal readonly record struct ZDOID(long User, uint Id);
    internal readonly record struct Vector2s(int X, int Y);
    internal static class ZDOVars { internal const int s_creator = 1; }
    internal record ZDO(ZDOID m_uid, int Hash, long Creator, Vector3 Position)
    {
        internal int GetPrefab() => Hash;
        internal long GetLong(int key) => Creator;
        internal Vector3 GetPosition() => Position;
        internal bool IsValid() => true;
    }

    internal sealed class ZDOMan
    {
        internal static readonly ZDOMan instance = new();
        internal readonly Dictionary<ZDOID, ZDO> Data = new();
        internal ZDO GetZDO(ZDOID id) => Data.GetValueOrDefault(id);
    }

    internal static class ZoneSystem
    {
        internal readonly record struct SectorIndex(int Index);
        internal static Vector2s GetZone(Vector3 v) => new((int)v.X / 64, (int)v.Z / 64);
    }

    internal static class WorldSectors
    {
        internal static void Fill(Vector2s sector, int extent, List<ZDO> output, HashSet<ZoneSystem.SectorIndex> seen) =>
            output.AddRange(ZDOMan.instance.Data.Values.Where(z => ZoneSystem.GetZone(z.Position) == sector));
    }

    internal sealed class ZPackage
    {
        private readonly MemoryStream stream;
        private readonly BinaryReader reader;
        private readonly BinaryWriter writer;
        internal ZPackage() { stream = new(); writer = new(stream); }
        internal ZPackage(byte[] bytes) { stream = new(bytes); reader = new(stream); }
        internal void Write(string value) => writer.Write(value);
        internal void Write(int value) => writer.Write(value);
        internal void Write(long value) => writer.Write(value);
        internal void Write(bool value) => writer.Write(value);
        internal void Write(Vector3 v) { writer.Write(v.X); writer.Write(v.Y); writer.Write(v.Z); }
        internal void Write(ZDOID id) { writer.Write(id.User); writer.Write(id.Id); }
        internal string ReadString() => reader.ReadString();
        internal long ReadLong() => reader.ReadInt64();
        internal int ReadInt() => reader.ReadInt32();
        internal bool ReadBool() => reader.ReadBoolean();
        internal Vector3 ReadVector3() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        internal ZDOID ReadZDOID() => new(reader.ReadInt64(), reader.ReadUInt32());
        internal byte[] GetArray() => stream.ToArray();
        internal int Size() => (int)stream.Length;
        internal int GetPos() => (int)stream.Position;
    }
}
