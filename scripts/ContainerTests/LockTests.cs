using AllInOne;
using MultiUser = AllInOne.MultiUser;
using System;
using System.Reflection;
using AllInOne.Logistics;

// Compile the production Harmony adapter against minimal event recorders. Exercise
// its routing and side effects, not a duplicate implementation of the policy.
internal static class LockTests
{
	internal static void Run()
	{
		VerifyHandoff();
		VerifyLease();
		foreach (string name in new[] { "Open", "Stack", "TakeAll" })
		{
			var method = typeof(MultiUser.ChestRequests).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
			foreach (bool cancelled in new[] { true, false })
			foreach (bool owner in new[] { true, false })
			foreach (bool reserved in new[] { true, false })
			foreach (bool vehicle in new[] { true, false })
			{
				var box = new Container();
				var view = box.m_nview;
				view.Owner = owner;
				LogisticsModule.Lease = reserved;
				VehicleAccess.Moving = vehicle;
				MultiUser.ChestModule.Calls = 0;
				var args = Array.ConvertAll(method.GetParameters(), p => p.Name switch
				{
					"__instance" => (object)box,
					"uid" => 42L,
					"playerID" => 99L,
					"__runOriginal" => !cancelled,
					_ => throw new Exception(p.Name)
				});
				bool run = (bool)method.Invoke(null, args);
				int refused = !cancelled && owner && (reserved || vehicle) ? 1 : 0;
				bool free = !cancelled && !reserved && !vehicle;
				int shared = free && owner ? 1 : 0;
				if (view.Replies != refused || MultiUser.ChestModule.Calls != shared ||
					run != (free && !owner) || (refused != 0 && view.Response != "RPC_" + name + "Response"))
					throw new Exception($"{name} cancelled={cancelled} owner={owner} lease={reserved} vehicle={vehicle} duplicate or missing response");
			}
			foreach (string reason in new[] { "sender", "stale", "private", "ward", "sync", "distance", "dead" })
			{
				var box = new Container { m_checkGuardStone = true };
				box.m_nview.Owner = true;
				VehicleAccess.Moving = LogisticsModule.Lease = false;
				WorldAccess.Connected = reason != "stale";
				Settings.Ready = reason != "sync";
				WardAccess.Permitted = reason != "ward";
				box.m_privacy = reason == "private" ? Container.PrivacySetting.Private : Container.PrivacySetting.Public;
				Player.Current.Dead = reason == "dead";
				Player.Current.m_nview.Record.Sender = reason == "sender" ? 123 : 42;
				Player.Current.transform.position = reason == "distance" ? 10000 : 0;
				MultiUser.ChestModule.Calls = 0;
				if ((bool)method.Invoke(null, new object[] { box, 42L, 99L, true }) ||
					MultiUser.ChestModule.Calls != 0 || box.m_nview.Replies != 1)
					throw new Exception($"{name} must reject {reason} before sharing or handing off");
			}
			Player.Current = null;
			WardAccess.Permitted = Settings.Ready = true;
			var owned = new Container();
			owned.m_nview.Owner = true;
			MultiUser.ChestModule.Calls = 0;
			if ((bool)method.Invoke(null, new object[] { owned, 42L, 99L, true }) ||
				MultiUser.ChestModule.Calls != 1 || owned.m_nview.Replies != 0)
				throw new Exception($"{name} must verify dedicated peers even without a live Player");
			Player.Current = new();
		}
		foreach (bool owner in new[] { false, true })
		foreach (bool lease in new[] { false, true })
		foreach (bool vehicle in new[] { false, true })
		{
			LogisticsModule.Lease = lease;
			VehicleAccess.Moving = vehicle;
			var record = new ZDO { Owned = owner };
			if (MultiUser.ChestRequests.CanClaim(record) != (!owner && !lease && !vehicle))
				throw new Exception("Ownership recovery must never override another owner or lock");
		}
		Console.WriteLine("Chest request dispatch and ownership recovery tests passed.");
	}

