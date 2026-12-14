using AllInOne.InventoryFeatures.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using HarmonyLib;
using Vapok.Common.Managers;

namespace AllInOne.InventoryFeatures.Items;

public class ItemDropPatches
{
	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	internal static class ItemDataGetTooltipPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPriority(200)]
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, float worldLevel, ref string __result)
		{
			if (item == null || item.m_shared == null || string.IsNullOrEmpty(__result) || !item.IsBackpack())
			{
				return;
			}
			if (!__result.Contains("$item_armor"))
			{
				float armor = item.GetArmor(qualityLevel, worldLevel);
				string text = $"\n$item_armor: <color=orange>{armor}</color>";
				int num = __result.IndexOf("$item_quality", StringComparison.Ordinal);
				if (num >= 0)
				{
					int num2 = __result.IndexOf('\n', num);
					if (num2 >= 0)
					{
						__result = __result.Insert(num2, text);
					}
					else
					{
						__result += text;
					}
				}
				else
				{
					int num3 = __result.IndexOf("$item_weight", StringComparison.Ordinal);
					if (num3 >= 0)
					{
						int num4 = __result.IndexOf('\n', num3);
						if (num4 >= 0)
						{
							__result = __result.Insert(num4, text);
						}
						else
						{
							__result += text;
						}
					}
					else
					{
						__result += text;
					}
				}
			}
			List<HitData.DamageModPair> list = item.m_shared.m_damageModifiers;
			if ((list == null || list.Count == 0) && item.m_shared.m_equipStatusEffect is SE_Stats { m_mods: not null } sE_Stats && sE_Stats.m_mods.Count > 0)
			{
				list = sE_Stats.m_mods;
			}
			if ((list == null || list.Count == 0) && item.TryGetBackpackItem(out var backpack) && backpack != null && backpack.BackpackBiome != null && EffectsFactory.EffectList != null && EffectsFactory.EffectList.TryGetValue(BackpackEffect.FrostResistance, out var value) && value != null && value.EnabledEffect != null && value.EnabledEffect.Value && value.BiomeQualityLevels != null)
			{
				int num5 = 0;
				foreach (BackpackBiomes key in value.BiomeQualityLevels.Keys)
				{
					if ((backpack.BackpackBiome.Value & key) != BackpackBiomes.None && value.BiomeQualityLevels.TryGetValue(key, out var value2) && value2 != null)
					{
						num5 = ((value2.Value > num5) ? value2.Value : num5);
					}
				}
				if (num5 > 0 && qualityLevel >= num5)
				{
					list = new List<HitData.DamageModPair> { FrostResistance.EffectMod };
				}
			}
			if (list != null && list.Count > 0)
			{
				string damageModifiersTooltipString = SE_Stats.GetDamageModifiersTooltipString(list);
				if (!string.IsNullOrEmpty(damageModifiersTooltipString) && !__result.Contains(damageModifiersTooltipString))
				{
					int num6 = __result.IndexOf("$item_armor", StringComparison.Ordinal);
					if (num6 >= 0)
					{
						int num7 = __result.IndexOf('\n', num6);
						if (num7 >= 0)
						{
							__result = __result.Insert(num7, damageModifiersTooltipString);
						}
						else
						{
							__result += damageModifiersTooltipString;
						}
					}
					else
					{
						__result += damageModifiersTooltipString;
					}
				}
			}
			if (item.m_equipped && ConfigRegistry.HotKeyOpen != null)
			{
				bool flag = InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && InventoryGui.instance.m_currentContainer.IsBackpackProxy();
				string text2 = ConfigRegistry.HotKeyOpen.Value.MainKey.ToString();
				string text3 = (flag ? "$vapok_mod_close_backpack" : "$vapok_mod_open_backpack");
				string text4 = ((Localization.instance != null) ? Localization.instance.Localize(text3) : (flag ? "Close Backpack" : "Open Backpack"));
				string text5 = "\n[<color=yellow><b>" + text2 + "</b></color>] " + text4;
				if (ConfigRegistry.OutwardMode != null && ConfigRegistry.OutwardMode.Value && ConfigRegistry.HotKeyDrop != null)
				{
					string text6 = ConfigRegistry.HotKeyDrop.Value.MainKey.ToString();
					string text7 = Loc.GameText("$vapok_mod_quickdrop_backpack");
					text5 = text5 + "\n[<color=yellow><b>" + text6 + "</b></color>] " + text7;
				}
				__result += text5;
			}
		}
	}
}
