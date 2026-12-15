using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Mining
{
	[HarmonyPatch(typeof(MineRock), "Damage")]
	public static class MinerockDmgPatch
	{
		public static void Prefix(HitData hit, MineRock __instance)
		{
			ModifyPickaxeDmg(hit, __instance);
		}
	}

	[HarmonyPatch(typeof(MineRock), "RPC_Hit")]
	public static class MinerockDropsPatch
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchEndForward("Unable to patch Minerock Drop increase.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(MineRock), "m_destroyedEffect"))) && codeMatcher.TryMatchEndForward("Unable to patch Minerock Drop increase.", new CodeMatch(OpCodes.Pop)))
			{
				codeMatcher.InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_2), Transpilers.EmitDelegate<Action<MineRock, HitData>>(ApplyIncreasedMiningDrops));
			}
			return codeMatcher.Instructions();
		}

		private static void ApplyIncreasedMiningDrops(MineRock rock, HitData hit)
		{
			if (Owned(rock.m_nview)) IncreaseMiningDrops(rock.m_dropItems, hit.m_point, hit);
		}
	}

	[HarmonyPatch(typeof(MineRock), "AllDestroyed")]
	public static class LeviathanNeverRemovedByMining
	{
		public static bool Prefix(MineRock __instance, ref bool __result)
		{
			if (!Settings.Ready || !PerkConfig.ProtectLeviathansWhenMined.Value)
			{
				return true;
			}
			if (__instance.GetComponent<Leviathan>() == null)
			{
				return true;
			}
			Logger.LogDebug("Blocked MineRock from removing a leviathan; sink will be scheduled instead.");
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(MineRock), "RPC_Hit")]
	public static class LeviathanSinksWhenMinedOut
	{
		public static void Postfix(MineRock __instance)
		{
			if (Settings.Ready && PerkConfig.ProtectLeviathansWhenMined.Value)
			{
				Leviathan component = __instance.GetComponent<Leviathan>();
				if (!(component == null) && !(__instance.m_nview == null) && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && !component.m_left && !component.IsInvoking("Leave") && AllAreasDestroyed(__instance))
				{
					Logger.LogDebug($"Leviathan mined out, sinking in {component.m_leaveDelay}s.");
					component.Invoke("Leave", component.m_leaveDelay);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Leviathan), "OnHit")]
	public static class LeviathanDiveRollGate
	{
		public static bool Prefix(Leviathan __instance)
		{
			if (sweep_leviathan == null || sweep_leviathan != __instance)
			{
				return true;
			}
			if (!leviathan_reaction_rolled)
			{
				leviathan_reaction_rolled = true;
				return true;
			}
			Logger.LogDebug("Suppressed a duplicate leviathan dive roll from a mining sweep.");
			return false;
		}
	}

	[HarmonyPatch(typeof(MineRock5), "Damage")]
	public static class Minerock5DmgPatch
	{
		public static void Prefix(HitData hit, MineRock5 __instance)
		{
			ModifyPickaxeDmg(hit, null, __instance);
		}
	}

	// DamageArea returns true exactly when the owner breaks an area.
	// RPC_SetAreaHealth broadcasts that result to every observing peer.
	[HarmonyPatch(typeof(MineRock5), "DamageArea")]
	public static class Minerock5DestroyPatch
	{
		private static void Postfix(MineRock5 __instance, HitData hit, bool __result, bool __runOriginal)
		{
			if (__runOriginal && __result && Owned(__instance.m_nview) && hit != null)
				IncreaseMiningDrops(__instance.m_dropItems, hit.m_point, hit);
		}
	}

	[HarmonyPatch(typeof(Destructible), "Destroy")]
	public static class IncreaseDropsFromDestructibleRock
	{
		private static void Prefix(Destructible __instance, HitData hit, bool __runOriginal)
		{
			if (!__runOriginal || !Owned(__instance.m_nview) || __instance.m_destructibleType != DestructibleType.Default ||
				__instance.m_spawnWhenDestroyed || hit == null || !(hit.m_damage.m_pickaxe > 0f)) return;
			var component = __instance.GetComponent<DropOnDestroyed>();
			if (component) IncreaseMiningDrops(component.m_dropWhenDestroyed, __instance.transform.position, hit);
		}
	}

	private static bool Owned(ZNetView view) =>
		Settings.Ready && PerkConfig.EnableMining.Value && view && view.IsValid() && view.IsOwner();

	private static readonly GatherWork Sweeps = new();
	private static int session;
	private static readonly HashSet<string> skipIncreaseDrops = new();
	private static Leviathan sweep_leviathan = null;

	private static bool leviathan_reaction_rolled = false;

	private static bool AllAreasDestroyed(MineRock rock)
	{
		for (int i = 0; i < rock.m_hitAreas.Length; i++)
		{
			if ((double)rock.m_nview.GetZDO().GetFloat("Health" + i, rock.GetHealth()) > 0.0)
			{
				return false;
			}
		}
		return true;
	}

	private static void ArmLeviathanGate(Leviathan leviathan)
	{
		sweep_leviathan = leviathan;
		leviathan_reaction_rolled = false;
	}

	internal static void ResetSession()
	{
		++session;
		Sweeps.Reset();
		ArmLeviathanGate(null);
	}

	private static void UnallowedMinablesChanged(object s, EventArgs e)
	{
		skipIncreaseDrops.Clear();
		foreach (var entry in PerkConfig.SkipNonRockDropPrefabs.Value.Split(','))
			if (!string.IsNullOrWhiteSpace(entry)) skipIncreaseDrops.Add(entry.Trim());
	}

	public static void SetupMining()
	{
		UnallowedMinablesChanged(null, null);
		PerkConfig.SkipNonRockDropPrefabs.SettingChanged += UnallowedMinablesChanged;
	}

	public static void ModifyPickaxeDmg(HitData hit, MineRock instance = null, MineRock5 instance5 = null)
	{
		if (!Settings.Ready || !PerkConfig.EnableMining.Value || hit == null || !(hit.m_damage.m_pickaxe > 0f) ||
			!Player.m_localPlayer || hit.m_attacker != Player.m_localPlayer.GetZDOID()) return;
		var player = Player.m_localPlayer;
		float skill = player.GetSkillFactor(Skills.SkillType.Pickaxes);
		float factor = SkillCaps.BonusFactor(skill, PerkConfig.MiningBonusesPastLevel100);
		float level = Mathf.Round(skill * 100f);
		// Ordinary damage bonuses apply once on the owner in MiningSkillBonus.
		if (PerkConfig.EnableMiningCritHit.Value)
		{
			float chanceCrit = PerkConfig.ChanceForMiningCritHit.Value *
				RewardCurve.Fixed(level, PerkConfig.RequiredLevelForMiningCrit.Value, PerkConfig.LinearRewards.Value);
			if (chanceCrit > 0f && UnityEngine.Random.value < chanceCrit)
				hit.m_damage.m_pickaxe *= PerkConfig.CriticalHitDmgMult.Value;
		}
		if (!PerkConfig.AOEFeaturesEnabled || (!instance && !instance5) || !hit.m_hitCollider ||
			VeinMine.Handles(instance ? instance.m_dropItems : instance5.m_dropItems)) return;

		var leviathan = PerkConfig.ProtectLeviathansWhenMined.Value
			? (instance ? instance.GetComponentInParent<Leviathan>() : instance5.GetComponentInParent<Leviathan>()) : null;
		if (leviathan && !Owned(leviathan.GetComponent<ZNetView>())) return;
		bool breaker = PerkConfig.EnableMiningRockBreaker.Value && level >= PerkConfig.RockBreakerRequiredLevel.Value &&
			UnityEngine.Random.value < factor * PerkConfig.RockBreakerMaxChance.Value;
		float chance = PerkConfig.ChanceForAOEOnHit.Value;
		if (PerkConfig.ChanceForAOEOnHitScalesWithSkill.Value) chance = Mathf.Lerp(chance, 1f, factor);
		if (!breaker && (!PerkConfig.EnableMiningAOE.Value || level < PerkConfig.MiningAOELevel.Value ||
			UnityEngine.Random.value >= chance)) return;
		int token = Sweeps.Begin(Time.realtimeSinceStartup, PerkConfig.RockbreakerSafetyResetTimeout.Value);
		if (token == 0) return;
		if (breaker) hit.m_damage.m_pickaxe = PerkConfig.RockBreakerDamage.Value;
		ArmLeviathanGate(leviathan);
		player.StartCoroutine(MineAoeDamage(instance, instance5, hit.Clone(), token, breaker, PerkConfig.MiningAOERange.Value * factor));
	}

	// Restrict the sweep to the struck rock. Send separate hits through the
	// owner RPC instead of recursively entering Damage or writing a remote area.
	private static IEnumerator MineAoeDamage(MineRock rock, MineRock5 modern, HitData source, int token, bool breaker, float radius)
	{
		try
		{
			yield return null;
			if (!rock && !modern) yield break;
			var view = rock ? rock.m_nview : modern.m_nview;
			int count = rock ? rock.m_hitAreas.Length : modern.m_hitAreas.Count;
			int sent = 0;
			for (int i = 0; i < count; i++)
			{
				if (!Sweeps.Active(token) || !Settings.Ready || !PerkConfig.EnableMining.Value || !PerkConfig.AOEFeaturesEnabled ||
					!(breaker ? PerkConfig.EnableMiningRockBreaker.Value : PerkConfig.EnableMiningAOE.Value) ||
					!Player.m_localPlayer || Player.m_localPlayer.IsDead() || source.m_attacker != Player.m_localPlayer.GetZDOID() ||
					!view || !view.IsValid() || !rock && (!modern || modern.m_allDestroyed)) yield break;
				var area = rock ? rock.GetHitArea(i) : modern.GetHitArea(i)?.m_collider;
				if (!area || area == source.m_hitCollider || !area.enabled ||
					!breaker && area.bounds.SqrDistance(source.m_point) > radius * radius ||
					!PrivateArea.CheckAccess(area.bounds.center, 0f, flash: false)) continue;
				var hit = source.Clone();
				hit.m_point = area.bounds.center;
				hit.m_hitCollider = area;
				hit.m_radius = 0;
				view.InvokeRPC(rock ? "Hit" : "RPC_Damage", hit, i);
				if (++sent % Math.Max(1, PerkConfig.MinehitsPerInterval.Value) == 0) yield return new WaitForFixedUpdate();
			}
		}
		finally
		{
			if (Sweeps.Active(token)) ArmLeviathanGate(null);
			Sweeps.End(token);
		}
	}

	private static void IncreaseMiningDrops(DropTable drops, Vector3 position, HitData hit)
	{
		if (drops?.m_drops == null || !(hit?.GetAttacker() is Player player) || !player ||
			!WorldAccess.Within(player.transform.position, position, PerkConfig.DistanceMiningDropMultiplierChecks.Value)) return;
		float bonusSkillFactor = SkillCaps.BonusFactor(GatherWork.Level(hit, Skills.SkillType.Pickaxes, PerkConfig.MiningBonusesPastLevel100.Value) / 100f,
			PerkConfig.MiningBonusesPastLevel100);
		if (!(bonusSkillFactor > 0) || PerkConfig.MiningLootFactor.Value <= 1f) return;
		float num2 = PerkConfig.MiningLootFactor.Value * (bonusSkillFactor * 100f);
		float num3 = (PerkConfig.MiningLootFactor.Value - 1f) * (bonusSkillFactor * 100f);
		Dictionary<GameObject, int> dictionary = new Dictionary<GameObject, int>();
		if (drops.m_drops != null)
		{
			foreach (DropTable.DropData drop in drops.m_drops)
			{
				if (!drop.m_item || PerkConfig.SkipNonRockDropIncreases.Value && skipIncreaseDrops.Contains(drop.m_item.name))
				{
					continue;
				}
				float value = UnityEngine.Random.value;
				float num4 = drops.m_dropChance;
				if (PerkConfig.SkillLevelBonusEnabledForMiningDropChance.Value)
				{
					num4 = (float)((double)(num2 * drops.m_dropChance) / 100.0);
				}
				if ((double)num4 > 1.0)
				{
					num4 = 1f;
				}
				Logger.LogDebug($"Mining rock check roll: {num4} <= {value}");
				if (num4 <= value)
				{
					Logger.LogDebug("Mining rock drop increase: " + drop.m_item.name + " failed drop roll");
					continue;
				}
				int num5 = 0;
				Logger.LogDebug($"Mining rock drop current: {drops.m_dropMin}, max_drop: {drops.m_dropMax}");
				float num6 = (float)((double)((float)drops.m_dropMin * num3) / 100.0);
				float num7 = (float)((double)((float)drops.m_dropMax * num3) / 100.0);
				if (PerkConfig.ReducedChanceDropsForLowAmountDrops.Value && (double)num6 > 0.0 && (double)num7 > 0.0 && num6 != 1f)
				{
					float num8 = UnityEngine.Random.Range(num6, num7);
					float value2 = UnityEngine.Random.value;
					if (num8 <= value2)
					{
						Logger.LogDebug($"Mining rock drop increase: {drop.m_item.name} failed amount roll {num8} <= {value2}");
						continue;
					}
				}
				num5 = (((double)num6 != (double)num7) ? Mathf.RoundToInt(UnityEngine.Random.Range(num6, num7)) : Mathf.RoundToInt(num6));
				if (num5 < 1)
				{
					float value3 = UnityEngine.Random.value;
					if (PerkConfig.FractionalDropsAsChance.Value && value3 <= num6)
					{
						Logger.LogDebug($"Mining rock drop bonus result is less than 1. Roll success ({value3} <= {num6}) for dropping 1.");
						num5 = 1;
					}
					else
					{
						Logger.LogDebug($"Mining rock drop bonus result is less than 1. No bonus. ({value3} <= {num6})");
						num5 = 0;
					}
				}
				Logger.LogDebug(string.Format("Mining rock drop increase {0} min_drop: {1}, max_drop: {2} drop amount: {3}", new object[4]
				{
					drop.m_item.name,
					num6,
					num7,
					num5
				}));
				if (dictionary.ContainsKey(drop.m_item))
				{
					dictionary[drop.m_item] += num5;
				}
				else
				{
					dictionary.Add(drop.m_item, num5);
				}
			}
		}
		if (dictionary.Count != 0)
		{
			SkillServices.Instance.StartCoroutine(DropItemsAsync(dictionary, position, session));
		}
	}

	private static IEnumerator DropItemsAsync(Dictionary<GameObject, int> drops, Vector3 position, int world)
	{
		int spawned = 0;
		foreach (var drop in drops)
		{
			if (!drop.Key || !drop.Key.TryGetComponent(out ItemDrop prefab)) continue;
			int remaining = drop.Value;
			while (GatherWork.NextStack(ref remaining, prefab.m_itemData.m_shared.m_maxStackSize, out int count))
			{
				if (spawned > 0 && spawned % 10 == 0) yield return new WaitForSeconds(.1f);
				if (session != world || !Settings.Ready || !PerkConfig.EnableMining.Value || !prefab) yield break;
				var item = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
				item.m_itemData.m_stack = count;
				item.m_itemData.m_worldLevel = (byte)Game.m_worldLevel;
				if (item.TryGetComponent(out Rigidbody body))
				{
					var direction = UnityEngine.Random.insideUnitSphere;
					direction.y = Mathf.Abs(direction.y);
					body.AddForce(direction * 5f, ForceMode.VelocityChange);
				}
				++spawned;
			}
		}
	}
}
