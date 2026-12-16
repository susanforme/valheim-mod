using UnityEngine;
using static Recorder;

static class Recorder
{
	internal static readonly List<string> Calls = new();
}

class Player : Entity
{
	public static readonly Player m_localPlayer = new();
	public bool Moving;
	public bool IsTeleporting() => Moving;
	public bool IsDead() => false;
	public ZDOID GetZDOID() => new(1);
}

namespace UnityEngine
{
	readonly record struct Vector3(float x, float y, float z)
	{
		public float sqrMagnitude => x*x + y*y + z*z;
		public static float Distance(Vector3 a, Vector3 b) => MathF.Sqrt((a-b).sqrMagnitude);
		public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
	}
	static class Mathf { public static float Abs(float n) => Math.Abs(n); }
	static class Time { public static float unscaledTime => 0; }
	struct Quaternion;
}
namespace HarmonyLib
{
	class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) { } }
	class HarmonyPriority : Attribute { public HarmonyPriority(int order) { } }
	static class Priority { public const int Last = 0; }
}
class TeleportWorld;
class Minimap
{
	internal class PinData;
	internal enum PinType { Icon4 }
	internal enum MapMode { Large }
	internal MapMode m_mode => MapMode.Large;
	internal static Minimap instance => null;
}
static class PortalMap
{
	internal static int Opened;
	internal static bool Available => true;
	internal static bool ConsumeMapActions => false;
	internal static bool Active => false;
	internal static bool FilterLocked => false;
	internal static void Click(bool center = false) { }
	internal static void Cancel(bool closeMap) { }
	internal static void Open(TeleportWorld source, Player player) => ++Opened;
}
namespace TeleportCreatures
{
	static class CreatureDeparture
	{
		internal static bool Block;
		internal static bool Prepare(Player player, out PortalTransitionState.DirectTeleportCapture state)
		{
			state = default;
			Calls.Add("creature prepare");
			return !Block;
		}
		internal static void Accept(Player player, PortalTransitionState.DirectTeleportCapture state) => Calls.Add("creature accept");
	}
	static class PortalTransitionState
	{
		internal struct DirectTeleportCapture;
		internal static void EndDirectTeleport() => Calls.Add("creature clear");
	}
}
namespace AllInOne.Vehicles.Carts
{
	static class CartDeparture
	{
		internal struct TeleportCartState;
		internal static bool Block;
		internal static bool Prepare(Player player, Vector3 pos, Quaternion rot, out TeleportCartState state)
		{
			state = default;
			Calls.Add("cart prepare");
			return !Block;
		}
		internal static void Accept(Player player, Vector3 pos, Quaternion rot, TeleportCartState state) => Calls.Add("cart accept");
		internal static void Clear() => Calls.Add("cart clear");
	}
}
namespace AllInOne.Vehicles.Boats
{
	static class BoatTransport
	{
		internal static void RecordNativeResult(Player player, Vector3 pos, Quaternion rot, bool started)
			=> Calls.Add(started ? "boat accept" : "boat reject");
	}
}
namespace QuickTeleport.Patches
{
	static class TransitTiming
	{
		internal static void Start(Player player, bool distant) => Calls.Add("timer accept");
	}
}

namespace QuickTeleport
{
	static class QuickTeleportPlugin
	{
		internal static bool DiagnosticsEnabled;
	}
}
