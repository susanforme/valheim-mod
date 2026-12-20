using UnityEngine;
using AllInOne.Terrain.Caves.Digging;

namespace HarmonyLib
{
	internal class HarmonyPrefix : Attribute { }
	internal class HarmonyFinalizer : Attribute { }
}
namespace UnityEngine
{
	internal partial record struct Vector3
	{
		public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
		internal float sqrMagnitude => x*x + y*y + z*z;
		internal Vector3 normalized => this * (1f / MathF.Sqrt(sqrMagnitude));
	}
	internal static partial class Mathf
	{
		internal static int Max(int a, int b) => Math.Max(a, b);
		internal static float Max(float a, float b) => Math.Max(a, b);
		internal static int Clamp(int x, int a, int b) => Math.Clamp(x, a, b);
		internal static bool Approximately(float a, float b) => a == b;
		internal static int RoundToInt(float x) => (int)MathF.Round(x);
	}
	internal partial class GameObject { internal T GetComponent<T>() => default; }
}
internal class Character
{
	internal Transform m_eye => null;
	internal Transform transform = new();
	public static implicit operator bool(Character actor) => actor != null;
}
internal partial class Player
{
	internal ItemDrop.ItemData Equipped;
	internal ItemDrop.ItemData GetRightItem() => Equipped;
}
internal class ItemDrop
{
	internal class ItemData
	{
		internal class SharedData
		{
			internal GameObject m_spawnOnHitTerrain = new();
			internal bool m_useDurability => true;
			internal float m_useDurabilityDrain => 1;
			internal int m_maxStackSize => 10;
		}
		internal SharedData m_shared = new();
		internal float m_durability = 10;
		internal bool Dig = true;
	}
	internal ItemData m_itemData = new();
}
internal class Attack { }
internal class TerrainComp { }
internal class TerrainOp
{
	internal class Settings
	{
		internal bool m_level, m_square = false, m_raise = true, m_smooth, m_paintHeightCheck, m_paintCleared;
		internal float m_levelOffset = 0, m_levelRadius = 1, m_raiseRadius = 1, m_raiseDelta = -1,
			m_raisePower = 1, m_smoothRadius = 1, m_smoothPower = 1;
		internal Settings Copy() => (Settings)MemberwiseClone();
	}
	internal static bool m_forceDisableTerrainOps => false;
	internal Transform transform = new();
	internal Settings m_settings = new();
	internal GameObject m_spawnOnPlaced;
	internal float m_chanceToSpawn;
	internal int m_maxSpawned;
	internal bool m_spawnAtMaxLevelDepth;
}
internal static class Settings { internal static bool Ready => true; }
internal static class TerrainSettingsWire { internal static TerrainOp.Settings Copy(TerrainOp.Settings op) => op.Copy(); }
internal static class SearicaRemoveCompat
{
	internal static bool IsRemoveRequest(TerrainOp.Settings s) => false;
	internal static void RestoreSpot(Vector3 position) => throw new Exception();
}
namespace AllInOne.Terrain.Caves
{
	internal static class CaveSettings
	{
		internal static bool DiggingEnabled => true;
		internal static class UndergroundPainting { internal static bool IsOn() => true; }
	}
}
namespace AllInOne.Terrain.Caves.Digging
{
	internal struct DigProfile { }
	internal static class DigSettings
	{
		internal static bool IsDigTool(ItemDrop.ItemData item) => item?.Dig == true;
		internal static float CostFor(DigProfile profile) => 2;
		internal static float YieldMultiplier(DigProfile profile, float volume) => 1;
	}
	internal static class ToolLimits
	{
		internal static DigProfile Swing(ItemDrop.ItemData item) => default;
		internal static float Depth(ItemDrop.ItemData item) => 5;
	}
}
namespace AllInOne.Terrain.Caves.Voxels
{
	internal static partial class VoxelWorld
	{
		internal static int Permits, Digs, Grades;
		internal static bool Approved;
		internal static bool PermitSwing(Vector3 pos, GameObject prefab, Character actor, float noise,
			ItemDrop.ItemData weapon, ItemDrop.ItemData ammo, bool random, Vector3? direction) { ++Permits; return Approved; }
		internal static bool CarveAt(Vector3 pos, DigProfile profile, Vector3? direction, float toolDepthCap) { ++Digs; return true; }
		internal static float LastSwingPrunedVolume => 0;
		internal static bool IsCarvedGroundAt(Vector3 pos) => Carved;
		internal static bool IsCarvedZoneAt(Vector3 pos) => Carved;
		internal static bool HasSavedOpsAt(Vector3 pos) => Carved;
		internal static void FlattenAt(Vector3 pos, float radius, bool square) => ++Grades;
		internal static void RaiseAt(Vector3 pos, float radius, float delta, float power, bool square) => ++Grades;
		internal static void SmoothAt(Vector3 pos, float radius, float power) => ++Grades;
	}
}
