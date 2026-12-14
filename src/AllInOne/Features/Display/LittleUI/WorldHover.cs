// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyLittleUI;

public partial class MyLittleUI
{
	[HarmonyPatch(typeof(EnvMan), "OnMorning")]
	private static class EnvMan_OnMorning_DayMessage
	{
		private static void Prefix()
		{
			envManOnMorning = true;
		}

		private static void Postfix()
		{
			envManOnMorning = false;
		}
	}

	[HarmonyPatch(typeof(Player), "Message")]
	private static class Player_Message_DayMessage
	{
		private static bool Prefix()
		{
			return !envManOnMorning || !Enabled || clockShowDayAtDawn.Value;
		}
	}

	[HarmonyPatch(typeof(Fermenter), "GetHoverText")]
	private class Fermenter_GetHoverText_Duration
	{
		private static void Postfix(Fermenter __instance, ref string __result, bool ___m_exposed)
		{
			if (!Enabled || !hoverFermenterEnabled.Value || hoverFermenter.Value == StationHover.Vanilla || string.IsNullOrWhiteSpace(__result) || ___m_exposed || !PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false))
			{
				return;
			}
			string text = Localization.instance.Localize(__instance.GetContentName());
			if (!string.IsNullOrEmpty(text) && __result.Contains(text + ", "))
			{
				__result = __result.Replace(text + ", ", "") + "\n" + text;
			}
			if (__instance.GetStatus() == Fermenter.Status.Fermenting)
			{
				if (hoverFermenter.Value == StationHover.Percentage)
				{
					__result += $"\n{__instance.GetFermentationTime() / (double)__instance.m_fermentationDuration:P0}";
				}
				else if (hoverFermenter.Value == StationHover.Bar)
				{
					__result = __result + "\n" + FromPercent(__instance.GetFermentationTime() / (double)__instance.m_fermentationDuration);
				}
				else if (hoverFermenter.Value == StationHover.MinutesSeconds)
				{
					__result = __result + "\n" + FromSeconds((double)__instance.m_fermentationDuration - __instance.GetFermentationTime());
				}
			}
		}
	}

	[HarmonyPatch(typeof(Plant), "GetHoverText")]
	private class Plant_GetHoverText_Duration
	{
		private static void Postfix(Plant __instance, ref string __result)
		{
			if (Enabled && hoverPlantEnabled.Value && hoverPlant.Value != StationHover.Vanilla && !string.IsNullOrWhiteSpace(__result) && __instance.GetStatus() == Plant.Status.Healthy)
			{
				double num = __instance.TimeSincePlanted();
				double num2 = __instance.GetGrowTime();
				if (hoverPlant.Value == StationHover.Percentage)
				{
					__result += $"\n{num / num2:P0}";
				}
				else if (hoverPlant.Value == StationHover.Bar)
				{
					__result = __result + "\n" + FromPercent(num / num2);
				}
				else if (hoverPlant.Value == StationHover.MinutesSeconds)
				{
					double secondsToGrowPlant = SeasonsHoverCompatibility.GetSecondsToGrowPlant(__instance, num2 - num);
					__result = __result + "\n" + FromRemainingSeconds(secondsToGrowPlant);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Pickable), "GetHoverText")]
	private class Pickable_GetHoverText_Duration
	{
		private static void Postfix(Pickable __instance, ref string __result)
		{
			if (!Enabled || !hoverPickableEnabled.Value || hoverPickable.Value == StationHover.Vanilla || !__instance.m_picked || __instance.m_enabled == 0 || __instance.m_nview == null || !__instance.m_nview.IsValid())
			{
				return;
			}
			long num = __instance.m_nview.GetZDO().GetLong(ZDOVars.s_pickedTime, 0L);
			if (num > 1)
			{
				if (string.IsNullOrWhiteSpace(__result))
				{
					__result = Localization.instance.Localize(__instance.GetHoverName());
				}
				double totalSeconds = (ZNet.instance.GetTime() - new DateTime(num)).TotalSeconds;
				double secondsToRespawnPickable = SeasonsHoverCompatibility.GetSecondsToRespawnPickable(__instance, (double)__instance.m_respawnTimeMinutes * 60.0);
				double progressRatio = GetProgressRatio(totalSeconds, secondsToRespawnPickable);
				if (hoverPickable.Value == StationHover.Percentage)
				{
					__result += $"\n{progressRatio:P0}";
				}
				else if (hoverPickable.Value == StationHover.Bar)
				{
					__result = __result + "\n" + FromPercent(progressRatio);
				}
				else if (hoverPickable.Value == StationHover.MinutesSeconds)
				{
					__result = __result + "\n" + FromRemainingSeconds(secondsToRespawnPickable - totalSeconds);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Beehive), "GetHoverText")]
	private class Beehive_GetHoverText_Duration
	{
		private static void Postfix(Beehive __instance, ref string __result)
		{
			if (!Enabled || !hoverBeeHiveEnabled.Value || hoverBeeHive.Value == StationHover.Vanilla || string.IsNullOrWhiteSpace(__result))
			{
				return;
			}
			int honeyLevel = __instance.GetHoneyLevel();
			if (!PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false) || honeyLevel == __instance.m_maxHoney)
			{
				return;
			}
			float num = __instance.m_nview.GetZDO().GetFloat(ZDOVars.s_product);
			if (hoverBeeHive.Value == StationHover.Percentage)
			{
				__result += $"\n{num / __instance.m_secPerUnit:P0}";
			}
			else if (hoverBeeHive.Value == StationHover.Bar)
			{
				__result = __result + "\n" + FromPercent(num / __instance.m_secPerUnit);
			}
			else if (hoverBeeHive.Value == StationHover.MinutesSeconds)
			{
				double secondsToMakeHoney = SeasonsHoverCompatibility.GetSecondsToMakeHoney(__instance, 1, num, __instance.m_secPerUnit - num);
				__result = __result + "\n" + FromRemainingSeconds(secondsToMakeHoney);
			}
			if (hoverBeeHiveTotal.Value && honeyLevel < 3)
			{
				if (hoverBeeHive.Value == StationHover.Percentage)
				{
					__result += $"\n{(num + __instance.m_secPerUnit * (float)honeyLevel) / (__instance.m_secPerUnit * (float)__instance.m_maxHoney):P0}";
				}
				else if (hoverBeeHive.Value == StationHover.Bar)
				{
					__result = __result + "\n" + FromPercent((num + __instance.m_secPerUnit * (float)honeyLevel) / (__instance.m_secPerUnit * (float)__instance.m_maxHoney));
				}
				else if (hoverBeeHive.Value == StationHover.MinutesSeconds)
				{
					double fallback = __instance.m_secPerUnit * (float)__instance.m_maxHoney - (num + __instance.m_secPerUnit * (float)honeyLevel);
					double secondsToMakeHoney2 = SeasonsHoverCompatibility.GetSecondsToMakeHoney(__instance, __instance.m_maxHoney - honeyLevel, num, fallback);
					__result = __result + "\n" + FromRemainingSeconds(secondsToMakeHoney2);
				}
			}
		}
	}

	[HarmonyPatch(typeof(CookingStation), "Awake")]
	public class CookingStation_Awake_HoverDelegate
	{
		public static void Postfix(CookingStation __instance)
		{
			if (!Enabled || !hoverCookingEnabled.Value || hoverCooking.Value == StationHover.Vanilla)
			{
				return;
			}
			ZNetView nview = __instance.m_nview;
			if ((object)nview != null && nview.IsValid() && (bool)__instance.m_addFoodSwitch)
			{
				Switch addFoodSwitch = __instance.m_addFoodSwitch;
				if (addFoodSwitch.m_onHover == null)
				{
					addFoodSwitch.m_onHover = __instance.HoverText;
				}
			}
		}
	}

	[HarmonyPatch(typeof(CookingStation), "UpdateCooking")]
	public class CookingStation_UpdateCooking_HoverUpdate
	{
		public static void Postfix(CookingStation __instance)
		{
			if (Enabled && hoverCookingEnabled.Value && hoverCooking.Value != StationHover.Vanilla)
			{
				ZNetView nview = __instance.m_nview;
				if ((object)nview != null && nview.IsValid() && (bool)__instance.m_addFoodSwitch && __instance.m_addFoodSwitch.m_onHover == null)
				{
					__instance.m_addFoodSwitch.m_hoverText = CookingStation_HoverText_ExtendedHover.BuildHoverText(__instance, __instance.m_name, __instance.m_addItemTooltip);
				}
			}
		}
	}

	[HarmonyPatch(typeof(CookingStation), "HoverText")]
	public class CookingStation_HoverText_ExtendedHover
	{
		private static readonly StringBuilder sb = new StringBuilder();

		private static string GetItemName(CookingStation __instance, string currentItem, out bool itemReady, out CookingStation.ItemConversion conversion)
		{
			string text = currentItem;
			conversion = __instance.GetItemConversion(currentItem);
			if (conversion != null)
			{
				itemReady = conversion.m_to.gameObject.name == text;
				text = (itemReady ? conversion.m_to.GetHoverName() : conversion.m_from.GetHoverName());
			}
			else
			{
				itemReady = false;
				List<ItemDrop> allItems = ObjectDB.instance.GetAllItems(ItemDrop.ItemData.ItemType.Material, currentItem);
				if (allItems.Count > 0)
				{
					text = allItems[0].GetHoverName();
				}
			}
			return text;
		}

		public static string BuildHoverText(CookingStation __instance, string m_name, string m_addItemTooltip)
		{
			sb.Clear();
			sb.Append(m_name);
			sb.Append("\n[<color=yellow><b>$KEY_Use</b></color>] ");
			sb.Append(m_addItemTooltip);
			if (!ZInput.GamepadActive)
			{
				sb.Append("\n[<color=yellow><b>1-8</b></color>] ");
				sb.Append(m_addItemTooltip);
			}
			for (int i = 0; i < __instance.m_slots?.Length; i++)
			{
				__instance.GetSlot(i, out var itemName, out var cookedTime, out var _, out var _);
				if (itemName == "")
				{
					continue;
				}
				sb.Append("\n");
				bool itemReady;
				CookingStation.ItemConversion conversion;
				string itemName2 = GetItemName(__instance, itemName, out itemReady, out conversion);
				if (conversion == null || conversion.m_cookTime <= 0f || itemName == __instance.m_overCookedItem?.name || (itemReady && !__instance.m_canOvercookItems))
				{
					sb.Append(itemName2);
					continue;
				}
				sb.Append(itemName2);
				sb.Append(" ");
				bool flag = itemReady && Mathf.Sin(Time.time * 10f) > 0f;
				if (flag)
				{
					sb.Append("<color=red>");
				}
				if (hoverCooking.Value == StationHover.Percentage)
				{
					sb.Append($"{(cookedTime - (itemReady ? conversion.m_cookTime : 0f)) / conversion.m_cookTime:P0}");
				}
				else if (hoverCooking.Value == StationHover.Bar)
				{
					sb.Append("\n");
					sb.Append(FromPercent((cookedTime - (itemReady ? conversion.m_cookTime : 0f)) / conversion.m_cookTime));
				}
				else if (hoverCooking.Value == StationHover.MinutesSeconds)
				{
					sb.Append(FromSeconds(conversion.m_cookTime - (cookedTime - (itemReady ? conversion.m_cookTime : 0f))));
				}
				if (flag)
				{
					sb.Append("</color>");
				}
			}
			return sb.ToString();
		}

		public static string HoverText(CookingStation __instance, string m_name, string m_addItemTooltip)
		{
			return Localization.instance.Localize(RadialMenuHover.AddRadialHint(BuildHoverText(__instance, m_name, m_addItemTooltip)));
		}

		private static void Postfix(CookingStation __instance, ref string __result)
		{
			if (Enabled && hoverCookingEnabled.Value && hoverCooking.Value != StationHover.Vanilla)
			{
				ZNetView nview = __instance.m_nview;
				if ((object)nview != null && nview.IsValid())
				{
					__result = HoverText(__instance, __instance.m_name, __instance.m_addItemTooltip);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnHoverAddFuel")]
	private class Smelter_OnHoverAddFuel_SmelterHover
	{
		private static readonly StringBuilder sb = new StringBuilder();

		private static void Postfix(Smelter __instance, ref string __result, string ___m_name, ItemDrop ___m_fuelItem, int ___m_maxFuel, int ___m_maxOre, int ___m_fuelPerProduct, float ___m_secPerProduct, Windmill ___m_windmill)
		{
			if (Enabled && (hoverSmelterShowFuelAndItem.Value || hoverSmelterEstimatedTime.Value))
			{
				float fuel = __instance.GetFuel();
				int queueSize = __instance.GetQueueSize();
				sb.Clear();
				sb.Append(___m_name);
				if (hoverSmelterShowFuelAndItem.Value && ___m_maxOre > 0)
				{
					sb.Append($" ({queueSize}/{___m_maxOre})");
				}
				sb.Append(" (");
				sb.Append(___m_fuelItem.m_itemData.m_shared.m_name);
				sb.Append($" {Mathf.CeilToInt(fuel)}/{___m_maxFuel})");
				sb.Append("\n[<color=yellow><b>$KEY_Use</b></color>] $piece_smelter_add ");
				sb.Append(___m_fuelItem.m_itemData.m_shared.m_name);
				if (hoverSmelterEstimatedTime.Value && __instance.IsActive() && ___m_maxOre > 0)
				{
					sb.Append("\n");
					float num = Mathf.Max((___m_windmill != null) ? ___m_windmill.GetPowerOutput() : 1f, 0.0001f);
					float num2 = (float)((___m_fuelPerProduct != 0) ? Math.Min(Mathf.FloorToInt(fuel / (float)___m_fuelPerProduct), queueSize) : queueSize) * ___m_secPerProduct;
					sb.Append(FromSeconds((___m_fuelPerProduct == 0 || fuel / (float)___m_fuelPerProduct >= (float)queueSize) ? ((num2 - __instance.GetBakeTimer()) / num) : (___m_secPerProduct * fuel / (float)___m_fuelPerProduct)));
				}
				__result = Localization.instance.Localize(RadialMenuHover.AddRadialHint(sb.ToString()));
			}
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnHoverAddOre")]
	private class Smelter_OnHoverAddOre_SmelterHover
	{
		private static readonly StringBuilder sb = new StringBuilder();

		private static string GetItemName(Smelter __instance, string currentItem, ref bool nonconversionItem)
		{
			string result = currentItem;
			Smelter.ItemConversion itemConversion = __instance.GetItemConversion(currentItem);
			if (itemConversion != null)
			{
				result = (itemConversion.m_from ? itemConversion.m_from.m_itemData.m_shared.m_name : (itemConversion.m_to ? itemConversion.m_to.m_itemData.m_shared.m_name : currentItem));
			}
			else
			{
				nonconversionItem = true;
				List<ItemDrop> allItems = ObjectDB.instance.GetAllItems(ItemDrop.ItemData.ItemType.Material, currentItem);
				if (allItems.Count > 0)
				{
					result = allItems[0].m_itemData.m_shared.m_name;
				}
			}
			return result;
		}

		private static void Postfix(Smelter __instance, ref string __result, string ___m_name, ItemDrop ___m_fuelItem, int ___m_maxFuel, int ___m_maxOre, int ___m_fuelPerProduct, float ___m_secPerProduct, bool ___m_requiresRoof, bool ___m_haveRoof, string ___m_addOreTooltip, ZNetView ___m_nview, List<Smelter.ItemConversion> ___m_conversion, Windmill ___m_windmill)
		{
			if (!Enabled || (!hoverSmelterShowFuelAndItem.Value && !hoverSmelterEstimatedTime.Value && !hoverSmelterShowQueuedItems.Value))
			{
				return;
			}
			float fuel = __instance.GetFuel();
			int queueSize = __instance.GetQueueSize();
			sb.Clear();
			sb.Append(___m_name);
			sb.Append($" ({queueSize}/{___m_maxOre})");
			if (hoverSmelterShowFuelAndItem.Value)
			{
				if (___m_fuelItem != null && ___m_maxFuel > 0)
				{
					sb.Append(" (");
					sb.Append(___m_fuelItem.m_itemData.m_shared.m_name);
					sb.Append($" {Mathf.CeilToInt(fuel)}/{___m_maxFuel})");
				}
				if (__instance.m_emptyOreSwitch != null)
				{
					sb.Append($" ({__instance.GetProcessedQueueSize()} $piece_smelter_ready)");
				}
			}
			if (___m_requiresRoof && !___m_haveRoof && Mathf.Sin(Time.time * 10f) > 0f)
			{
				sb.Append(" <color=yellow>$piece_smelter_reqroof</color>");
			}
			sb.Append("\n[<color=yellow><b>$KEY_Use</b></color>] " + ___m_addOreTooltip);
			if (hoverSmelterEstimatedTime.Value && __instance.IsActive() && ___m_maxOre > 0)
			{
				sb.Append("\n");
				float num = Mathf.Max((___m_windmill != null) ? ___m_windmill.GetPowerOutput() : 1f, 0.0001f);
				float num2 = (float)((___m_fuelPerProduct != 0) ? Math.Min(Mathf.FloorToInt(fuel / (float)___m_fuelPerProduct), queueSize) : queueSize) * ___m_secPerProduct;
				sb.Append(FromSeconds((___m_fuelPerProduct == 0 || fuel / (float)___m_fuelPerProduct >= (float)queueSize) ? ((num2 - __instance.GetBakeTimer()) / num) : (___m_secPerProduct * fuel / (float)___m_fuelPerProduct)));
			}
			if (hoverSmelterShowQueuedItems.Value && __instance.GetQueuedOre() != "")
			{
				List<string> list = new List<string>();
				int num3 = 0;
				string text = "";
				bool nonconversionItem = false;
				for (int i = 0; i < queueSize; i++)
				{
					string text2 = ___m_nview.GetZDO().GetString($"item{i}");
					if (text2 == "")
					{
						break;
					}
					if (text == "")
					{
						num3++;
						text = text2;
					}
					else if (text2 == text)
					{
						num3++;
					}
					else
					{
						list.Add($"{GetItemName(__instance, text, ref nonconversionItem)} x{num3}");
						num3 = 1;
						text = text2;
					}
				}
				if (text != "" && num3 > 0)
				{
					list.Add($"{GetItemName(__instance, text, ref nonconversionItem)} x{num3}");
				}
				if (___m_conversion.Count > 1 || list.Count > 1 || nonconversionItem)
				{
					sb.Append("\n");
					sb.Append("\n");
					sb.Append(string.Join("\n", list));
				}
			}
			__result = Localization.instance.Localize(RadialMenuHover.AddRadialHint(sb.ToString()));
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnHoverEmptyOre")]
	private class Smelter_OnHoverEmptyOre_SmelterHover
	{
		private static readonly StringBuilder sb = new StringBuilder();

		private static void Postfix(Smelter __instance, ref string __result, string ___m_name, int ___m_maxOre, int ___m_fuelPerProduct, float ___m_secPerProduct, Windmill ___m_windmill)
		{
			if (!Enabled || (!hoverSmelterShowFuelAndItem.Value && !hoverSmelterEstimatedTime.Value))
			{
				return;
			}
			int processedQueueSize = __instance.GetProcessedQueueSize();
			int queueSize = __instance.GetQueueSize();
			sb.Clear();
			sb.Append(___m_name);
			sb.Append($" ({processedQueueSize} $piece_smelter_ready)");
			if (hoverSmelterShowFuelAndItem.Value && ___m_maxOre > 0)
			{
				string queuedOre = __instance.GetQueuedOre();
				if (queuedOre != "")
				{
					ItemDrop.ItemData itemData = ObjectDB.instance?.GetItemPrefab(queuedOre)?.GetComponent<ItemDrop>()?.m_itemData;
					if (itemData != null)
					{
						sb.Append(" " + itemData.m_shared.m_name);
					}
				}
				sb.Append($" ({queueSize}/{___m_maxOre})");
			}
			sb.Append("\n[<color=yellow><b>$KEY_Use</b></color>] " + __instance.m_emptyOreTooltip);
			if (hoverSmelterEstimatedTime.Value && __instance.IsActive() && ___m_maxOre > 0)
			{
				sb.Append("\n");
				float fuel = __instance.GetFuel();
				float num = Mathf.Max((___m_windmill != null) ? ___m_windmill.GetPowerOutput() : 1f, 0.0001f);
				float num2 = (float)((___m_fuelPerProduct != 0) ? Math.Min(Mathf.FloorToInt(fuel / (float)___m_fuelPerProduct), queueSize) : queueSize) * ___m_secPerProduct;
				sb.Append(FromSeconds((___m_fuelPerProduct == 0 || fuel / (float)___m_fuelPerProduct >= (float)queueSize) ? ((num2 - __instance.GetBakeTimer()) / num) : (___m_secPerProduct * fuel / (float)___m_fuelPerProduct)));
			}
			__result = Localization.instance.Localize(RadialMenuHover.AddRadialHint(sb.ToString()));
		}
	}

	[HarmonyPatch(typeof(FejdStartup), "UpdateCharacterList")]
	private class FejdStartup_UpdateCharacterList_MainMenuStats
	{
		private static readonly StringBuilder sb = new StringBuilder();

		private static PlayerProfile playerProfile;

		private static int statCount = 0;

		private static void AddStat(PlayerStatType stat, string statName = "", bool showIfZero = false)
		{
			if (playerProfile.m_playerStats[0].m_stats.ContainsKey(stat))
			{
				float num = playerProfile.m_playerStats[0].m_stats[stat];
				if (num != 0f || showIfZero)
				{
					sb.Append("\n");
					sb.Append(string.Format("{0}: {1}", (statName != "") ? statName : StatLabels.Name(stat), num));
					statCount++;
				}
			}
		}

		private static void AddLine()
		{
			if (statCount > 0)
			{
				sb.Append("\n");
			}
			statCount = 0;
		}

		private static void Postfix(TMP_Text ___m_csSourceInfo, List<PlayerProfile> ___m_profiles, int ___m_profileIndex, GameObject ___m_playerInstance)
		{
			if (!Enabled || !statsMainMenu.Value || !___m_playerInstance || !___m_csSourceInfo ||
				___m_profiles == null || ___m_profileIndex < 0 || ___m_profileIndex >= ___m_profiles.Count)
			{
				return;
			}
			playerProfile = ___m_profiles[___m_profileIndex];
			statCount = 0;
			sb.Append(Localization.instance.Localize(((playerProfile.m_fileSource == FileHelpers.FileSource.Legacy) ? "$menu_legacynotice \n\n" : "") + ((!FileHelpers.CloudStorageSupportedAndEnabled) ? "$menu_cloudsavesdisabled" : "")));
			if (statsMainMenuAll.Value)
			{
				___m_csSourceInfo.transform.GetComponent<RectTransform>().anchorMax = Vector2.one;
				___m_csSourceInfo.transform.localPosition = new Vector3(___m_csSourceInfo.transform.localPosition.x, 0f, ___m_csSourceInfo.transform.localPosition.z);
				foreach (PlayerStatType value in Enum.GetValues(typeof(PlayerStatType)))
				{
					AddStat(value);
				}
			}
			else
			{
				AddStat(PlayerStatType.EnemyKills, Loc.T("WorldHover.Kills"), showIfZero: true);
				AddStat(PlayerStatType.Deaths, "", showIfZero: true);
				AddStat(PlayerStatType.CraftsOrUpgrades, Loc.T("HammerTables.Crafting"), showIfZero: true);
				AddStat(PlayerStatType.Builds, "", showIfZero: true);
				if (statsMainMenuAdvanced.Value)
				{
					AddLine();
					AddStat(PlayerStatType.PlayerHits);
					AddStat(PlayerStatType.PlayerKills);
					AddStat(PlayerStatType.BossKills);
					AddStat(PlayerStatType.UseGuardianPower);
					AddLine();
					AddStat(PlayerStatType.Jumps);
					AddStat(PlayerStatType.Cheats);
					AddStat(PlayerStatType.Sleep);
					AddStat(PlayerStatType.FoodEaten);
					AddLine();
					AddStat(PlayerStatType.Tree);
					AddStat(PlayerStatType.Logs);
					AddStat(PlayerStatType.Mines);
					AddStat(PlayerStatType.BeesHarvested);
					AddStat(PlayerStatType.SapHarvested);
					AddStat(PlayerStatType.CreatureTamed);
					AddLine();
					AddStat(PlayerStatType.SkeletonSummons);
					AddStat(PlayerStatType.PortalsUsed);
					AddStat(PlayerStatType.ArrowsShot);
					AddStat(PlayerStatType.TombstonesOpenedOwn);
					AddStat(PlayerStatType.TombstonesOpenedOther);
				}
			}
			___m_csSourceInfo.text = sb.ToString();
			sb.Clear();
		}
	}

	[HarmonyPatch(typeof(Tameable), "GetHoverText")]
	private class Tameable_GetHoverText_Tameable
	{
		private static void Postfix(Tameable __instance, ZNetView ___m_nview, ref string __result)
		{
			if (!Enabled || hoverTame.Value == StationHover.Vanilla || !___m_nview.IsValid())
			{
				return;
			}
			if (!__instance.IsTamed())
			{
				if (__instance.m_tamingTime == 0f || !hoverTameTimeToTame.Value)
				{
					return;
				}
				float remainingTime = __instance.GetRemainingTime();
				if (remainingTime != __instance.m_tamingTime)
				{
					if (hoverTame.Value == StationHover.Percentage)
					{
						__result += Localization.instance.Localize($"\n$hud_tame: {(__instance.m_tamingTime - remainingTime) / __instance.m_tamingTime:P0}");
					}
					else if (hoverTame.Value == StationHover.Bar)
					{
						__result += Localization.instance.Localize("\n$hud_tame: \n" + FromPercent((__instance.m_tamingTime - remainingTime) / __instance.m_tamingTime));
					}
					else if (hoverTame.Value == StationHover.MinutesSeconds)
					{
						__result += Localization.instance.Localize("\n$hud_tame: " + FromSeconds(remainingTime));
					}
				}
			}
			else
			{
				if (!hoverTameTimeToFed.Value)
				{
					return;
				}
				DateTime dateTime = new DateTime(___m_nview.GetZDO().GetLong(ZDOVars.s_tameLastFeeding, 0L));
				double totalSeconds = (ZNet.instance.GetTime() - dateTime).TotalSeconds;
				if (!(totalSeconds >= (double)__instance.m_fedDuration))
				{
					double num = (double)__instance.m_fedDuration - totalSeconds;
					if (hoverTame.Value == StationHover.Percentage)
					{
						__result += Localization.instance.Localize($"\n$hud_tamehappy: {num / (double)__instance.m_fedDuration:P0}");
					}
					else if (hoverTame.Value == StationHover.Bar)
					{
						__result += Localization.instance.Localize("\n$hud_tamehappy: \n" + FromPercent(num / (double)__instance.m_fedDuration));
					}
					else if (hoverTame.Value == StationHover.MinutesSeconds)
					{
						__result += Localization.instance.Localize("\n$hud_tamehappy: " + FromSeconds(num));
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Character), "GetHoverText")]
	private class Character_GetHoverText_GrowUpDevelopment
	{
		private static void Postfix(Character __instance, ZNetView ___m_nview, ref string __result)
		{
			if (!Enabled || !___m_nview.IsValid())
			{
				return;
			}
			if (hoverCharacter.Value != StationHover.Vanilla && hoverCharacterGrowth.Value && __instance.TryGetComponent<Growup>(out var component) && component.m_growTime != 0f)
			{
				double totalSeconds = component.m_baseAI.GetTimeSinceSpawned().TotalSeconds;
				if (totalSeconds <= (double)component.m_growTime)
				{
					string name = component.GetPrefab().name;
					if (!characterNames.ContainsKey(name))
					{
						characterNames.Add(name, component.GetPrefab().GetComponent<Character>()?.m_name);
					}
					switch (hoverCharacter.Value)
					{
					case StationHover.Percentage:
						__result += $"\n{Localization.instance.Localize(characterNames[name])}: {totalSeconds / (double)component.m_growTime:P0}";
						break;
					case StationHover.Bar:
						__result = __result + "\n" + Localization.instance.Localize(characterNames[name]) + ": \n" + FromPercent(totalSeconds / (double)component.m_growTime);
						break;
					case StationHover.MinutesSeconds:
						__result = __result + "\n" + Localization.instance.Localize(characterNames[name]) + ": " + FromSeconds((double)component.m_growTime - totalSeconds);
						break;
					}
				}
			}
			if (!__instance.TryGetComponent<Procreation>(out var component2))
			{
				return;
			}
			if (hoverCharacter.Value != StationHover.Vanilla && hoverCharacterProcreation.Value && component2.IsPregnant())
			{
				long ticks = ___m_nview.GetZDO().GetLong(ZDOVars.s_pregnant, 0L);
				double totalSeconds2 = (ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds;
				if (totalSeconds2 <= (double)component2.m_pregnancyDuration)
				{
					string name2 = component2.m_offspring.name;
					if (!characterNames.ContainsKey(name2))
					{
						characterNames.Add(name2, component2.m_offspring.GetComponent<Character>()?.m_name);
					}
					switch (hoverCharacter.Value)
					{
					case StationHover.Percentage:
						__result += $"\n{Localization.instance.Localize(characterNames[name2])}: {totalSeconds2 / (double)component2.m_pregnancyDuration:P0}";
						break;
					case StationHover.Bar:
						__result = __result + "\n" + Localization.instance.Localize(characterNames[name2]) + ": \n" + FromPercent(totalSeconds2 / (double)component2.m_pregnancyDuration);
						break;
					case StationHover.MinutesSeconds:
						__result = __result + "\n" + Localization.instance.Localize(characterNames[name2]) + ": " + FromSeconds((double)component2.m_pregnancyDuration - totalSeconds2);
						break;
					}
				}
			}
			if (hoverCharacterLovePoints.Value && component2.m_requiredLovePoints > 0)
			{
				Tameable tameable = component2.m_tameable;
				if ((object)tameable != null && tameable.IsTamed())
				{
					__result = __result + "\n" + GetBar(component2.GetLovePoints(), component2.m_requiredLovePoints, '♥');
				}
			}
		}
	}

	[HarmonyPatch(typeof(EggGrow), "GetHoverText")]
	private class EggGrow_GetHoverText_EggGrow
	{
		private static void Postfix(EggGrow __instance, ItemDrop ___m_item, ZNetView ___m_nview, ref string __result)
		{
			if (!Enabled || hoverCharacter.Value == StationHover.Vanilla || !___m_item || !___m_nview || !___m_nview.IsValid())
			{
				return;
			}
			float num = ___m_nview.GetZDO().GetFloat(ZDOVars.s_growStart);
			bool flag = num > 0f;
			if (!(hoverCharacterEggGrow.Value && flag))
			{
				return;
			}
			double num2 = ZNet.instance.GetTimeSeconds() - (double)num;
			if (!(num2 > (double)__instance.m_growTime))
			{
				GameObject grownPrefab = __instance.m_grownPrefab;
				string name = grownPrefab.name;
				if (!characterNames.ContainsKey(name))
				{
					characterNames.Add(name, grownPrefab.GetComponent<Character>()?.m_name);
				}
				switch (hoverCharacter.Value)
				{
				case StationHover.Percentage:
					__result += $"\n{Localization.instance.Localize(characterNames[name])}: {num2 / (double)__instance.m_growTime:P0}";
					break;
				case StationHover.Bar:
					__result = __result + "\n" + Localization.instance.Localize(characterNames[name]) + ": \n" + FromPercent(num2 / (double)__instance.m_growTime);
					break;
				case StationHover.MinutesSeconds:
					__result = __result + "\n" + Localization.instance.Localize(characterNames[name]) + ": " + FromSeconds((double)__instance.m_growTime - num2);
					break;
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	public static class InventoryGui_SetupRequirement_AddAvailableAmount
	{
		public static void Postfix(Transform elementRoot, Piece.Requirement req, Player player, bool __result)
		{
			if (Enabled && showAvailableItemsAmount.Value && __result && !UnityInput.Current.GetKey(KeyCode.LeftAlt) && !UnityInput.Current.GetKey(KeyCode.RightAlt))
			{
				TMP_Text tMP_Text = elementRoot.transform.Find("res_amount")?.GetComponent<TMP_Text>();
				if ((bool)tMP_Text && (bool)player && (bool)req?.m_resItem && int.TryParse(tMP_Text.text, out var _))
				{
					tMP_Text?.SetText(tMP_Text.text + $" <color=#{ColorUtility.ToHtmlStringRGBA(availableItemsAmountColor.Value)}>({player.GetInventory().CountItems(req.m_resItem.m_itemData.m_shared.m_name)})</color>");
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	public static class InventoryGui_Awake_AddAvailableAmount
	{
		public static void Postfix()
		{
			if (Enabled && inventoryOpenCloseAnimationSpeed.Value != 1f)
			{
				SetInventoryAnimationSpeed();
			}
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetBoundKeyString")]
	public static class ZInput_GetBoundKeyString_NonlocalizedButtons
	{
		private static readonly Dictionary<string, string> original = new();

		public static void OnChange()
		{
			if (ZInput.s_keyLocalizationMap == null) { original.Clear(); return; }
			foreach (var pair in original)
			{
				if (pair.Value == null) ZInput.s_keyLocalizationMap.Remove(pair.Key);
				else ZInput.s_keyLocalizationMap[pair.Key] = pair.Value;
			}
			original.Clear();
		}

		public static void Prefix()
		{
			if (!Enabled || !nonlocalizedButtons.Value || original.Count != 0 || ZInput.s_keyLocalizationMap == null) return;
			for (var code = Key.A; code <= Key.Z; ++code)
			{
				string key = code.ToString();
				ZInput.s_keyLocalizationMap.TryGetValue(key, out string previous);
				original.Add(key, previous);
				ZInput.s_keyLocalizationMap[key] = key;
			}
		}
	}

	[HarmonyPatch(typeof(Chat), "UpdateWorldTextField")]
	public static class Chat_UpdateWorldTextField_ChangeWorldTextColor
	{
		public static void Postfix(Chat.WorldTextInstance wt)
		{
			if (!Enabled || !inworldTextChanges.Value)
			{
				return;
			}
			if (wt.m_type == Talker.Type.Shout)
			{
				wt.m_textMeshField.color = inworldShoutColor.Value;
			}
			else if (wt.m_type == Talker.Type.Ping)
			{
				wt.m_textMeshField.text = wt.m_textMeshField.text.Replace("PING", Localization.instance.Localize(inworldPingText.Value));
				wt.m_textMeshField.color = inworldPingColor.Value;
			}
			else if (wt.m_type == Talker.Type.Whisper)
			{
				wt.m_textMeshField.color = inworldWhisperColor.Value;
			}
			else
			{
				wt.m_textMeshField.color = inworldDefaultColor.Value;
			}
			bool flag = inworldAddDarken.Value && (wt.m_type == Talker.Type.Shout || wt.m_type == Talker.Type.Ping);
			if (!flag)
			{
				Transform transform = wt.m_gui.transform.Find("Darken");
				if ((object)transform != null)
				{
					UnityEngine.Object.DestroyImmediate(transform.gameObject);
					return;
				}
			}
			if (flag && (object)wt.m_gui.transform.Find("Darken") == null)
			{
				RectTransform rectTransform = InventoryGui.instance?.m_player?.Find("Darken") as RectTransform;
				if (!(rectTransform == null))
				{
					RectTransform rectTransform2 = UnityEngine.Object.Instantiate(rectTransform, wt.m_gui.transform);
					rectTransform2.localPosition = wt.m_gui.transform.Find("Text").localPosition;
					rectTransform2.name = "Darken";
					rectTransform2.localScale *= 0.7f;
					rectTransform2.sizeDelta = new Vector2(200f, 40f);
					rectTransform2.SetAsFirstSibling();
					rectTransform2.GetComponent<Image>().color = new Color(1f, 1f, 1f, inworldDarkenIntensity.Value);
				}
			}
		}
	}
}
