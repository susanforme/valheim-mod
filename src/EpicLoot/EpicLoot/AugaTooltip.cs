using System;
using Auga;
using EpicLoot.Crafting;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public static class AugaTooltip
{
	private const string MagicBackgroundName = "magicItem";

	private static bool _listenerErrorLogged;

	private static bool _preprocessorErrorLogged;

	public static void OnItemTooltipCreated(GameObject complexTooltip, ItemDrop.ItemData item)
	{
		if (complexTooltip == null || item == null)
		{
			return;
		}
		try
		{
			ExtendItemTooltip(complexTooltip, item);
		}
		catch (Exception arg)
		{
			if (!_listenerErrorLogged)
			{
				_listenerErrorLogged = true;
				EpicLoot.LogErrorForce($"Auga item tooltip for {item.m_shared?.m_name}: {arg}");
			}
		}
	}

	private static void ExtendItemTooltip(GameObject complexTooltip, ItemDrop.ItemData item)
	{
		ItemTooltipData data = ItemTooltip.GetData(item, item.m_quality, MagicItem.ShowEffectDetails);
		if (data == null)
		{
			return;
		}
		bool isMagic = data.IsMagic;
		Auga.API.ComplexTooltip_SetTopic(complexTooltip, Localization.instance.Localize(data.Title));
		Image orCreateMagicBackground = GetOrCreateMagicBackground(complexTooltip);
		if (orCreateMagicBackground != null)
		{
			orCreateMagicBackground.gameObject.SetActive(isMagic);
		}
		if (item.IsMagicCraftingMaterial())
		{
			int rarityIconIndex = EpicLoot.GetRarityIconIndex(item.GetCraftingMaterialRarity());
			if (item.m_shared.m_icons != null && rarityIconIndex >= 0 && rarityIconIndex < item.m_shared.m_icons.Length)
			{
				Auga.API.ComplexTooltip_SetIcon(complexTooltip, item.m_shared.m_icons[rarityIconIndex]);
			}
		}
		if (!isMagic)
		{
			return;
		}
		if (orCreateMagicBackground != null)
		{
			orCreateMagicBackground.color = item.GetRarityColor();
		}
		Auga.API.ComplexTooltip_SetIcon(complexTooltip, item.GetIcon());
		string text;
		if (data.SetLabel != null)
		{
			text = "<color=" + data.SetColor + ">" + data.SetLabel + "</color>, " + data.ItemTypeName;
		}
		else
		{
			text = ((data.UniqueLabel != null) ? ("<color=" + data.UniqueColor + ">" + data.UniqueLabel + "</color>, " + data.ItemTypeName) : ("<color=" + data.RarityColor + "><color=" + data.RarityColor + ">" + data.RarityName + "</color> " + data.ItemTypeName + "</color>"));
		}
		Auga.API.ComplexTooltip_SetSubtitle(complexTooltip, Localization.instance.Localize(text));
		Auga.API.ComplexTooltip_SetDescription(complexTooltip, Localization.instance.Localize(data.Description));
		if (complexTooltip.GetComponent<CraftSuccessDialog>() == null && complexTooltip.GetComponent<AugmentChoiceDialog>() == null)
		{
			return;
		}
		Auga.API.ComplexTooltip_AddDivider(complexTooltip);
		GameObject gameObject = Auga.API.ComplexTooltip_AddTwoColumnTextBox(complexTooltip);
		if (gameObject != null)
		{
			Auga.API.TooltipTextBox_AddLine(gameObject, TooltipRenderer.RenderEffects(data).Replace("\n\n", ""));
		}
		if (data.Sets.Count > 0)
		{
			GameObject gameObject2 = Auga.API.ComplexTooltip_AddTwoColumnTextBox(complexTooltip);
			if (gameObject2 != null)
			{
				Auga.API.TooltipTextBox_AddLine(gameObject2, TooltipRenderer.RenderSets(data));
			}
		}
	}

	private static Image GetOrCreateMagicBackground(GameObject complexTooltip)
	{
		Transform transform = complexTooltip.transform.Find("Tooltip/IconHeader/IconBkg/Item");
		bool flag = transform != null;
		if (transform == null)
		{
			transform = complexTooltip.transform.Find("InventoryElement/icon");
		}
		if (transform == null)
		{
			return null;
		}
		Transform transform2 = (flag ? transform : transform.parent);
		Transform transform3 = transform2.Find("magicItem");
		if (transform3 != null)
		{
			return transform3.GetComponent<Image>();
		}
		Image component = transform.GetComponent<Image>();
		if (component == null)
		{
			return null;
		}
		Image image = UnityEngine.Object.Instantiate(component, transform2);
		image.name = "magicItem";
		foreach (Transform item in image.transform)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		RectTransform rectTransform = image.rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.sizeDelta = Vector2.zero;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = Vector2.zero;
		image.color = Color.white;
		image.raycastTarget = false;
		image.sprite = EpicLoot.GetMagicItemBgSprite();
		image.gameObject.SetActive(value: true);
		if (!flag)
		{
			rectTransform.SetSiblingIndex(transform.GetSiblingIndex());
		}
		return image;
	}

	public static Tuple<string, string> PreprocessTooltipStat(ItemDrop.ItemData item, string label, string value)
	{
		if (item == null || label == null || !item.IsMagic(out var magicItem))
		{
			return new Tuple<string, string>(label, value);
		}
		try
		{
			ItemTooltipData data = ItemTooltip.GetData(item, item.m_quality, MagicItem.ShowEffectDetails);
			if (data != null)
			{
				Preprocess(magicItem, data, ref label, ref value);
			}
		}
		catch (Exception arg)
		{
			if (!_preprocessorErrorLogged)
			{
				_preprocessorErrorLogged = true;
				EpicLoot.LogErrorForce($"Auga tooltip line '{label}' for {item.m_shared?.m_name}: {arg}");
			}
		}
		return new Tuple<string, string>(label, value);
	}

	private static void Preprocess(MagicItem magicItem, ItemTooltipData data, ref string label, ref string value)
	{
		string rarityColor = data.RarityColor;
		switch (label)
		{
		case "$item_durability":
		case "$item_weight":
		case "$item_armor":
		{
			TooltipStat stat = data.GetStat(label);
			if (stat != null && stat.Modified)
			{
				value = Colored(value, rarityColor);
			}
			return;
		}
		case "$item_staminause":
		{
			TooltipStat stat4 = data.GetStat(label, "Bloodlust");
			TooltipStat stat5 = data.GetStat(label);
			if (stat4 != null)
			{
				value = $"<color=red>{stat4.Value:0.#}</color>";
			}
			else if (stat5 != null && (stat5.Modified || magicItem.HasEffect(MagicEffectType.SpellSword)))
			{
				value = Colored($"{stat5.Value:0.#}", rarityColor);
			}
			return;
		}
		case "$item_backstab":
		{
			TooltipStat stat7 = data.GetStat(label);
			if (stat7 != null && stat7.Modified)
			{
				value = Colored($"{stat7.Value:0.#}x", rarityColor);
			}
			return;
		}
		case "$item_blockarmor":
		{
			TooltipStat stat6 = data.GetStat(label);
			if (stat6 != null && stat6.Modified)
			{
				value = Colored($"{stat6.Value:0.#}", rarityColor) + $" <color={Auga.API.Brown3}>({stat6.Secondary.GetValueOrDefault():0})</color>";
			}
			return;
		}
		case "$item_blockforce":
		{
			TooltipStat stat2 = data.GetStat(label);
			if (stat2 != null && stat2.Modified)
			{
				value = Colored($"{stat2.Value:0.#}", rarityColor);
			}
			return;
		}
		case "$item_parrybonus":
		{
			TooltipStat stat3 = data.GetStat(label);
			if (stat3 != null && stat3.Modified)
			{
				value = Colored($"{stat3.Value:0.#}x", rarityColor);
			}
			return;
		}
		}
		if (value != null && TryGetDamageLine(data, label, out var value2))
		{
			value = value2;
		}
		else if (value == null)
		{
			string text;
			if (label.StartsWith("$item_movement_modifier"))
			{
				text = "$item_movement_modifier";
			}
			else
			{
				text = (label.StartsWith("$item_eitrregen_modifier") ? "$item_eitrregen_modifier" : null);
			}
			TooltipStat tooltipStat = ((text != null) ? data.GetStat(text) : null);
			if (tooltipStat != null && tooltipStat.Modified)
			{
				label = ReplaceFirstColoredValue(label, $"{tooltipStat.Value * 100f:+0;-0}%", rarityColor);
			}
		}
	}

	private static bool TryGetDamageLine(ItemTooltipData data, string label, out string value)
	{
		value = null;
		TooltipStat tooltipStat = (label.StartsWith("$inventory_") ? data.GetStat(label) : null);
		if (tooltipStat == null)
		{
			return false;
		}
		string text = Mathf.RoundToInt(tooltipStat.Value).ToString();
		value = (tooltipStat.Modified ? Colored(text, data.RarityColor) : text) + $" <color={Auga.API.Brown3}>({Mathf.RoundToInt(tooltipStat.Min.GetValueOrDefault())}-" + $"{Mathf.RoundToInt(tooltipStat.Max.GetValueOrDefault())})</color>";
		return true;
	}

	private static string Colored(string text, string color)
	{
		return "<color=" + color + ">" + text + "</color>";
	}

	private static string ReplaceFirstColoredValue(string line, string newValue, string color)
	{
		int num = line.IndexOf("<color=", StringComparison.Ordinal);
		if (num < 0)
		{
			return line;
		}
		int num2 = line.IndexOf('>', num);
		int num3 = ((num2 < 0) ? (-1) : line.IndexOf("</color>", num2, StringComparison.Ordinal));
		if (num3 < 0)
		{
			return line;
		}
		return line.Substring(0, num) + Colored(newValue, color) + line.Substring(num3 + "</color>".Length);
	}
}
