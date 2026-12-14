using System;
using System.Runtime.CompilerServices;
using AllInOne.PortalList;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// A vehicle may be owned by another player. The server validates the edit and forwards it
// over its direct connection to the current owner without taking control of the vehicle.
internal sealed class VehicleNames : TextReceiver
{
	private sealed class Link { internal int Last; internal float Next; }
	private static readonly ConditionalWeakTable<ZRpc, Link> Links = new();
	private static ConfigEntry<bool> allow;
	private static ConfigEntry<int> limit;
	private static ConfigEntry<KeyboardShortcut> modifier;
	private static float nextPoll;
	private static int serial;
	private readonly ZDOID id;
	private readonly string previous;
	private readonly ZDOMan session;

	private VehicleNames(ZDO obj)
	{
		id = obj.m_uid;
		previous = obj.GetString(ZDOVars.s_text);
		session = ZDOMan.instance;
	}

	internal static void Bind()
	{
		string section = "Compass - Naming", group = Loc.T("VehicleNames.Vehicle_names");
		allow = Settings.Module(section, "AllowNaming", true, group, Loc.T("VehicleNames.Allow_Naming"), Loc.T("config.VehicleNames.AllowNaming.help"));
		limit = Settings.Module(section, "Limit", 15, group, Loc.T("VehicleNames.Max_Name_Length"), Loc.T("config.VehicleNames.Limit.help"), range: new AcceptableValueRange<int>(1, 64));
		modifier = Settings.Module(section, "Modifier", new KeyboardShortcut(KeyCode.LeftShift), group, Loc.T("VehicleNames.Use_Key_Modifier"), Loc.T("config.VehicleNames.Modifier.help"), local:true);
	}

	private static bool Enabled => Compass.Enabled && allow.Value;
	internal static string Display(ZDO obj) => PortalMapNetwork.FilterTag(obj.GetString(ZDOVars.s_text), obj.GetString(ZDOVars.s_tagauthor)).RemoveRichTextTags();
	public string GetText() => previous;
	public void SetText(string text)
	{
		var net = ZNet.instance;
		if (!Enabled || !net || ZDOMan.instance != session || previous.Length > 128 || text == null || text.Length > limit.Value) return;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(++serial);
		packet.Write(id);
		packet.Write(previous);
		packet.Write(text);
		if (net.IsServer()) { packet.SetPos(0); Receive(null, packet); }
		else net.GetServerPeer()?.m_rpc?.Invoke(NetworkProtocol.VehicleName, packet);
	}

	internal static void Reset() => nextPoll = 0;
	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + .5f;
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || (!net.IsServer() && !peer.m_server) || Links.TryGetValue(rpc, out _)) continue;
			Links.Add(rpc, new Link());
			rpc.Register<ZPackage>(NetworkProtocol.VehicleName, Receive);
		}
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!Enabled || !net || !ZNetScene.instance || ZDOMan.instance == null || !NetworkProtocol.TryReadHeader(packet) || packet.Size() > 1024) return;
		try
		{
			var sender = ZNet.GetUID();
			int seq = packet.ReadInt();
			if (net.IsServer())
			{
				if (rpc != null)
				{
					var peer = net.GetPeer(rpc);
					if (peer == null || !peer.IsReady() || !Links.TryGetValue(rpc, out var link) || seq <= link.Last || Time.unscaledTime < link.Next) return;
					link.Last = seq;
					link.Next = Time.unscaledTime + .25f;
					sender = peer.m_uid;
				}
				else if (Settings.Dedicated) return;
			}
			else if (rpc == null || rpc != net.GetServerPeer()?.m_rpc) return;
			var target = packet.ReadZDOID();
			var obj = ZDOMan.instance.GetZDO(target);
			if (obj == null || !obj.IsValid()) return;
			var prefab = ZNetScene.instance.GetPrefab(obj.GetPrefab());
			if (!prefab || (!prefab.GetComponent<Ship>() && !prefab.GetComponent<Vagon>())) return;
			string old = packet.ReadString(), value = packet.ReadString();
			if (old != obj.GetString(ZDOVars.s_text) || value.Length > limit.Value) return;
			string author;
			if (net.IsServer())
			{
				if (packet.GetPos() != packet.Size() || !PortalPermissions.PlayerFor(sender, out long user, out var point, out author) ||
					!(Vector3.Distance(point, obj.GetPosition()) <= (prefab.GetComponent<Ship>() ? 15f : 6f)) ||
					!PortalPermissions.CanChange(obj, user)) return;
				value = value.RemoveRichTextTags().Replace("\n","").Replace("\r","").Replace("$","").Trim();
				if (!obj.IsOwner())
				{
					var owner = net.GetPeer(obj.GetOwner());
					if (owner == null || !owner.IsReady()) return;
					var approved = NetworkProtocol.CreatePacket();
					approved.Write(seq);
					approved.Write(target);
					approved.Write(old);
					approved.Write(value);
					approved.Write(author);
					approved.Write((int)obj.OwnerRevision);
					approved.Write(net.GetTime().AddSeconds(4).Ticks);
					owner.m_rpc.Invoke(NetworkProtocol.VehicleName, approved);
					return;
				}
			}
			else
			{
				author = packet.ReadString();
				if (obj.OwnerRevision != packet.ReadInt() || net.GetTime().Ticks > packet.ReadLong()) return;
			}
			if (!obj.IsOwner() || packet.GetPos() != packet.Size()) return;
			obj.Set(ZDOVars.s_text, value);
			obj.Set(ZDOVars.s_tagauthor, author);
			ZDOMan.instance.ForceSendZDO(target);
		}
		catch (Exception ex) { AllInOnePlugin.Log.LogWarning(Loc.T("VehicleNames.Invalid_vehicle_name_request") + ex.Message); }
	}

	[HarmonyPatch]
	private static class Rename
	{
		private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Vagon), "Interact");
			yield return AccessTools.Method(typeof(ShipControlls), "Interact");
		}

		private static bool Prefix(Component __instance, Humanoid __0, bool __1)
		{
			if (!Enabled || __0 != Player.m_localPlayer || __1 || modifier.Value.MainKey == KeyCode.None || !modifier.Value.IsPressed()) return true;
			var vehicle = __instance is ShipControlls control ? (Component)control.m_ship : __instance;
			var view = vehicle ? vehicle.GetComponent<ZNetView>() : null;
			if (!view || !view.IsValid() || !TextInput.instance || !PrivateArea.CheckAccess(vehicle.transform.position)) return false;
			TextInput.instance.RequestText(new VehicleNames(view.GetZDO()), __instance is Vagon ? Loc.T("VehicleNames.Name_cart") : Loc.T("VehicleNames.Name_boat"), limit.Value);
			return false;
		}
	}
}
