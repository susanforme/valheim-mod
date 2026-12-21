using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class AnimalTaming
{
	private class CalmState
	{
		public float lastAttacked = float.NegativeInfinity;

		public float nextFoodCheck;

		public bool foodNearby;
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	public static class PublishLevelOnSpawn
	{
		private static void Postfix(Player __instance)
		{
			PublishLevel(__instance);
		}
	}

	[HarmonyPatch(typeof(Player), "OnSkillLevelup")]
	public static class PublishLevelOnLevelUp
	{
		private static void Postfix(Player __instance, Skills.SkillType skill)
		{
			if (skill == AnimalWhisper.AnimalHandling)
			{
				PublishLevel(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(BaseAI), "FindEnemy")]
	public static class CalmCreaturesIgnoreSkilledPlayers
	{
		private static void Postfix(BaseAI __instance, ref Character __result)
		{
			if (__result != null && __instance is MonsterAI ai && ShouldStayCalm(ai, __result))
			{
				__result = null;
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
	public static class CalmCreaturesDropSkilledPlayers
	{
		private static void Postfix(MonsterAI __instance, ref bool canHearTarget, ref bool canSeeTarget)
		{
			if (!(__instance.m_targetCreature == null) && ShouldStayCalm(__instance, __instance.m_targetCreature))
			{
				__instance.m_targetCreature = null;
				canHearTarget = false;
				canSeeTarget = false;
				__instance.SetTargetInfo(ZDOID.None);
				if (__instance.IsAlerted())
				{
					__instance.SetAlerted(alert: false);
				}
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "OnDamaged")]
	public static class CalmEndsWhenAttacked
	{
		private static void Postfix(MonsterAI __instance, Character attacker)
		{
			if (attacker != null)
			{
				MarkAttacked(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "RPC_OnNearProjectileHit")]
	public static class CalmEndsOnNearMiss
	{
		private static void Postfix(MonsterAI __instance)
		{
			if (__instance.m_nview.IsOwner() && !ZoneSystem.instance.GetGlobalKey(GlobalKeys.PassiveMobs))
			{
				MarkAttacked(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Tameable), "Awake")]
	public static class RegisterHandFeedRPC
	{
		private static void Postfix(Tameable __instance)
		{
			if (!(__instance.m_nview == null) && __instance.m_nview.IsValid())
			{
				var view = __instance.m_nview;
				view.Register<int, string>(AllInOne.NetworkProtocol.HandFeed, (sender, token, prefab) =>
				{
					if (!HandFeedingEnabled || !view.IsValid() || !view.IsOwner() || __instance.IsTamed() ||
						!__instance.m_monsterAI || __instance.m_monsterAI.IsAlerted() || HandFeedCooldownLeft(__instance) > 0f) return;
					var food = ObjectDB.instance.GetItemPrefab(prefab)?.GetComponent<ItemDrop>();
					if (!food || !__instance.m_monsterAI.CanConsume(food.m_itemData)) return;
					foreach (var player in Player.GetAllPlayers())
					{
						if (!player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid() ||
							player.m_nview.GetZDO().GetOwner() != sender || Vector3.Distance(player.transform.position, view.transform.position) > 6f) continue;
						float percent = Mathf.Max(0, Mathf.LerpUnclamped(PerkConfig.TamingHandFeedMinPercent.Value,
							PerkConfig.TamingHandFeedMaxPercent.Value, PublishedSkillFactor(player)));
						var state = feeding.GetOrCreateValue(__instance);
						if (state.LastSender == sender && state.LastToken == token) return;
						state.LastSender = sender;
						state.LastToken = token;
						RPC_HandFeed(__instance, percent / 100f);
						view.InvokeRPC(sender, AllInOne.NetworkProtocol.FeedReply, token, percent);
						return;
					}
				});
				view.Register<int, float>(AllInOne.NetworkProtocol.FeedReply, (sender, token, percent) =>
				{
					if (!view.IsValid() || view.GetZDO().GetOwner() != sender || !Player.m_localPlayer ||
						!feeding.TryGetValue(__instance, out var state) || state.Token != token || state.Item == null) return;
					var item = state.Item;
					state.Item = null;
					var player = Player.m_localPlayer;
					if (!player.GetInventory().RemoveOneItem(item)) return;
					__instance.m_sootheEffect.Create(__instance.m_character.GetCenterPoint(), Quaternion.identity);
					AnimalWhisper.Award(player, PerkConfig.TamingHandFeedXP.Value, "Hand feeding");
					player.Message(MessageHud.MessageType.TopLeft, Loc.GameText("$taming_fed")
						.Replace("{0}", Loc.GameText(__instance.m_character.m_name)).Replace("{1}", Mathf.RoundToInt(percent).ToString()));
				});

			}
		}
	}

	[HarmonyPatch(typeof(Tameable), "UseItem")]
	public static class HandFeed
	{
		[HarmonyPostfix]
		private static void AllInOne_HandFeed(Tameable __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result, bool __runOriginal)
		{
			if (!__runOriginal || __result || !HandFeedingEnabled || item == null || user == null || user != Player.m_localPlayer)
			{
				return;
			}
			MonsterAI monsterAI = __instance.m_monsterAI;
			if (monsterAI == null || __instance.m_character == null || __instance.IsTamed() || !__instance.m_nview.IsValid() || !monsterAI.CanConsume(item))
			{
				return;
			}
			__result = true;
			Player localPlayer = Player.m_localPlayer;
			string newValue = Loc.GameText(__instance.m_character.m_name);
			if (monsterAI.IsAlerted())
			{
				localPlayer.Message(MessageHud.MessageType.Center, Loc.GameText("$taming_feed_frightened").Replace("{0}", newValue));
				return;
			}
			float num = HandFeedCooldownLeft(__instance);
			if (num > 0f)
			{
				string msg = Loc.GameText("$taming_feed_not_ready").Replace("{0}", newValue).Replace("{1}", Mathf.CeilToInt(num).ToString());
				localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
			else if (item.m_dropPrefab)
			{
				var state = feeding.GetOrCreateValue(__instance);
				if (state.Item != null && Time.unscaledTime < state.Deadline) return;
				state.Item = item;
				state.Deadline = Time.unscaledTime + 4;
				state.Token = ++serial;
				__instance.m_nview.InvokeRPC(AllInOne.NetworkProtocol.HandFeed, state.Token, item.m_dropPrefab.name);
			}
		}
	}

	private sealed class Feed
	{
		internal ItemDrop.ItemData Item;
		internal float Deadline;
		internal int Token, LastToken;
		internal long LastSender;
	}

	private static int serial;
	private static readonly ConditionalWeakTable<Tameable, Feed> feeding = new();

	private static readonly int AnimalHandlingLevelKey = AllInOne.SaveKeys.Handling.GetStableHashCode();

	internal static readonly int HandFedTimeKey = AllInOne.SaveKeys.HandFed.GetStableHashCode();

	private const float FoodCheckInterval = 2f;

	private static readonly ConditionalWeakTable<MonsterAI, CalmState> calmStates = new ConditionalWeakTable<MonsterAI, CalmState>();

	private static readonly Collider[] foodColliders = new Collider[128];

	private static int itemMask;

	private static bool CalmEnabled
	{
		get
		{
			if (AnimalWhisper.PerksActive)
			{
				return PerkConfig.EnableTamingCalm.Value;
			}
			return false;
		}
	}

	internal static bool HandFeedingEnabled
	{
		get
		{
			if (AllInOne.Settings.Ready && AnimalWhisper.PerksActive)
			{
				return PerkConfig.EnableTamingHandFeeding.Value;
			}
			return false;
		}
	}

	internal static bool IsBeingTamed(Tameable tameable)
	{
		if (tameable == null || tameable.m_nview == null || !tameable.m_nview.IsValid() || tameable.IsTamed())
		{
			return false;
		}
		if (tameable.GetTameness() <= 0)
		{
			return !tameable.IsHungry();
		}
		return true;
	}

	private static void PublishLevel(Player player)
	{
		if (!(player != Player.m_localPlayer) && !(player.m_nview == null) && player.m_nview.IsValid())
		{
			player.m_nview.GetZDO().Set(AnimalHandlingLevelKey, Mathf.FloorToInt(player.GetSkillLevel(AnimalWhisper.AnimalHandling)));
		}
	}

	internal static int PublishedLevel(Player player)
	{
		if (player.m_nview == null || !player.m_nview.IsValid())
		{
			return 0;
		}
		return player.m_nview.GetZDO().GetInt(AnimalHandlingLevelKey);
	}

	internal static float PublishedSkillFactor(Player player)
	{
		return SkillCaps.BonusFactor((float)PublishedLevel(player) / 100f, PerkConfig.AnimalHandlingBonusesPastLevel100);
	}

	internal static bool ShouldStayCalm(MonsterAI ai, Character target)
	{
		if (!(target is Player player) || !CalmEnabled)
		{
			return false;
		}
		Tameable tamable = ai.m_tamable;
		if (tamable == null || ai.m_character == null || ai.m_character.IsTamed() || ai.HuntPlayer())
		{
			return false;
		}
		if (PublishedLevel(player) < PerkConfig.TamingCalmLevel.Value)
		{
			return false;
		}
		CalmState orCreateValue = calmStates.GetOrCreateValue(ai);
		if (Time.time - orCreateValue.lastAttacked < PerkConfig.TamingCalmAttackedCooldown.Value)
		{
			return false;
		}
		if (tamable.IsHungry())
		{
			return HasFoodNearby(ai, orCreateValue);
		}
		return true;
	}

	private static bool HasFoodNearby(MonsterAI ai, CalmState state)
	{
		if (AllInOne.Logistics.GroundStorage.IsPlayerDrop(ai.m_consumeTarget))
		{
			return true;
		}
		if (Time.time < state.nextFoodCheck)
		{
			return state.foodNearby;
		}
		state.nextFoodCheck = Time.time + 2f;
		state.foodNearby = false;
		if (itemMask == 0)
		{
			itemMask = LayerMask.GetMask("item");
		}
		int num = Physics.OverlapSphereNonAlloc(ai.transform.position, ai.m_consumeSearchRange, foodColliders, itemMask);
		for (int i = 0; i < num; i++)
		{
			Rigidbody attachedRigidbody = foodColliders[i].attachedRigidbody;
			ItemDrop itemDrop = ((attachedRigidbody != null) ? attachedRigidbody.GetComponent<ItemDrop>() : null);
			if (AllInOne.Logistics.GroundStorage.IsPlayerDrop(itemDrop) && itemDrop.m_itemData != null && ai.CanConsume(itemDrop.m_itemData))
			{
				state.foodNearby = true;
				break;
			}
		}
		return state.foodNearby;
	}

	private static void MarkAttacked(MonsterAI ai)
	{
		if (!(ai.m_tamable == null) && !(ai.m_character == null) && !ai.m_character.IsTamed())
		{
			calmStates.GetOrCreateValue(ai).lastAttacked = Time.time;
		}
	}

	internal static float HandFeedCooldownLeft(Tameable tameable)
	{
		if (ZNet.instance == null || tameable.m_nview == null || !tameable.m_nview.IsValid())
		{
			return 0f;
		}
		var record = tameable.m_nview.GetZDO();
		long num = record.GetLong(HandFedTimeKey, -1L);
		if (num < 0 && tameable.m_nview.IsOwner())
		{
			num = record.GetLong("ISKILL_HandFedTime".GetStableHashCode(), 0L);
			if (num < 0 || num > DateTime.MaxValue.Ticks) return float.MaxValue;
			record.Set(HandFedTimeKey, num);
		}
		if (num < 0 || num > DateTime.MaxValue.Ticks) return 0f;
		if (num == 0L)
		{
			return 0f;
		}
		float value = PerkConfig.TamingHandFeedCooldown.Value;
		float num2 = (float)(ZNet.instance.GetTime() - new DateTime(num)).TotalSeconds;
		return Mathf.Clamp(value - num2, 0f, value);
	}

	private static void RPC_HandFeed(Tameable tameable, float fraction)
	{
		if (HandFeedingEnabled && !(tameable == null) && tameable.m_nview.IsValid() && tameable.m_nview.IsOwner() && !tameable.IsTamed() && !(HandFeedCooldownLeft(tameable) > 0f))
		{
			ZDO zDO = tameable.m_nview.GetZDO();
			zDO.Set(HandFedTimeKey, ZNet.instance.GetTime().Ticks);
			tameable.ResetFeedingTimer();
			if (tameable.m_monsterAI != null)
			{
				tameable.m_monsterAI.SetDespawnInDay(despawn: false);
				tameable.m_monsterAI.SetEventCreature(despawn: false);
			}
			float num = Mathf.Max(0f, tameable.GetRemainingTime() - Mathf.Clamp01(fraction) * tameable.m_tamingTime);
			zDO.Set(ZDOVars.s_tameTimeLeft, num);
			if (num <= 0f)
			{
				tameable.Tame();
			}
		}
	}
}
