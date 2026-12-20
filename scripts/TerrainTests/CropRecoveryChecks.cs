using AllInOne.Flora;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

internal static class CropRecoveryChecks
{
	internal static void Run()
	{
		var sky = new Vector3(1, 3500, 2);
		var field = new Vector3(1, 13, 2);
		Heightmap.Map.m_collider.Elevation = 10;
		VoxelWorld.Carved = false;
		CropRecovery.Register("sapling_carrot", "carrot", 0);
		CropRecovery.Register("sapling_seedcarrot", "wildSeed", 0);
		var manager = ZDOMan.instance;
		void Load(string name = "sapling_carrot", long creator = 1, bool owner = true)
		{
			manager.Record = new() { Prefab = name, Creator = creator, Owner = owner, Point = sky };
			ZNetScene.instance.Crop.transform.position = sky;
			manager.Sent = 0;
			CropRecovery.AllInOne_QueueCrop(manager.Record, ZNetScene.instance.Crop, true);
		}
		void Advance(Vector3 saved, Vector3 live, int sends)
		{
			Time.time += 1f;
			CropRecovery.Tick();
			if (manager.Record.Point != saved || ZNetScene.instance.Crop.transform.position != live || manager.Sent != sends)
				throw new Exception("Wrong crop position or duplicate network write.");
		}

		Load();
		Heightmap.Map.m_doLateUpdate = 1;
		Advance(sky, sky, 0);
		Heightmap.Map.m_doLateUpdate = 0;
		Advance(field, field, 1);
		CropRecovery.AllInOne_QueueCrop(manager.Record, ZNetScene.instance.Crop, true);
		Advance(field, field, 1);
		Load(owner: false);
		Advance(sky, sky, 0);
		manager.Record.Point = field;
		Advance(field, field, 0);
		Load(owner: false);
		Advance(sky, sky, 0);
		manager.Record.Owner = true;
		Advance(field, field, 1);
		Load("carrot", 0);
		Advance(field, field, 1);
		Load("wildSeed", 0);
		Advance(sky, sky, 0);
		Load(creator: 0);
		Advance(sky, sky, 0);
		Load();
		Physics.Blocked = true;
		ZNetScene.instance.Searches = 0;
		for (int i = 1; i < 8; i++) CropRecovery.AllInOne_QueueCrop(manager.Record, ZNetScene.instance.Crop, true);
		Advance(sky, sky, 0);
		if (ZNetScene.instance.Searches != 1) throw new Exception("Repeated area scan for one farm in one tick.");
		Physics.Blocked = false;
		Load();
		Heightmap.Map.Cultivated = false;
		Advance(sky, sky, 0);
		Heightmap.Map.Cultivated = true;
		Load();
		WorldAccess.Allowed = false;
		Advance(sky, sky, 0);
		WorldAccess.Allowed = true;
		Load();
		VoxelWorld.Carved = true;
		Advance(sky, sky, 0);
		VoxelWorld.Carved = false;
		Load();
		CropRecovery.Reset();
		Advance(sky, sky, 0);
		Console.WriteLine("Loaded crop recovery, support, cultivation, permissions, owner changes and peer views passed.");
	}
}

namespace HarmonyLib
{
	internal class HarmonyPatch(Type target, string method) : Attribute { public string Name => target.Name + method; }
	internal class HarmonyPostfix : Attribute { }
}
namespace UnityEngine
{
	internal static class Time { internal static float time; }
	internal static partial class Mathf { internal static float Abs(float n) => Math.Abs(n); }
	internal class Transform
	{
		internal Vector3 position;
		internal Transform parent => null;
		public static implicit operator bool(Transform t) => t != null;
		internal bool IsChildOf(Transform other) => other == this;
	}
	internal partial class GameObject
	{
		internal Transform transform = new();
		public static implicit operator bool(GameObject o) => o != null;
	}
	internal static partial class Physics
	{
		internal static bool Blocked;
		internal static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float radius, Collider[] hits, int mask, QueryTriggerInteraction mode)
		{
			hits[0] = new() { transform = ZNetScene.instance.Crop.transform };
			if (Blocked) hits[1] = new();
			return Blocked ? 2 : 1;
		}
	}
}
internal static class StaticMembers { internal const int PlaceAnywhereHash = 1; }
internal static class ZDOVars { internal const int s_creator = 2; }
internal static class Hashes { internal static int GetStableHashCode(this string s) => s.GetHashCode(); }
internal static class WorldAccess
{
	internal static bool Allowed = true;
	internal static bool CanChange(Vector3 point, long id) => Allowed;
}
internal static class Location { internal static bool IsInsideNoBuildLocation(Vector3 point) => false; }
internal record struct Vector2s(int X, int Z);
internal class ZoneSystem
{
	internal static readonly ZoneSystem instance = new();
	public static implicit operator bool(ZoneSystem z) => z != null;
	internal static Vector2s GetZone(Vector3 position) => new(0, 0);
	internal bool IsZoneLoaded(Vector3 point) => true;
}
internal record struct ZDOID(int Id);
internal class ZDO
{
	internal ZDOID m_uid => new(1);
	internal string Prefab;
	internal bool Owner;
	internal long Creator;
	internal Vector3 Point;
	internal bool IsValid() => true;
	internal bool IsOwner() => Owner;
	internal bool GetBool(int key) => false;
	internal long GetLong(int key) => Creator;
	internal int GetPrefab() => Prefab.GetStableHashCode();
	internal Vector3 GetPosition() => Point;
	internal void SetPosition(Vector3 position) => Point = position;
}
internal class ZDOMan
{
	internal static readonly ZDOMan instance = new();
	internal ZDO Record;
	internal int Sent;
	internal void ForceSendZDO(ZDOID id) => Sent++;
	internal ZDO GetZDO(ZDOID id) => Record;
}
internal class ZNetScene
{
	internal static readonly ZNetScene instance = new();
	internal readonly GameObject Crop = new();
	internal int Searches;
	internal bool IsAreaReady(Vector3 point) { Searches++; return true; }
	internal GameObject FindInstance(ZDOID id) => Crop;
}
