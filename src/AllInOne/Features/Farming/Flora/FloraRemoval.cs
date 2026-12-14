// Cultivator removals are serialized on the current ZDO owner, including on dedicated servers.
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Flora;

[HarmonyPatch(typeof(Piece), nameof(Piece.Awake))]
internal static class FloraRemoval
{
	private static void Postfix(Piece __instance)
	{
		var view = __instance.m_nview;
		if (!view || !view.IsValid() || !PluginUtils.IsModdedPrefab(__instance)) return;
		var endpoint = new Endpoint(__instance, view);
		view.Unregister(NetworkProtocol.FloraRemove);
		view.Unregister(NetworkProtocol.FloraHarvest);
		view.Register<ZPackage>(NetworkProtocol.FloraRemove, endpoint.OnRemove);
		view.Register<ZPackage>(NetworkProtocol.FloraHarvest, endpoint.OnHarvest);
	}

	internal static bool Request(Piece piece, Player player)
	{
		var view = piece.m_nview;
		if (!view || !view.IsValid() || !piece.CanBeRemoved()) return false;
		if (Location.IsInsideNoBuildLocation(piece.transform.position))
		{
			player.Message(MessageHud.MessageType.Center, "$msg_nobuildzone");
			return false;
		}
		if (!PrivateArea.CheckAccess(piece.transform.position))
		{
			player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
			return false;
		}
		if (!Removable(piece)) return false;
		view.InvokeRPC(NetworkProtocol.FloraRemove, NetworkProtocol.CreatePacket());
		player.FaceLookDirection();
		player.m_zanim.SetTrigger(player.GetRightItem().m_shared.m_attack.m_attackAnimation);
		return true;
	}

	private static bool Removable(Piece piece) =>
		piece.m_canBeRemoved || (StaticMembers.config.CanRemoveFlora && piece.IsPlacedByPlayer() &&
			!piece.m_name.Contains("sapling"));

	private static bool Allowed(Piece piece, Player player)
	{
		var position = piece.transform.position;
		if (!Removable(piece) || !piece.CanBeRemoved() || Location.IsInsideNoBuildLocation(position)) return false;
		if (!PlantRemovalPolicy.InReach(position, player.m_eye.position, player.m_maxPlaceDistance)) return false;
		if (player == Player.m_localPlayer)
		{
			if (!PluginUtils.HoldingCultivator) return false;
		}
		else if (player.m_nview.GetZDO().GetInt(ZDOVars.s_rightItem) != "Cultivator".GetStableHashCode()) return false;

		return WardAccess.Allows(position, player.GetPlayerID());
	}

	private sealed class Endpoint
	{
		private readonly Piece piece;
		private readonly ZNetView view;
		private bool removed, rewarded;

		internal Endpoint(Piece piece, ZNetView view)
		{
			this.piece = piece;
			this.view = view;
		}

		private bool Valid(ZPackage packet) =>
			Settings.Ready && piece && view && view.IsValid() && packet != null &&
			packet.Size() == sizeof(int) && NetworkProtocol.TryReadHeader(packet);

		internal void OnRemove(long sender, ZPackage packet)
		{
			if (removed || !Valid(packet) || !view.IsOwner() || !PluginUtils.IsModdedPrefab(piece)) return;
			foreach (var player in Player.GetAllPlayers())
			{
				if (!player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid() ||
					player.m_nview.GetZDO().GetOwner() != sender) continue;
				if (!Allowed(piece, player)) return;
				removed = true;
				if (piece.TryGetComponent<WearNTear>(out var wear))
				{
					player.m_removeEffects.Create(piece.transform.position, Quaternion.identity);
					wear.Remove();
					return;
				}
				piece.DropResources();
				piece.m_placeEffect.Create(piece.transform.position, piece.transform.rotation);
				if (piece.TryGetComponent<Pickable>(out var pickable) && !pickable.m_picked)
				{
					int bonus = 0;
					if (pickable.m_pickRaiseSkill != Skills.SkillType.None)
					{
						view.InvokeRPC(sender, NetworkProtocol.FloraHarvest, NetworkProtocol.CreatePacket());
						if (Random.value < player.GetSkillFactor(pickable.m_pickRaiseSkill) * pickable.m_maxLevelBonusChance)
						{
							bonus = pickable.m_bonusYieldAmount;
							if (!Settings.Dedicated && DamageText.instance)
								DamageText.instance.ShowText(DamageText.TextType.Bonus, pickable.transform.position + Vector3.up * pickable.m_spawnOffset, $"+{bonus}", player: true);
							pickable.m_bonusEffect.Create(pickable.transform.position, Quaternion.identity);
						}
					}
					pickable.RPC_Pick(sender, bonus);
				}
				if (view && view.IsValid() && view.IsOwner()) ZNetScene.instance.Destroy(piece.gameObject);
				return;
			}
		}

		internal void OnHarvest(long sender, ZPackage packet)
		{
			if (rewarded || !Valid(packet) || sender != view.GetZDO().GetOwner() || !Player.m_localPlayer ||
				!piece.TryGetComponent<Pickable>(out var pickable) || pickable.m_pickRaiseSkill == Skills.SkillType.None) return;
			rewarded = true;
			Player.m_localPlayer.RaiseSkill(pickable.m_pickRaiseSkill);
		}
	}
}