	private static void VerifyLease()
	{
		var record = new ZDO { Owned = true, Sender = 42, OwnerRevision = ushort.MaxValue };
		var lease = new LogisticsLease(record);
		if (!lease.Current(99) || lease.HandedOver(99)) throw new Exception("Incorrect initial lease");
		record.m_uid = 2;
		if (lease.Id != 1 || lease.Current(99)) throw new Exception("Lease followed a reused ZDO");
		record.m_uid = 1;
		record.SetOwner(ZNet.GetUID());
		record.OwnerRevision = 0;
		if (lease.Current(99) || lease.HandedOver(99)) throw new Exception("Unstamped server ownership treated as a handoff");
		record.Stamp = 99;
		if (!lease.Current(99) || !lease.HandedOver(99)) throw new Exception("Rejected legitimate revision wrap");
		record.m_uid = 2;
		if (lease.Current(99) || lease.HandedOver(99)) throw new Exception("Reused handoff affected an unrelated record");
		record.m_uid = 1;
		record.OwnerRevision = 2;
		if (lease.Current(99) || lease.HandedOver(99)) throw new Exception("Lease survived a second ownership transfer");
	}

	private static void VerifyHandoff()
	{
		VehicleAccess.Moving = LogisticsModule.Lease = false;
		foreach (bool timedOut in new[] { false, true })
		{
			ChestHandoff.Reset();
			var box = new Container();
			var view = box.m_nview;
			view.Record.Owned = true;
			UnityEngine.Time.time = 1f;
			if (ChestHandoff.Acquire(box) || view.Asks != 1 || !ChestHandoff.Waiting(box)) throw new Exception("Missing ownership request");
			if (view.Use != HandoffUse.Craft) throw new Exception("Crafting handoff purpose");
			int serial = view.Serial;
			if (ChestHandoff.Reply(box, 150, serial, true) || ChestHandoff.Reply(box, 42, serial+1, true))
				throw new Exception("Wrong peer or request ID");
			UnityEngine.Time.time = timedOut ? 5f : 1.1f;
			view.Owner = !timedOut;
			if (ChestHandoff.Acquire(box) == timedOut || ChestHandoff.Waiting(box)) throw new Exception("Handoff ownership mismatch");
			if (ChestHandoff.Reply(box, 42, serial, true)) throw new Exception("Late ownership reply");
		}
		ChestHandoff.Reset();
		var other = new Container();
		other.m_nview.Record.Owned = true;
		UnityEngine.Time.time = 10f;
		ChestHandoff.Prefetch(other);
		int request = other.m_nview.Serial;
		if (!ChestHandoff.Reply(other, 42, request, true) || ChestHandoff.Reply(other, 42, request, true) ||
			ChestHandoff.Acquire(other) || !ChestHandoff.Waiting(other)) throw new Exception("Permit must not replace ownership");
		other.m_nview.Owner = true;
		UnityEngine.Time.time = 11f;
		if (!ChestHandoff.Acquire(other)) throw new Exception("Handoff did not settle");
		var feeding = new Container();
		feeding.m_nview.Record.Owned = true;
		if (ChestHandoff.Acquire(feeding, HandoffUse.Feed) || feeding.m_nview.Use != HandoffUse.Feed)
			throw new Exception("Manual feeding handoff must retain its radius");
		foreach (var use in new[] { HandoffUse.Stack, HandoffUse.Restock, HandoffUse.Automation })
		{
			var target = new Container();
			var actor = new ZNetView();
			target.m_nview.Record.Owned = true;
			LogisticsModule.Lease = true;
			ChestHandoff.Prefetch(target, use);
			if (target.m_nview.Asks != 0) throw new Exception("Locked handoff");
			LogisticsModule.Lease = false;
			if (use == HandoffUse.Automation) ChestHandoff.Prefetch(target, actor);
			else ChestHandoff.Prefetch(target, use);
			ChestHandoff.Prefetch(target, use);
			if (target.m_nview.Asks != 1 || target.m_nview.Use != use ||
				use == HandoffUse.Automation && target.m_nview.Origin != actor)
				throw new Exception("Handoff must retain one request and its source");
		}
	}

}

namespace HarmonyLib
{
	internal class HarmonyPatch : Attribute
	{
		internal HarmonyPatch() { }
		internal HarmonyPatch(Type t, string name) { }
	}
	internal class HarmonyPrefix : Attribute { }
	internal class HarmonyPostfix : Attribute { }
	internal class HarmonyPriority(int order) : Attribute { public int Order => order; }
	internal static class Priority { internal const int First = 800; }
}

