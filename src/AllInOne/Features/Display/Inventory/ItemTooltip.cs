// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Display;

public static class ItemTooltip
{
	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	private class InventoryGui_Awake_ItemTooltipCraftingFontSize
	{
		private static void Postfix()
		{
			UpdateRecipeDescriptionFontSize();
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	private class ItemDropItemData_GetTooltip_ItemTooltip
	{
		[HarmonyPriority(800)]
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, bool appending, ref string __result)
		{
			if (!DisplayModule.Enabled || !DisplayModule.itemTooltip.Value || buildingTooltip || item?.m_shared == null || !Player.m_localPlayer || string.IsNullOrEmpty(__result) || IsOriginalTooltipShortcutHeld())
			{
				return;
			}
			using var timing = crafting ? PerformanceMetrics.Measure(WorkKind.RecipeTooltip) : default;
			ItemDrop appendToolTip = item.m_shared.m_appendToolTip;
			if (appending || ((bool)appendToolTip && appendToolTip.m_itemData.m_shared.m_food <= 0f && appendToolTip.m_itemData.m_shared.m_foodStamina <= 0f && appendToolTip.m_itemData.m_shared.m_foodEitr <= 0f))
			{
				__result = RecolorTooltip(__result);
				return;
			}
			// UpdateRecipe asks for the same description every frame. Reuse only
			// formatting of the current text. Previous-tier stats in an upgrade
			// comparison can change independently of the supplied description.
			bool cacheable = !crafting || qualityLevel == 1;
			var key = (item, qualityLevel, crafting, worldLevel, DisplayModule.itemTooltipColored.Value, Loc.Revision, __result);
			if (cacheable && tooltipCache.TryGetValue(key, out var value))
			{
				if (crafting) PerformanceMetrics.Count(WorkKind.RecipeTooltip, 0, 1);
				__result = value;
				return;
			}
			int num = __result.IndexOf("\n\n", StringComparison.Ordinal);
			if (num < 0)
			{
				return;
			}
			buildingTooltip = true;
			try
			{
				string text = __result.Substring(0, num + 2);
				string body = __result.Substring(text.Length);
				int footerIndex = body.Length;
				foreach (string tail in tails)
				{
					FindFooter(tail);
				}
				float skillLevel = Player.m_localPlayer.GetSkillLevel(item.m_shared.m_skillType);
				string statusEffectTooltip = item.GetStatusEffectTooltip(qualityLevel, skillLevel);
				if (!string.IsNullOrEmpty(statusEffectTooltip))
				{
					FindFooter("\n\n" + statusEffectTooltip);
				}
				string chainTooltip = item.GetChainTooltip(qualityLevel, skillLevel);
				if (!string.IsNullOrEmpty(chainTooltip))
				{
					FindFooter("\n\n" + chainTooltip);
				}
				string value2 = body.Substring(footerIndex);
				body = body.Substring(0, footerIndex);
				sb.Clear();
				sb.Append(text);
				tokenPositions.Clear();
				arrResult.Clear();
				arrResult.AddRange(body.Split(new char[1] { '\n' }, StringSplitOptions.None));
				string text2 = null;
				int i;
				for (i = 0; i < arrResult.Count; i++)
				{
					if (string.IsNullOrWhiteSpace(arrResult[i]))
					{
						continue;
					}
					string text3 = localizedTooltipTokens.Keys.FirstOrDefault((string value4) => arrResult[i].IndexOf(value4, StringComparison.Ordinal) >= 0);
					if (text3 != null)
					{
						if (!tokenPositions.TryGetValue(text3, out var value3))
						{
							value3 = new List<int>();
							tokenPositions.Add(text3, value3);
						}
						value3.Add(i);
						text2 = text3;
					}
					else if (text2 != null)
					{
						tokenPositions[text2].Add(i);
					}
					else
					{
						sb.Append(arrResult[i]).Append('\n');
					}
				}
				ReorderTooltip(item, qualityLevel, worldLevel, crafting && qualityLevel > 1);
				sb.Append(value2);
				__result = RecolorTooltip(sb.ToString());
				if (cacheable)
				{
					if (tooltipCache.Count >= tooltipCachedEntriesMax)
					{
						tooltipCache.Clear();
					}
					tooltipCache[key] = __result;
				}
				void FindFooter(string marker)
				{
					if (!string.IsNullOrEmpty(marker))
					{
						int num2 = body.IndexOf(marker, StringComparison.Ordinal);
						if (num2 >= 0)
						{
							footerIndex = Math.Min(footerIndex, num2);
						}
					}
				}
			}
			finally
			{
				buildingTooltip = false;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_ClearTooltipCache
	{
		private static void Postfix()
		{
			tooltipCache.Clear();
		}
	}

	private const string projectileTooltipGroup = "projectile";

	private static readonly Dictionary<string, string> localizedTooltipTokens = new Dictionary<string, string>();

	private static readonly List<string> tails = new List<string>();

	private static readonly List<string> tokens = new List<string>();

	private static readonly HashSet<string> craftingTokens = new HashSet<string>();

	private static readonly StringBuilder sb = new StringBuilder();

	private static readonly Dictionary<string, List<int>> tokenPositions = new Dictionary<string, List<int>>();

	private static readonly List<string> arrResult = new List<string>();

	private static readonly Dictionary<(ItemDrop.ItemData, int, bool, float, bool, int, string), string> tooltipCache = new();

	internal static void ClearCache() => tooltipCache.Clear();

	private static bool buildingTooltip;

	private const int tooltipCachedEntriesMax = 200;

	public static void Initialize()
	{
		FillTooltipTails();
		InitTooltipTokens();
		InitializeTokenGroups();
	}

	private static void FillTooltipTails()
	{
		tails.Clear();
		if (DisplayModule.epicLootAssembly != null)
		{
			MethodInfo methodInfo = AccessTools.Method(DisplayModule.epicLootAssembly.GetType("EpicLoot.EpicLoot"), "GetRarityColor");
			Type type = DisplayModule.epicLootAssembly.GetType("EpicLoot.ItemRarity");
			if (methodInfo != null && type != null)
			{
				foreach (object enumValue in type.GetEnumValues())
				{
					tails.Add($"<color={methodInfo.Invoke(methodInfo, new object[1] { enumValue })}>\n");
					tails.Add($"\n<color={methodInfo.Invoke(methodInfo, new object[1] { enumValue })}>");
				}
			}
		}
		tails.Add("\n\n$item_seteffect");
		tails.Add("\n$item_fulladrenaline:");
	}

	private static void InitTooltipTokens()
	{
		string[] array = new string[61]
		{
			"$item_dlc", "$item_onehanded", "$item_twohanded", "$item_crafter", "$item_noteleport", "$item_value", "$item_weight", "$item_quality", "$item_durability", "$item_repairlevel",
			"$item_food_health", "$item_food_stamina", "$item_food_eitr", "$item_food_duration", "$item_food_regen", "$item_staminause", "$item_eitruse", "$item_healthuse", "$item_healthhitreturn", "$item_eitrhitreturn",
			"$item_staminahold", "$item_knockback", "$item_backstab", "$item_blockpower", "$item_blockarmor", "$item_blockforce", "$item_deflection", "$item_parrybonus", "$item_armor", "$item_movement_modifier",
			"$item_eitrregen_modifier", "$base_item_modifier", "$item_heat_modifier", "$se_jumpstamina", "$se_attackstamina", "$se_blockstamina", "$se_dodgestamina", "$se_swimstamina", "$se_sneakstamina", "$se_runstamina",
			"$item_maxadrenaline", "$item_seteffect", "$inventory_dmgmod", "$inventory_damage", "$inventory_blunt", "$inventory_slash", "$inventory_pierce", "$inventory_fire", "$inventory_frost", "$inventory_lightning",
			"$inventory_poison", "$inventory_spirit", "$se_staminaregen", "$se_eitrregen", "$item_newgameplusitem", "$item_tamedonly", "$item_chancetoapplyse", "$item_damagemultipliertotal", "$item_damagemultiplierhp", "$item_parryadrenaline",
			"$item_fulladrenaline"
		};
		string[] array2 = array;
		foreach (string text in array2)
		{
			localizedTooltipTokens[text] = text;
		}
		craftingTokens.Clear();
		craftingTokens.Add("$item_armor");
		craftingTokens.Add("$item_weight");
		craftingTokens.Add("$item_quality");
		craftingTokens.Add("$item_durability");
		craftingTokens.Add("$item_repairlevel");
		craftingTokens.Add("$item_blockpower");
		craftingTokens.Add("$item_blockarmor");
		craftingTokens.Add("$item_blockforce");
		craftingTokens.Add("$inventory_damage");
		craftingTokens.Add("$inventory_blunt");
		craftingTokens.Add("$inventory_slash");
		craftingTokens.Add("$inventory_pierce");
		craftingTokens.Add("$inventory_fire");
		craftingTokens.Add("$inventory_frost");
		craftingTokens.Add("$inventory_lightning");
		craftingTokens.Add("$inventory_poison");
		craftingTokens.Add("$inventory_spirit");
	}

	private static void InitializeTokenGroups()
	{
		tokens.Clear();
		tokens.Add("$item_dlc");
		tokens.Add("$item_newgameplusitem");
		tokens.Add("$item_onehanded");
		tokens.Add("$item_twohanded");
		tokens.Add("$item_noteleport");
		tokens.Add("$item_value");
		tokens.Add("$item_tamedonly");
		tokens.Add("");
		tokens.Add("$item_food_health");
		tokens.Add("$item_food_stamina");
		tokens.Add("$item_food_eitr");
		tokens.Add("");
		tokens.Add("$item_food_regen");
		tokens.Add("$se_staminaregen");
		tokens.Add("$se_eitrregen");
		tokens.Add("");
		tokens.Add("$item_food_duration");
		tokens.Add("");
		tokens.Add("$inventory_damage");
		tokens.Add("$inventory_blunt");
		tokens.Add("$inventory_slash");
		tokens.Add("$inventory_pierce");
		tokens.Add("$inventory_fire");
		tokens.Add("$inventory_frost");
		tokens.Add("$inventory_lightning");
		tokens.Add("$inventory_poison");
		tokens.Add("$inventory_spirit");
		tokens.Add("$item_knockback");
		tokens.Add("$item_backstab");
		tokens.Add("$item_staminause");
		tokens.Add("$item_eitruse");
		tokens.Add("$item_healthuse");
		tokens.Add("$item_healthhitreturn");
		tokens.Add("$item_eitrhitreturn");
		tokens.Add("$item_staminahold");
		tokens.Add("$item_damagemultipliertotal");
		tokens.Add("$item_damagemultiplierhp");
		tokens.Add("$item_chancetoapplyse");
		tokens.Add("");
		tokens.Add("$item_blockpower");
		tokens.Add("$item_blockarmor");
		tokens.Add("$item_blockforce");
		tokens.Add("$item_deflection");
		tokens.Add("$item_parrybonus");
		tokens.Add("$item_parryadrenaline");
		tokens.Add("projectile");
		tokens.Add("$item_armor");
		tokens.Add("$inventory_dmgmod");
		tokens.Add("");
		tokens.Add("$item_durability");
		tokens.Add("$item_repairlevel");
		tokens.Add("");
		tokens.Add("$item_movement_modifier");
		tokens.Add("$base_item_modifier");
		tokens.Add("$item_heat_modifier");
		tokens.Add("$se_jumpstamina");
		tokens.Add("$se_attackstamina");
		tokens.Add("$se_blockstamina");
		tokens.Add("$se_dodgestamina");
		tokens.Add("$se_swimstamina");
		tokens.Add("$se_sneakstamina");
		tokens.Add("$se_runstamina");
		tokens.Add("$item_eitrregen_modifier");
		tokens.Add("$item_maxadrenaline");
		tokens.Add("");
		tokens.Add("$item_weight");
		tokens.Add("$item_crafter");
		tokens.Add("$item_quality");
	}

	private static void ReorderTooltip(ItemDrop.ItemData item, int m_quality, float m_worldLevel, bool upgradingTooltip)
	{
		bool flag = false;
		foreach (string token in tokens)
		{
			if (token == "")
			{
				if (flag)
				{
					sb.Append('\n');
				}
				flag = false;
			}
			else if (token == "projectile")
			{
				string projectileTooltip = item.GetProjectileTooltip(m_quality);
				if (projectileTooltip.Length > 0)
				{
					flag = true;
					sb.Append("\n\n");
					sb.Append(projectileTooltip);
				}
				if (flag)
				{
					sb.Append('\n');
				}
				flag = false;
			}
			else
			{
				flag = AppendToken(token, item, m_quality, m_worldLevel, upgradingTooltip) || flag;
			}
		}
	}

	private static bool AppendToken(string token, ItemDrop.ItemData item, int m_quality, float m_worldLevel, bool upgrading)
	{
		if (!tokenPositions.ContainsKey(token))
		{
			return false;
		}
		List<int> list = tokenPositions[token];
		for (int i = 0; i < list.Count; i++)
		{
			sb.AppendFormat("\n{0}", GetTokenString(list, i, token, item, m_quality, m_worldLevel, upgrading));
		}
		return true;
	}

	private static string DamageRange(float damage, float minFactor, float maxFactor)
	{
		int num = Mathf.RoundToInt(damage * minFactor);
		int num2 = Mathf.RoundToInt(damage * maxFactor);
		return "<color=orange>" + Mathf.RoundToInt(damage) + "</color> <color=yellow>(" + num + "-" + num2 + ") </color>";
	}

	private static string GetTokenString(List<int> tokPos, int i, string token, ItemDrop.ItemData item, int m_quality, float m_worldLevel, bool upgrading)
	{
		if (!upgrading || i > 0 || !craftingTokens.Contains(token))
		{
			return arrResult[tokPos[i]];
		}
		string text = arrResult[tokPos[i]];
		int num = text.IndexOf(": ");
		if (num == -1)
		{
			return text;
		}
		num += 2;
		if (token.StartsWith("$inventory_"))
		{
			HitData.DamageTypes damage = item.GetDamage(m_quality, m_worldLevel);
			HitData.DamageTypes damage2 = item.GetDamage(m_quality - 1, m_worldLevel);
			Player.m_localPlayer.GetSkills().GetRandomSkillRange(out var min, out var max, item.m_shared.m_skillType);
			float damageByToken = GetDamageByToken(token, damage2);
			if (damageByToken != -1f && damageByToken != GetDamageByToken(token, damage))
			{
				return text.Insert(num, GetStringUpgradeFrom(DamageRange(damageByToken, min, max)));
			}
		}
		else
		{
			switch (token)
			{
			case "$item_weight":
				if (item.m_shared.m_scaleWeightByQuality != 0f)
				{
					ItemDrop.ItemData itemData = item.Clone();
					itemData.m_quality = m_quality - 1;
					string value = itemData.GetWeight().ToString("0.0");
					return text.Insert(num, GetStringUpgradeFrom(value));
				}
				break;
			case "$item_quality":
				return text.Insert(num, GetStringUpgradeFrom($"<color=orange>{m_quality - 1}</color>"));
			case "$item_durability":
				if (item.GetMaxDurability(m_quality) != item.GetMaxDurability(m_quality - 1))
				{
					return text.Insert(num, GetStringUpgradeFrom($"<color=orange>{item.GetMaxDurability(m_quality - 1)}</color>"));
				}
				goto default;
			default:
				if (token == "$item_blockarmor" && item.GetBaseBlockPower(m_quality) != item.GetBaseBlockPower(m_quality - 1))
				{
					return text.Insert(num, GetStringUpgradeFrom(string.Format("<color=orange>{0}</color> <color=yellow>({1})</color>", item.GetBaseBlockPower(m_quality - 1), item.GetBlockPowerTooltip(m_quality - 1).ToString("0"))));
				}
				if (token == "$item_blockforce" && item.GetDeflectionForce(m_quality) != item.GetDeflectionForce(m_quality - 1))
				{
					return text.Insert(num, GetStringUpgradeFrom($"<color=orange>{item.GetDeflectionForce(m_quality - 1)}</color>"));
				}
				if (token == "$item_armor" && item.GetArmor(m_quality, Game.m_worldLevel) != item.GetArmor(m_quality - 1, Game.m_worldLevel))
				{
					return text.Insert(num, GetStringUpgradeFrom($"<color=orange>{item.GetArmor(m_quality - 1, Game.m_worldLevel)}</color>"));
				}
				break;
			}
		}
		return text;
		static string GetStringUpgradeFrom(string text2)
		{
			return text2.Replace("<color=yellow>", "<color=silver>").Replace("<color=orange>", "<color=lightblue>") + " → ";
		}
	}

	private static float GetDamageByToken(string token, HitData.DamageTypes damages)
	{
		float result = token switch
		{
			"$inventory_damage" => damages.m_damage,
			"$inventory_blunt" => damages.m_blunt,
			"$inventory_slash" => damages.m_slash,
			"$inventory_pierce" => damages.m_pierce,
			"$inventory_fire" => damages.m_fire,
			"$inventory_frost" => damages.m_frost,
			"$inventory_lightning" => damages.m_lightning,
			"$inventory_poison" => damages.m_poison,
			"$inventory_spirit" => damages.m_spirit,
			_ => -1f,
		};
		return result;
	}

	internal static void UpdateRecipeDescriptionFontSize()
	{
		if ((bool)InventoryGui.instance && !(InventoryGui.instance.m_recipeDecription == null))
		{
			InventoryGui.instance.m_recipeDecription.fontSizeMin = Mathf.Clamp(DisplayModule.itemTooltipRecipeFontSize.Value, 1f, InventoryGui.instance.m_recipeDecription.fontSizeMax);
		}
	}

	private static string RecolorTooltip(string text)
	{
		return text.Replace("<color=orange>", DisplayModule.itemTooltipColored.Value ? "<color=#ffa500ff>" : "<color=#add8e6ff>").Replace("<color=yellow>", DisplayModule.itemTooltipColored.Value ? "<color=#ffff00ff>" : "<color=#c0c0c0ff>").Replace("<color=silver>", "<color=#c0c0c0ff>")
			.Replace("<color=lightblue>", "<color=#add8e6ff>")
			.Replace("\n\n\n", "\n\n");
	}

	private static bool IsOriginalTooltipShortcutHeld()
	{
		ConfigEntry<bool> itemTooltipOriginalShortcutEnabled = DisplayModule.itemTooltipOriginalShortcutEnabled;
		if (itemTooltipOriginalShortcutEnabled == null || !itemTooltipOriginalShortcutEnabled.Value || DisplayModule.itemTooltipOriginalShortcut == null)
		{
			return false;
		}
		KeyboardShortcut value = DisplayModule.itemTooltipOriginalShortcut.Value;
		if (value.MainKey == KeyCode.None || !UnityInput.Current.GetKey(value.MainKey))
		{
			return false;
		}
		foreach (KeyCode modifier in value.Modifiers)
		{
			if (!UnityInput.Current.GetKey(modifier))
			{
				return false;
			}
		}
		return true;
	}
}
