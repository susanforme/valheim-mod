using UnityEngine;
using static Recorder;

static class Recorder
{
	internal static readonly List<string> Calls = new();
}

class Player
{
	public static readonly Player m_localPlayer = new();
	public bool Moving;
	public bool IsTeleporting() => Moving;
}

namespace UnityEngine
{
	struct Vector3;
	struct Quaternion;
}
namespace HarmonyLib
{
	class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) { } }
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