namespace AllInOne
{
	internal static class ZDOVars { internal const int s_creator = 1; }
	internal partial class ZDO
	{
		internal long Creator;
		internal long Sender = 42;
		internal long GetOwner() => Sender;
		internal long GetLong(int key) => key == ZDOVars.s_creator ? Creator : 0;
		internal int m_uid = 1;
		internal bool Owned;
		internal bool HasOwner() => Owned;
		internal bool IsValid() => true;
	}
	internal class ZNetView
	{
		internal bool Owner;
		internal int Replies, Asks, Serial;
		internal HandoffUse Use;
		internal ZNetView Origin;
		internal readonly ZDO Record = new();
		internal string Response;
		internal bool IsOwner() => Owner;
		internal bool IsValid() => true;
		internal ZDO GetZDO() => Record;
		internal void InvokeRPC(long sender, string response, bool granted)
		{
			if (sender != 42 || granted) throw new Exception("Invalid rejection");
			Replies++;
			Response = response;
		}
		public void ClaimOwnership() { Owner = true; }
		public static implicit operator bool(ZNetView view) => view != null;
	}
	internal class Container
	{
		public static implicit operator bool(Container box) => box != null;
		internal T GetComponentInParent<T>() where T : class => null;
		internal readonly Transform transform = new();
		internal float m_hoverOffset = 0;
		internal bool m_checkGuardStone;
		internal enum PrivacySetting { Public, Private, Unknown }
		internal PrivacySetting m_privacy;
		internal readonly ZNetView m_nview = new();
		public bool CheckAccess(long player) => player != 0;
		public bool IsInUse() => false;
		public void RPC_RequestOpen() { }
		public void RPC_RequestStack() { }
		public void RPC_RequestTakeAll() { }
		public void RPC_TakeAllResponse() { }
	}
	internal class TombStone { }
	internal class Transform { internal float position; }
	internal class Player
	{
		internal static Player Current = new();
		internal static Player GetPlayer(long player) => player == 99 ? Current : null;
		internal readonly ZNetView m_nview = new();
		internal readonly Transform transform = new();
		internal float m_maxInteractDistance = 5;
		internal bool Dead;
		internal bool IsDead() => Dead;
		public static implicit operator bool(Player player) => player != null;
	}
	internal static class Settings { internal static bool Ready = true; }
	internal static class WardAccess
	{
		internal static bool Permitted = true;
		internal static bool Allows(float point, long id) => Permitted;
	}
	internal partial class ZNet
	{
		internal static readonly ZNet instance = new();
		internal bool IsServer() => true;
	}
	internal static class WorldAccess
	{
		internal static bool Connected = true;
		internal static bool CanChange(float point, long id) => WardAccess.Permitted;
		internal static bool PlayerFor(long sender, out long id, out float point)
		{
			id = 99;
			point = 0;
			return sender == 42 && Connected;
		}
		internal static bool Within(float origin, float point, float range) => Math.Abs(origin - point) <= range;
	}
	internal static class VehicleAccess
	{
		internal static bool Moving;
		internal static bool Busy(int id) => Moving;
	}
	namespace Logistics
	{
		internal static class LogisticsModule
		{
			internal static bool Lease;
			internal static bool Reserved(ZDO record) => Lease;
		}
	}
	namespace MultiUser
	{
		internal static class ChestModule
		{
			internal static int Calls;
			internal static bool Grant(Container box, long sender, long player, string response)
			{
				if (player != 99 || sender != 42) throw new Exception("Invalid grant identity");
				Calls++;
				return false;
			}
		}
	}
}


namespace UnityEngine
{
	internal static class Time { internal static float time; }
}
namespace AllInOne
{
	internal class Game
	{
		internal static Game instance = new();
	}
	internal static class HandoffProtocol
	{
		internal static void Request(ZNetView view, int serial, ZNetView origin, HandoffUse use)
		{
			view.Asks++;
			view.Serial = serial;
			view.Use = use;
			view.Origin = origin;
		}
	}
	internal static class ContainerScanner
	{
		internal static ZNetView GetNView(Container box) => box.m_nview;
		internal static void Refresh(Container box) { }
	}
}
