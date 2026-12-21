using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Networking;

[HarmonyPatch]
internal static class Session
{
	private sealed class Pending
	{
		internal readonly List<ZPackage> Packets = new();
		internal int Bytes;
	}

	private static readonly Dictionary<ZRpc, Pending> Early = new();
	private static float nextCheck;

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), "Awake")]
	private static void StartSession()
	{
		NetworkSettings.CheckConflicts();
		CommunityPatch.ZoneOccupancy.Check();
		CommunityPatch.LocationZones.Check();
		CommunityPatch.ZdoWrites.Check();
		CommunityPatch.ZdoReads.Check();
		CommunityPatch.ActiveAreas.Check();
		CommunityPatch.MistQueries.Check();
		CommunityPatch.VegetationSamples.Check();
		CommunityPatch.PathTiles.Check();
		CommunityPatch.AiPerception.Check();
		CommunityPatch.SolidHeights.Check();
		CommunityPatch.SupportPairs.Check();
		CommunityPatch.TerrainJobs.Check();
		CommunityPatch.TerrainMeshJobs.Check();
		CommunityPatch.TerrainRebuilds.Check();
		CommunityPatch.WorldLoading.Check();
		CommunityPatch.SectorChanges.Check();
		CommunityPatch.SceneQueries.Check();
		CommunityPatch.SceneCreation.Report();
		CommunityPatch.SpawnQueries.Check();
		CommunityPatch.SupportGroups.Check();
		if (!Settings.Dedicated)
		{
			CommunityPatch.Client.BaseCompatibility.Check();
			CraftFromContainers.CheckCountPatches();
		}
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), "OnDestroy")]
	private static void OnDestroy(ZNet __instance) => EndSession(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), "StopAll")]
	private static void EndSession(ZNet __instance)
	{
		if (ReferenceEquals(ZNet.instance, __instance)) Reset();
	}

	// ServerSync already gates outgoing PeerInfo and world data on the server.
	// Protect just the client receive window before AddPeer installs the game handler.
	[HarmonyPostfix, HarmonyPatch(typeof(ZNet), "OnNewConnection")]
	private static void Connected(ZNet __instance, ZNetPeer peer)
	{
		nextCheck = 0;
		if (__instance.IsServer() || !peer.m_server || !NetworkSettings.Compatible) return;
		var rpc = peer.m_rpc;
		rpc.Register<ZPackage>(NetworkProtocol.PublicPositions, PublicPositions.Receive);
		if (rpc.m_functions.ContainsKey("ZDOData".GetStableHashCode())) return;
		Early[rpc] = new Pending();
		rpc.Register<ZPackage>("ZDOData", Capture);
	}

	private static void Capture(ZRpc rpc, ZPackage packet)
	{
		if (!Early.TryGetValue(rpc, out var pending)) return;
		if (pending.Packets.Count >= 256 || packet.Size() > 8 * 1024 * 1024 - pending.Bytes)
		{
			Early.Remove(rpc);
			AllInOnePlugin.Log.LogError("Too much world data arrived before the connection was ready. Disconnected. Check both versions before reconnecting.");
			rpc.GetSocket().Close();
			return;
		}
		pending.Bytes += packet.Size();
		pending.Packets.Add(new ZPackage(packet.GetArray()));
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZDOMan), "AddPeer")]
	private static void Replay(ZDOMan __instance, ZNetPeer netPeer, bool __runOriginal)
	{
		var rpc = netPeer.m_rpc;
		if (!__runOriginal || !Early.TryGetValue(rpc, out var pending)) return;
		Early.Remove(rpc);
		if (!netPeer.IsReady() || !netPeer.m_server || ZNet.instance.IsServer()) return;
		foreach (var packet in pending.Packets) __instance.RPC_ZDOData(rpc, packet);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), "Disconnect", typeof(ZNetPeer))]
	private static void AllInOne_Disconnect(ZNetPeer peer)
	{
		PeerSession.Disconnect(peer.m_rpc);
		Early.Remove(peer.m_rpc);
		SteamLimits.Remove(peer);
		RemotePlayers.Disconnect(peer);
		PublicPositions.Remove(peer);
	}

	internal static void Reset()
	{
		nextCheck = 0;
		Early.Clear();
		RemotePlayers.Reset();
		PeerSession.Reset();
		TeamRevival.Reset();
		TemporaryTorch.Reset();
		TerrainDomain.ResetSession();
		PlanBuild.PlanAuthority.Clear();
		ResourceTurn.Reset();
		Sailing.ShipSession.Reset();
		MapDomain.Shutdown();
		PortalDomain.Shutdown();
		StorageDomain.ResetSession();
		InventoryModule.ResetSession();
		Display.DisplayModule.ResetSession();
		WorldAccess.Clear();
		BaseDetection.Reset();
		SteamLimits.Reset();
		DevcommandsCompat.Reset();
		PublicPositions.Reset();
		WorldUpdates.Reset();
		CommunityPatch.ZoneOccupancy.Reset();
		CommunityPatch.LocationZones.Reset();
		CommunityPatch.ZdoWrites.Reset();
		CommunityPatch.ZdoReads.Reset();
		CommunityPatch.ActiveAreas.Reset();
		CommunityPatch.MistQueries.Reset();
		CommunityPatch.VegetationSamples.Reset();
		CommunityPatch.PathTiles.Reset();
		CommunityPatch.AiPerception.Reset();
		CommunityPatch.SolidHeights.Reset();
		CommunityPatch.SupportPairs.Reset();
		CommunityPatch.TerrainJobs.Reset();
		CommunityPatch.TerrainMeshJobs.Reset();
		CommunityPatch.TerrainRebuilds.Reset();
		CommunityPatch.WorldLoading.Reset();
		CommunityPatch.SectorChanges.Reset();
		CommunityPatch.WorldBudget.Reset();
		CommunityPatch.SceneQueries.Clear();
		CommunityPatch.SpawnQueries.Clear();
		PerformanceMetrics.Reset();
		Production.ResetSession();
		Durability.Reset();
		SkillFeatures.SkillModule.ResetSession();
		if (!Settings.Dedicated)
		{
			CommunityPatch.Client.BaseCompatibility.Reset();
			AutomationPreview.Reset();
			AreaRepairPreview.Reset();
			WildHighlight.Reset();
			Production.BeeSound.Reset();
			Movement.Reset();
			GuardianPower.Reset();
			UpgradeSafety.Reset();
			AutoEat.Reset();
			AllInOne.Combat.NockedArrow.Clear();
			AllInOne.Angling.FishingModule.ResetSession();
			AllInOne.Equipment.EquipmentModule.ResetSession();
			SurfaceMovement.ResetSession();
			TreeFell.Reset();
			VeinMine.Reset();
		}
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net || net.HaveStopped || !Settings.Ready) return;
		float now = Time.unscaledTime;
		if (now >= nextCheck)
		{
			nextCheck = now + 1;
			SteamLimits.Update(net);
			RemotePlayers.Tick(net, now);
		}
		PublicPositions.Tick(net, now);
	}
}
