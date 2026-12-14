using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;
using UnityEngine;

namespace ImpactfulSkills.patches;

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
				codeMatcher.InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Action<MineRock>>(ApplyIncreasedMiningDrops));
			}
			return codeMatcher.Instructions();
		}

		private static void ApplyIncreasedMiningDrops(MineRock __instance)
		{
			if (ValConfig.EnableMining.Value && Player.m_localPlayer != null)
			{
				IncreaseMiningDrops(__instance.m_dropItems, __instance.gameObject.transform.position);
			}
		}
	}

	[HarmonyPatch(typeof(MineRock), "AllDestroyed")]
	public static class LeviathanNeverRemovedByMining
	{
		public static bool Prefix(MineRock __instance, ref bool __result)
		{
			if (!ValConfig.ProtectLeviathansWhenMined.Value)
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
			if (ValConfig.ProtectLeviathansWhenMined.Value)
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

	[HarmonyPatch(typeof(MineRock5), "RPC_SetAreaHealth")]
	public static class Minerock5DestroyPatch
	{
		public static void Postfix(MineRock5 __instance, long sender, int index, float health)
		{
			if (ValConfig.EnableMining.Value && Player.m_localPlayer != null && !((double)health > 0.0))
			{
				Vector3 position = __instance.GetHitArea(index)?.m_bound.m_pos ?? __instance.gameObject.transform.position;
				IncreaseMiningDrops(__instance.m_dropItems, position);
			}
		}
	}

	[HarmonyPatch(typeof(Destructible), "Destroy")]
	public static class IncreaseDropsFromDestructibleRock
	{
		public static void Prefix(Destructible __instance, HitData hit)
		{
			if (ValConfig.EnableMining.Value && __instance.m_destructibleType == DestructibleType.Default && __instance.m_destructibleType != DestructibleType.Tree && hit != null && Player.m_localPlayer != null && !(hit.m_attacker != Player.m_localPlayer.GetZDOID()))
			{
				IncreaseDestructibleMineDrops(__instance);
			}
		}
	}

	private static readonly int rockmask = LayerMask.GetMask("static_solid", "Default_small", "Default");

	private static Collider[] current_aoe_strike = null;

	private static bool rockbreaker_running = false;

	private static readonly List<string> skipIncreaseDrops = new List<string> { "LeatherScraps", "WitheredBone" };

	private static float rockbreakerActivatedAt = 0f;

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

	private static void ClearSweepState()
	{
		rockbreaker_running = false;
		current_aoe_strike = null;
		sweep_leviathan = null;
		leviathan_reaction_rolled = false;
	}

	private static void UnallowedMinablesChanged(object s, EventArgs e)
	{
		try
		{
			List<string> list = new List<string>();
			string[] array = ValConfig.SkipNonRockDropPrefabs.Value.Split(new char[1] { ',' });
			foreach (string item in array)
			{
				list.Add(item);
			}
			if (list.Count > 0)
			{
				skipIncreaseDrops.Clear();
				skipIncreaseDrops.AddRange(list);
			}
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing SkipNonRockDropPrefabs: {arg}");
		}
	}

	public static void SetupMining()
	{
		try
		{
			string[] array = ValConfig.SkipNonRockDropPrefabs.Value.Split(new char[1] { ',' });
			foreach (string item in array)
			{
				skipIncreaseDrops.Add(item);
			}
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing SkipNonRockDropPrefabs, defaults will be used.: {arg}");
			skipIncreaseDrops.AddRange(new List<string> { "LeatherScraps", "WitheredBone" });
		}
		ValConfig.SkipNonRockDropPrefabs.SettingChanged += UnallowedMinablesChanged;
	}

	public static void ModifyPickaxeDmg(HitData hit, MineRock instance = null, MineRock5 instance5 = null)
	{
		if (!ValConfig.EnableMining.Value || hit == null || Player.m_localPlayer == null || hit.m_attacker != Player.m_localPlayer.GetZDOID())
		{
			return;
		}
		float skillFactor = Player.m_localPlayer.GetSkillFactor(Skills.SkillType.Pickaxes);
		float num = SkillCaps.BonusFactor(skillFactor, ValConfig.MiningBonusesPastLevel100);
		float num2 = (float)(1.0 + (double)ValConfig.MiningDmgMod.Value * ((double)num * 100.0) / 100.0);
		Logger.LogDebug($"Player mining dmg multiplier: {num2}");
		hit.m_damage.m_pickaxe *= num2;
		if (ValConfig.EnableMiningCritHit.Value && Mathf.Round(skillFactor * 100f) >= (float)ValConfig.RequiredLevelForMiningCrit.Value && (double)UnityEngine.Random.value <= (double)ValConfig.ChanceForMiningCritHit.Value)
		{
			Logger.LogDebug("Mining Critical hit activated");
			hit.m_damage.m_pickaxe *= ValConfig.CriticalHitDmgMult.Value;
		}
		if ((double)hit.m_damage.m_pickaxe <= 0.0 || !ValConfig.AOEFeaturesEnabled)
		{
			return;
		}
		Leviathan leviathan = null;
		if (ValConfig.ProtectLeviathansWhenMined.Value)
		{
			leviathan = ((instance != null) ? instance.GetComponentInParent<Leviathan>() : ((instance5 != null) ? instance5.GetComponentInParent<Leviathan>() : null));
			if (leviathan != null)
			{
				ZNetView component = leviathan.GetComponent<ZNetView>();
				if (component == null || !component.IsValid() || !component.IsOwner())
				{
					Logger.LogDebug("Leviathan is owned by another peer, skipping mining sweeps.");
					return;
				}
			}
		}
		if (rockbreaker_running && rockbreakerActivatedAt + ValConfig.RockbreakerSafetyResetTimeout.Value < Time.realtimeSinceStartup)
		{
			ClearSweepState();
		}
		if (!rockbreaker_running && current_aoe_strike == null)
		{
			float value = UnityEngine.Random.value;
			float num3 = num * ValConfig.RockBreakerMaxChance.Value;
			Logger.LogDebug($"Rock breaker roll: {value} <= {num3}");
			if (ValConfig.EnableMiningRockBreaker.Value && Mathf.Round(skillFactor * 100f) >= (float)ValConfig.RockBreakerRequiredLevel.Value && (double)value <= (double)num3)
			{
				Logger.LogDebug("Rock breaker activated!");
				hit.m_damage.m_pickaxe = ValConfig.RockBreakerDamage.Value;
				rockbreaker_running = true;
				rockbreakerActivatedAt = Time.realtimeSinceStartup;
				if (instance != null && Player.m_localPlayer != null)
				{
					Logger.LogDebug("Rock breaker activated on minerock");
					current_aoe_strike = instance.m_hitAreas;
					ArmLeviathanGate(leviathan);
					Player.m_localPlayer.StartCoroutine(MineAoeDamage(instance.m_hitAreas, hit));
				}
				else
				{
					ClearSweepState();
				}
				if (!(instance5 != null))
				{
					return;
				}
				if (Player.m_localPlayer != null)
				{
					Logger.LogDebug("Rock breaker activated on minerock5");
					List<Collider> list = new List<Collider>();
					foreach (MineRock5.HitArea hitArea in instance5.m_hitAreas)
					{
						list.Add(hitArea.m_collider);
					}
					current_aoe_strike = list.ToArray();
					ArmLeviathanGate(leviathan);
					Player.m_localPlayer.StartCoroutine(MineAoeDamage(list.ToArray(), hit));
				}
				else
				{
					ClearSweepState();
				}
				return;
			}
		}
		if (!ValConfig.EnableMiningAOE.Value || Mathf.Round(skillFactor * 100f) < ValConfig.MiningAOELevel.Value || current_aoe_strike != null)
		{
			return;
		}
		float num4 = ValConfig.ChanceForAOEOnHit.Value;
		if (ValConfig.ChanceForAOEOnHitScalesWithSkill.Value)
		{
			num4 -= 1f * num;
		}
		if (num4 < 0f)
		{
			num4 = 0f;
		}
		float value2 = UnityEngine.Random.value;
		if (value2 < num4)
		{
			Logger.LogDebug(string.Format($"AOE Mining failed roll: {value2} < {num4}", Array.Empty<object>()));
			return;
		}
		Logger.LogDebug($"Player mining aoe activated: {value2} > {num4}");
		Vector3 point = hit.m_point;
		double num5 = (double)ValConfig.MiningAOERange.Value * (double)num;
		int layerMask = rockmask;
		Collider[] mine_targets = (current_aoe_strike = Physics.OverlapSphere(point, (float)num5, layerMask));
		ArmLeviathanGate(leviathan);
		if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.StartCoroutine(MineAoeDamage(mine_targets, hit));
		}
		else
		{
			ClearSweepState();
		}
	}

	public static bool ArrayContains(Collider[] group, Collider target)
	{
		for (int i = 0; i < group.Length; i++)
		{
			if (group[i] == target)
			{
				return true;
			}
		}
		return false;
	}

	private static IEnumerator MineAoeDamage(Collider[] mine_targets, HitData aoedmg)
	{
		MineRock5 minerock5 = null;
		MineRock minerock6 = null;
		bool flag = true;
		int iterations = 0;
		try
		{
			foreach (Collider collider in mine_targets)
			{
				MineRock componentInParent = collider.gameObject.GetComponentInParent<MineRock>();
				if (componentInParent != null)
				{
					minerock6 = componentInParent;
					flag = true;
					break;
				}
				MineRock5 componentInParent2 = collider.gameObject.GetComponentInParent<MineRock5>();
				if (componentInParent2 != null)
				{
					minerock5 = componentInParent2;
					flag = false;
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Logger.LogWarning("Exception trying to get minerock parent object, AOE mining skipped: " + ex.Message);
			ClearSweepState();
			yield break;
		}
		try
		{
			if ((!(minerock6 != null) && !(minerock5 != null)) || mine_targets == null)
			{
				yield break;
			}
			Collider[] colliderArray;
			int index;
			if (flag)
			{
				colliderArray = mine_targets;
				index = 0;
				while (index < colliderArray.Length && colliderArray != null && !(minerock6 == null))
				{
					Collider obj_collider = colliderArray[index];
					int i;
					if (!(obj_collider == null))
					{
						i = iterations + 1;
						iterations = i;
						if (iterations % ValConfig.MinehitsPerInterval.Value == 0)
						{
							yield return new WaitForFixedUpdate();
						}
						if (minerock6 == null || minerock6.m_nview == null || !minerock6.m_nview.IsValid())
						{
							break;
						}
						if (ArrayContains(minerock6.m_hitAreas, obj_collider))
						{
							Logger.LogDebug("AOE Damage applying to minerock");
							aoedmg.m_point = obj_collider.bounds.center;
							aoedmg.m_hitCollider = obj_collider;
							minerock6.Damage(aoedmg);
						}
					}
					i = index + 1;
					index = i;
				}
				yield break;
			}
			colliderArray = mine_targets;
			index = 0;
			while (index < colliderArray.Length && colliderArray != null && !(minerock5 == null))
			{
				Collider obj_collider = colliderArray[index];
				int i;
				if (!(obj_collider == null))
				{
					i = iterations + 1;
					iterations = i;
					if (iterations % ValConfig.MinehitsPerInterval.Value == 0)
					{
						yield return new WaitForFixedUpdate();
					}
					if (minerock5 == null || minerock5.m_nview == null || !minerock5.m_nview.IsValid() || minerock5.m_allDestroyed)
					{
						break;
					}
					int areaIndex = minerock5.GetAreaIndex(obj_collider);
					if (areaIndex >= 0)
					{
						Logger.LogDebug($"AOE Damage applying to minerock5 index: {areaIndex}");
						aoedmg.m_point = obj_collider.bounds.center;
						aoedmg.m_hitCollider = obj_collider;
						minerock5.DamageArea(areaIndex, aoedmg);
					}
				}
				i = index + 1;
				index = i;
			}
		}
		finally
		{
			ClearSweepState();
		}
	}

	public static void IncreaseDestructibleMineDrops(Destructible dmine)
	{
		if (!(dmine.m_spawnWhenDestroyed != null))
		{
			Vector3 position = dmine.transform.position;
			DropOnDestroyed component = dmine.GetComponent<DropOnDestroyed>();
			if (!(component == null) && component.m_dropWhenDestroyed != null)
			{
				IncreaseMiningDrops(component.m_dropWhenDestroyed, position);
			}
		}
	}

	public static void IncreaseMiningDrops(DropTable drops, Vector3 position, HitData hitdata = null)
	{
		float num = Vector3.Distance(Player.m_localPlayer.transform.position, position);
		if (num > ValConfig.DistanceMiningDropMultiplierChecks.Value)
		{
			Logger.LogDebug($"Player too far away from rock to get increased loot: {num}");
			return;
		}
		float bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Pickaxes, ValConfig.MiningBonusesPastLevel100);
		float num2 = ValConfig.MiningLootFactor.Value * (bonusSkillFactor * 100f);
		float num3 = (ValConfig.MiningLootFactor.Value - 1f) * (bonusSkillFactor * 100f);
		Dictionary<GameObject, int> dictionary = new Dictionary<GameObject, int>();
		if (drops.m_drops != null)
		{
			foreach (DropTable.DropData drop in drops.m_drops)
			{
				if (ValConfig.SkipNonRockDropIncreases.Value && skipIncreaseDrops.Contains(drop.m_item.name))
				{
					continue;
				}
				float value = UnityEngine.Random.value;
				float num4 = drops.m_dropChance;
				if (ValConfig.SkillLevelBonusEnabledForMiningDropChance.Value)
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
				if (ValConfig.ReducedChanceDropsForLowAmountDrops.Value && (double)num6 > 0.0 && (double)num7 > 0.0 && num6 != 1f)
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
					if (ValConfig.FractionalDropsAsChance.Value && value3 <= num6)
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
			Player.m_localPlayer.StartCoroutine(DropItemsAsync(dictionary, position, 1f));
		}
	}

	private static IEnumerator DropItemsAsync(Dictionary<GameObject, int> drops, Vector3 centerPos, float dropArea)
	{
		int obj_spawns = 0;
		foreach (KeyValuePair<GameObject, int> drop in drops)
		{
			bool set_stack_size = false;
			int max_stack_size = 0;
			GameObject item = drop.Key;
			int amount = drop.Value;
			Logger.LogDebug($"Dropping {item.name} {amount}");
			int i = 0;
			while (i < amount)
			{
				if (obj_spawns > 0 && obj_spawns % 10 == 0)
				{
					yield return new WaitForSeconds(0.1f);
				}
				GameObject gameObject = UnityEngine.Object.Instantiate(item, centerPos, Quaternion.identity);
				int num = obj_spawns + 1;
				obj_spawns = num;
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				if (!set_stack_size)
				{
					set_stack_size = true;
					if ((bool)component)
					{
						max_stack_size = component.m_itemData.m_shared.m_maxStackSize;
					}
				}
				if (component != null)
				{
					int num2 = amount - i;
					if (num2 > 0)
					{
						if (amount > max_stack_size)
						{
							component.m_itemData.m_stack = max_stack_size;
							i += max_stack_size;
						}
						else
						{
							component.m_itemData.m_stack = num2;
							i += num2;
						}
					}
					component.m_itemData.m_worldLevel = (byte)Game.m_worldLevel;
				}
				Rigidbody component2 = gameObject.GetComponent<Rigidbody>();
				if ((bool)component2)
				{
					Vector3 insideUnitSphere = UnityEngine.Random.insideUnitSphere;
					if ((double)insideUnitSphere.y < 0.0)
					{
						insideUnitSphere.y = 0f - insideUnitSphere.y;
					}
					component2.AddForce(insideUnitSphere * 5f, ForceMode.VelocityChange);
				}
				num = i + 1;
				i = num;
			}
		}
	}
}
