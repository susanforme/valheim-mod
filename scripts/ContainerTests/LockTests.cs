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
				int shared = free && name != "TakeAll" ? 1 : 0;
				if (view.Replies != refused || MultiUser.ChestModule.Calls != shared ||
					run != (free && name == "TakeAll") || (refused != 0 && view.Response != "RPC_" + name + "Response"))
					throw new Exception($"{name} cancelled={cancelled} owner={owner} lease={reserved} vehicle={vehicle} duplicate or missing response");
			}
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
	internal class ZDO
	{
		internal long Creator;
		internal long GetLong(int key) => key == ZDOVars.s_creator ? Creator : 0;
		internal int m_uid = 1;
		internal bool Owned;
		internal bool HasOwner() => Owned;
		internal bool IsValid() => true;
	}
	internal class ZNetView
	{
		internal bool Owner;
		internal int Replies;
		internal string Response;
		internal bool IsOwner() => Owner;
		internal bool IsValid() => true;
		internal ZDO GetZDO() => new();
		internal void InvokeRPC(long sender, string response, bool granted)
		{
			if (sender != 42 || granted) throw new Exception("Invalid rejection");
			Replies++;
			Response = response;
		}
		public void ClaimOwnership() { }
		public static implicit operator bool(ZNetView view) => view != null;
	}
	internal class Container
	{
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
