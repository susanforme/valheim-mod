using System.Collections;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class BreedingRewards
{
	private static CustomRPC SkillIncreaseXP;
	private static long sequence;
	private static readonly BreedingWindow Received = new();

	internal static void Initialize() =>
		SkillIncreaseXP = NetworkManager.Instance.AddRPC(NetworkProtocol.Breeding, OnServerReceiveXPRequest, OnClientReceiveXPGrant);

	internal static void ResetSession()
	{
		Breeding = new();
		Received.Reset();
		sequence = 0;
	}

	private static float Range(bool birth) => !birth && SkillServices.Settings.Taming.Core
		? SkillServices.Settings.TamingInfluenceRadius.Value : PerkConfig.AnimalBreedingXPRange.Value;

	private sealed class BreedingState
	{
		internal ZDOID Id;
		internal long Pregnancy;
		internal bool Delivered;
	}

	private static System.Runtime.CompilerServices.ConditionalWeakTable<ZDO, BreedingState> Breeding = new();

	internal static void ReportBreeding(Procreation animal, bool birth)
	{
		var net = ZNet.instance;
		var view = animal.GetComponent<ZNetView>();
		if (!net || !AllInOne.Settings.Ready || !view || !view.IsValid() || !view.IsOwner()) return;
		var id = view.GetZDO().m_uid;
		if (net.IsServer()) AwardBreeding(ZNet.GetUID(), id, birth);
		else if (net.GetServerPeer() is { } peer)
		{
			var request = NetworkProtocol.CreatePacket();
			request.Write(id);
			request.Write(birth);
			SkillIncreaseXP.SendPackage(peer.m_uid, request);
		}
	}

	private static float BreedingReward(bool birth)
	{
		var settings = SkillServices.Settings;
		if (!birth && settings.Taming.Core) return settings.TamingBreedingXp.Value;
		return settings.Taming.Perks ? SkillPairs.LegacyAmount(SkillPairs.Taming, PerkConfig.AnimalBreedingXP.Value) : 0f;
	}

	private static bool AwardBreeding(long sender, ZDOID id, bool birth)
	{
		var animal = ZDOMan.instance?.GetZDO(id);
		if (animal == null || !animal.IsValid() || animal.GetOwner() != sender ||
			!Settings.Ready || !SkillRegistry.IsSkillEnabled(AnimalWhisper.AnimalHandling) ||
			!animal.GetBool(ZDOVars.s_tamed) || !ZNetScene.instance.GetPrefab(animal.GetPrefab())?.GetComponent<Procreation>()) return true;
		long stamp = animal.GetLong(ZDOVars.s_pregnant);
		var state = Breeding.GetOrCreateValue(animal);
		if (state.Id != id)
		{
			state.Id = id;
			state.Pregnancy = 0;
			state.Delivered = false;
		}
		// Ownership and the pregnancy ZDO update can arrive after the intent.
		if (birth)
		{
			if (stamp > 0)
			{
				state.Pregnancy = stamp;
				return false;
			}
			if (state.Delivered || state.Pregnancy <= 0) return true;
			state.Delivered = true;
		}
		else
		{
			if (stamp <= 0) return false;
			if (stamp <= state.Pregnancy) return true;
			state.Pregnancy = stamp;
			state.Delivered = false;
		}
		float amount = BreedingReward(birth);
		if (!(amount > 0)) return true;
		var point = animal.GetPosition();
		float radius = Range(birth);
		ZPackage grant = null;
		foreach (var peer in ZNet.instance.GetPeers())
		{
			if (!WorldAccess.PlayerFor(peer.m_uid, out _, out var origin) || !WorldAccess.Within(origin, point, radius))
				continue;
			if (grant == null)
			{
				grant = NetworkProtocol.CreatePacket();
				grant.Write(++sequence);
				grant.Write(point);
				grant.Write(birth);
			}
			SkillIncreaseXP.SendPackage(peer.m_uid, grant);
		}
		GrantLocal(point, birth);
		return true;
	}

	private static void GrantLocal(Vector3 point, bool birth)
	{
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || !player.IsOwner() || !WorldAccess.Within(player.transform.position, point, Range(birth))) return;
		SkillXpRouter.Raise(player, AnimalWhisper.AnimalHandling, BreedingReward(birth), "Breeding");
	}

	internal static IEnumerator OnServerReceiveXPRequest(long sender, ZPackage pkg)
	{
		var net = ZNet.instance;
		if (!net || !net.IsServer() || pkg == null || pkg.Size() != 17 || !NetworkProtocol.TryReadHeader(pkg)) yield break;
		var peer = net.GetPeer(sender);
		if (peer == null) yield break;
		var id = pkg.ReadZDOID();
		bool birth = pkg.ReadBool();
		for (int i = 0; i < 8 && net && net == ZNet.instance && net.IsServer(); i++)
		{
			if (net.HaveStopped || !ReferenceEquals(peer, net.GetPeer(sender)) || !peer.IsReady() ||
				peer.m_rpc == null || !peer.m_rpc.IsConnected()) yield break;
			if (AwardBreeding(sender, id, birth)) yield break;
			yield return new WaitForSeconds(0.25f);
		}
	}

	private static IEnumerator OnClientReceiveXPGrant(long sender, ZPackage pkg)
	{
		var net = ZNet.instance;
		if (!Settings.Ready || !net || net.HaveStopped || net.IsServer() || net.GetServerPeer()?.m_uid != sender ||
			pkg == null || pkg.Size() != 25 || !NetworkProtocol.TryReadHeader(pkg) || !Received.Accept(pkg.ReadLong())) yield break;
		GrantLocal(pkg.ReadVector3(), pkg.ReadBool());
	}
}
