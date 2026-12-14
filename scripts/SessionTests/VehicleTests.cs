using System;
using AllInOne;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.Sailing;
using AllInOne.Vehicles;
using LongshipUpgrades;

internal static class VehicleTests
{
	internal static void Run()
	{
		var boat = new ZDO(12);
		var other = new ZDO(34);
		boat.Text = "AQI=";
		boat.Data = new byte[] { 4, 5, 6 };
		if (!ContainerContents.TryRead(boat, out var bytes) || bytes != boat.Data)
			throw new Exception("Binary cargo ignored in favor of old text data.");
		boat.Data = null;
		if (!ContainerContents.TryRead(boat, out bytes) || bytes is not [1, 2])
			throw new Exception("Legacy cargo unreadable.");
		boat.Text = "";
		if (!ContainerContents.TryRead(boat, out bytes) || bytes != null) throw new Exception("Empty cargo misread.");
		boat.Text = "broken:";
		if (ContainerContents.TryRead(boat, out bytes)) throw new Exception("Damaged cargo accepted.");
		void CheckPending(string source)
		{
			if (VehicleAccess.CanStart(boat) || !VehicleAccess.CanStart(other))
				throw new Exception("Vehicle exclusion failed: " + source);
		}
		if (!VehicleAccess.CanStart(boat)) throw new Exception("Idle boat denied.");
		VehicleAuthority.Id = boat.m_uid;
		CheckPending("teleport");
		VehicleAuthority.Id = default;
		ShipAuthority.Id = boat.m_uid;
		CheckPending("upgrade");
		ShipAuthority.Id = default;
		SailingAuthority.Id = boat.m_uid;
		CheckPending("anchor");
		SailingAuthority.Id = default;
		LogisticsModule.Id = boat.m_uid;
		CheckPending("logistics or dismantle");
		LogisticsModule.Id = default;
		ChestAuthority.Id = boat.m_uid;
		CheckPending("awaiting owner approval");
		ChestAuthority.Id = default;
		boat.Receipts = "pending";
		CheckPending("awaiting inventory acknowledgement");
		boat.Receipts = "";
		boat.InUse = 1;
		CheckPending("open chest");
		boat.InUse = 0;
		if (!VehicleAccess.CanStart(boat)) throw new Exception("Released boat still blocked.");
		boat.Valid = false;
		CheckPending("destroyed");
		Console.WriteLine("Vehicle exclusion tests passed.");
	}
}

internal readonly record struct ZDOID(long Value)
{
	internal bool IsNone() => Value == 0;
}
internal sealed class ZDO(long id)
{
	internal ZDOID m_uid = new(id);
	internal string Receipts;
	internal string Text;
	internal byte[] Data;
	internal int InUse;
	internal bool Valid = true;
	internal bool IsValid() => Valid;
	internal string GetString(string key) => key == SaveKeys.ChestReceipts ? Receipts : throw new Exception(key);
	internal string GetString(int key) => key == ZDOVars.s_items ? Text : "";
	internal int GetPrefab() => 7;
	internal UnityEngine.Vector3 GetPosition() => new(m_uid.Value, 0, 0);
	internal UnityEngine.Quaternion GetRotation() => new(0, 0, 0, 1);
	internal byte[] GetByteArray(int key) => key == ZDOVars.s_items ? Data : throw new Exception();
	internal int GetInt(int key) => key == ZDOVars.s_inUse ? InUse : throw new Exception();
}

internal static class SaveKeys { internal const string ChestReceipts = "receipts"; }
internal static class ZDOVars { internal const int s_inUse = 1, s_items = 2, s_tag = 3, s_tagauthor = 4; }
namespace AllInOne.Logistics
{
	internal static class LogisticsModule
	{
		internal static ZDOID Id;
		internal static bool Reserved(ZDO zdo) => zdo.m_uid == Id;
	}
}
namespace AllInOne.Vehicles
{
	internal static class VehicleModule
	{
		internal static bool IsEnabled => false;
		internal static readonly (float Value, int _) PortalTargetDetectionRadius = (3, 0);
	}
	internal static class VehicleAuthority
	{
		internal static ZDOID Id;
		internal static bool IsReserved(ZDOID id) => id == Id;
	}
}
namespace AllInOne.Sailing
{
	internal static class SailingAuthority
	{
		internal static int Polls;
		internal static void Poll(float now) => Polls++;
		internal static void Reset() { }
		internal static ZDOID Id;
		internal static bool IsAnchorPending(ZDOID id) => id == Id;
	}
}
namespace AllInOne.MultiUser
{
	internal static class ChestAuthority
	{
		internal static ZDOID Id;
		internal static bool InFlight(ZDOID id) => id == Id;
	}
}
namespace LongshipUpgrades
{
	internal static class ShipAuthority
	{
		internal static int Polls, Resets;
		internal static void Poll(float now) => Polls++;
		internal static void Complete(float now) { }
		internal static void Reset() => Resets++;
		internal static ZDOID Id;
		internal static bool IsReserved(ZDOID id) => id == Id;
	}
}
