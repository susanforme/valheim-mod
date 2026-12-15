using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Hunter_Legacy;

public static class AmmoUsageOverride
{
	private sealed class AmmoRule
	{
		public bool IgnorePrimary;
		public bool IgnoreSecondary;
	}

	private sealed class AttackState
	{
		public bool IgnoreAmmo;
		public string PrefabName;
		public bool Secondary;
	}

	[HarmonyPatch(typeof(Attack), "Clone")]
	private static class Attack_Clone_Patch
	{
		private static void Postfix(Attack __instance, Attack __result)
		{
			if (__instance != null && __result != null)
			{
				CloneSources[__result] = __instance;
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "Start")]
	private static class Attack_Start_Patch
	{
		private static void Prefix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon)
		{
			s_startingAttack = __instance;
			string prefabName = GetPrefabName(weapon);
			bool flag = false;
			bool flag2 = false;
			if (__instance != null && weapon != null && weapon.m_shared != null)
			{
				Attack value;
				if (__instance == weapon.m_shared.m_secondaryAttack)
				{
					flag = true;
					flag2 = true;
				}
				else if (__instance == weapon.m_shared.m_attack)
				{
					flag = false;
					flag2 = true;
				}
				else if (CloneSources.TryGetValue(__instance, out value))
				{
					if (value == weapon.m_shared.m_secondaryAttack)
					{
						flag = true;
						flag2 = true;
					}
					else if (value == weapon.m_shared.m_attack)
					{
						flag = false;
						flag2 = true;
					}
					CloneSources.Remove(__instance);
				}
			}
			bool ignoreAmmo = false;
			bool flag3 = false;
			if (TryGetRule(weapon, out prefabName, out var rule))
			{
				flag3 = true;
				if (flag2)
				{
					ignoreAmmo = (flag ? rule.IgnoreSecondary : rule.IgnorePrimary);
				}
			}
			AttackStates[__instance] = new AttackState
			{
				IgnoreAmmo = ignoreAmmo,
				PrefabName = prefabName,
				Secondary = flag
			};
			Log("Attack.Start | prefab=" + prefabName + " | sourceResolved=" + flag2 + " | attack=" + (flag ? "Secondary" : "Primary") + " | registered=" + flag3 + " | ignoreAmmo=" + ignoreAmmo);
		}

		private static Exception Finalizer(Exception __exception)
		{
			s_startingAttack = null;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Attack), "HaveAmmo", new Type[]
	{
		typeof(Humanoid),
		typeof(ItemDrop.ItemData)
	})]
	private static class Attack_HaveAmmo_Patch
	{
		private static bool Prefix(ref bool __result)
		{
			if (s_startingAttack == null)
			{
				return true;
			}
			if (!AttackStates.TryGetValue(s_startingAttack, out var value))
			{
				return true;
			}
			if (value == null || !value.IgnoreAmmo)
			{
				return true;
			}
			__result = true;
			Log("HaveAmmo BYPASSED | prefab=" + value.PrefabName + " | attack=" + (value.Secondary ? "Secondary" : "Primary"));
			return false;
		}
	}

	[HarmonyPatch(typeof(Attack), "EquipAmmoItem", new Type[]
	{
		typeof(Humanoid),
		typeof(ItemDrop.ItemData)
	})]
	private static class Attack_EquipAmmoItem_Patch
	{
		private static bool Prefix(ref bool __result)
		{
			if (s_startingAttack == null)
			{
				return true;
			}
			if (!AttackStates.TryGetValue(s_startingAttack, out var value))
			{
				return true;
			}
			if (value == null || !value.IgnoreAmmo)
			{
				return true;
			}
			__result = true;
			Log("EquipAmmoItem BYPASSED | prefab=" + value.PrefabName + " | attack=" + (value.Secondary ? "Secondary" : "Primary"));
			return false;
		}
	}

	[HarmonyPatch(typeof(Attack), "UseAmmo")]
	private static class Attack_UseAmmo_Patch
	{
		private static bool Prefix(Attack __instance, ref ItemDrop.ItemData ammoItem, ref bool __result)
		{
			if (!AttackStates.TryGetValue(__instance, out var value))
			{
				return true;
			}
			if (value == null || !value.IgnoreAmmo)
			{
				return true;
			}
			ammoItem = null;
			__result = true;
			Log("UseAmmo BYPASSED | prefab=" + value.PrefabName + " | attack=" + (value.Secondary ? "Secondary" : "Primary"));
			return false;
		}
	}

	[HarmonyPatch(typeof(Attack), "Stop")]
	private static class Attack_Stop_Patch
	{
		private static void Postfix(Attack __instance)
		{
			if (__instance != null)
			{
				AttackStates.Remove(__instance);
				CloneSources.Remove(__instance);
			}
		}
	}

	private const string SystemPrefix = "HL";
	private const bool DebugLogging = false;
	private const string LogPrefix = "[HL:AmmoUsageOverride]";
	private static readonly Dictionary<string, AmmoRule> Rules;
	private static readonly Dictionary<Attack, Attack> CloneSources;
	private static readonly Dictionary<Attack, AttackState> AttackStates;
	private static Attack s_startingAttack;
	static AmmoUsageOverride()
	{
		Rules = new Dictionary<string, AmmoRule>(StringComparer.OrdinalIgnoreCase);
		CloneSources = new Dictionary<Attack, Attack>();
		AttackStates = new Dictionary<Attack, AttackState>();
		Add("BowGoldenStrider_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowSapphireFalcon_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowAshenExile_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowEvoCoreBlackforest_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowEvoCoreSwamp_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowEvoCoreMountain_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowEvoCorePlains_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowEvoCoreMistlands_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("BowEvoCoreAshlandsNature_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreAshlandsNature_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreAshlandsBlood_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreBlackforest_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreMistlands_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreMountain_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCorePlains_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreSwamp_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreAshlandsLightning_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoCoreAshlandsNature_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowDemonHunter_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadeAshlandsFrost_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadeAshlandsSpirit_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadeBlackforest_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadeMistlands_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadeMountain_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadePlains_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
		Add("CrossbowEvoRenegadeSwamp_DO", ignoreAmmoPrimary: false, ignoreAmmoSecondary: true);
	}

	private static void Add(string prefabName, bool ignoreAmmoPrimary, bool ignoreAmmoSecondary)
	{
		if (!string.IsNullOrWhiteSpace(prefabName))
		{
			Rules[CleanPrefabName(prefabName)] = new AmmoRule
			{
				IgnorePrimary = ignoreAmmoPrimary,
				IgnoreSecondary = ignoreAmmoSecondary
			};
		}
	}

	private static bool TryGetRule(ItemDrop.ItemData weapon, out string prefabName, out AmmoRule rule)
	{
		prefabName = GetPrefabName(weapon);
		rule = null;
		if (string.IsNullOrEmpty(prefabName))
		{
			return false;
		}
		return Rules.TryGetValue(prefabName, out rule);
	}

	private static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "";
		}
		if (item.m_dropPrefab != null)
		{
			return CleanPrefabName(item.m_dropPrefab.name);
		}
		return "";
	}

	private static string CleanPrefabName(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return "";
		}
		return raw.Replace("(Clone)", "").Trim();
	}

	private static void Log(string message)
	{
	}
}
