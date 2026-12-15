using System;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class AnimalBonusStar
{
	[HarmonyPatch(typeof(Game), "Start")]
	public static class RegisterBonusStarRPCs
	{
		private static void Postfix()
		{
			ZRoutedRpc.instance.Register<ZDOID, int>(AllInOne.NetworkProtocol.StarLevel, RPC_LevelChanged);
		}
	}

	[HarmonyPatch(typeof(Tameable), "Tame")]
	public static class BonusStarOnTame
	{
		private static void Prefix(Tameable __instance, out bool __state)
		{
			__state = Enabled && __instance.m_nview != null && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && !__instance.IsTamed();
		}

		private static void Postfix(Tameable __instance, bool __state)
		{
			if (__state && __instance.IsTamed())
			{
				OfferBonusStar(__instance.m_nview, __instance.transform.position, 30f);
			}
		}
	}

	[HarmonyPatch(typeof(Procreation), "Procreate")]
	public static class BonusStarOnBirth
	{
		private static void Prefix(Procreation __instance)
		{
			newborn = null;
			birthing_parent = null;
			if (Enabled && __instance.m_nview != null && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && __instance.IsPregnant())
			{
				birthing_parent = __instance;
			}
		}

		private static void Postfix(Procreation __instance)
		{
			if (!(birthing_parent != __instance) && !(newborn == null))
			{
				OfferBonusStar(newborn, __instance.transform.position, PerkConfig.AnimalBreedingXPRange.Value);
			}
		}

		private static Exception Finalizer(Exception __exception)
		{
			birthing_parent = null;
			newborn = null;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(ZNetView), "Awake")]
	public static class CatchNewborn
	{
		private static void Postfix(ZNetView __instance)
		{
			if (!(birthing_parent == null) && !(newborn != null) && (!(__instance.GetComponent<Character>() == null) || !(__instance.GetComponent<ItemDrop>() == null)))
			{
				newborn = __instance;
			}
		}
	}

	private const int MaxVanillaLevel = 3;

	internal const float TameRange = 30f;

	private static Procreation birthing_parent;

	private static ZNetView newborn;

	private static bool Enabled
	{
		get
		{
			if (AnimalWhisper.PerksActive)
			{
				return PerkConfig.EnableAnimalBonusStar.Value;
			}
			return false;
		}
	}

	private static void OfferBonusStar(ZNetView creature, Vector3 position, float range)
	{
		if (!AllInOne.Settings.Ready || !Enabled || !creature || !creature.IsValid() || !creature.IsOwner() ||
			!TryGetLevel(creature.gameObject, out int level, out var name) || !BelowCap(level)) return;
		var player = Player.GetClosestPlayer(position, range);
		if (!player) return;
		int skillLevel = AnimalTaming.PublishedLevel(player);
		if (skillLevel <= 0 || (!PerkConfig.LinearRewards.Value && skillLevel < PerkConfig.AnimalBonusStarRequiredLevel.Value)) return;
		// The owner resolves a single roll on the transition. No incoming grant requests.
		float chance = SkillCaps.BonusFactor(skillLevel / 100f, PerkConfig.AnimalHandlingBonusesPastLevel100) * PerkConfig.AnimalBonusStarChance.Value;
		if (!(UnityEngine.Random.value < chance)) return;
		if (player == Player.m_localPlayer)
			player.Message(MessageHud.MessageType.TopLeft, Loc.GameText("$animal_bonus_star").Replace("{0}", Loc.GameText(name)));
		var gameObject = creature.gameObject;
		level++;
		Character component = gameObject.GetComponent<Character>();
		if (component != null)
		{
			if (!StarLevelSystem.SetLevel(component, level))
			{
				component.SetLevel(level);
			}
			Logger.LogDebug($"{component.m_name} gained a bonus star, now level {level}");
			ZRoutedRpc.instance.InvokeRoutedRPC(0L, AllInOne.NetworkProtocol.StarLevel, creature.GetZDO().m_uid, level);
		}
		else
		{
			ItemDrop component2 = gameObject.GetComponent<ItemDrop>();
			component2.SetQuality(level);
			component2.Save();
			Logger.LogDebug($"{component2.m_itemData.m_shared.m_name} gained a bonus star, now quality {level}");
		}
	}

	private static void RPC_LevelChanged(long sender, ZDOID creature, int level)
	{
		if (ZNetScene.instance == null || level < 1)
		{
			return;
		}
		GameObject gameObject = ZNetScene.instance.FindInstance(creature);
		Character character = ((gameObject != null) ? gameObject.GetComponent<Character>() : null);
		if (!(character == null) && !(character.m_nview == null) && character.m_nview.IsValid() && !character.m_nview.IsOwner() && character.m_nview.GetZDO().GetOwner() == sender)
		{
			character.m_level = level;
			if (!StarLevelSystem.Installed)
			{
				character.m_onLevelSet?.Invoke(level);
			}
		}
	}

	private static bool TryGetLevel(GameObject target, out int level, out string name)
	{
		Character component = target.GetComponent<Character>();
		if (component != null)
		{
			level = component.m_nview.GetZDO().GetInt(ZDOVars.s_level, component.GetLevel());
			name = component.m_name;
			return true;
		}
		ItemDrop component2 = target.GetComponent<ItemDrop>();
		if (component2 != null && component2.m_itemData.m_stack == 1)
		{
			level = component2.m_itemData.m_quality;
			name = component2.m_itemData.m_shared.m_name;
			return true;
		}
		level = 0;
		name = null;
		return false;
	}

	private static bool BelowCap(int level)
	{
		if (!StarLevelSystem.Installed)
		{
			return level < 3;
		}
		return true;
	}
}
