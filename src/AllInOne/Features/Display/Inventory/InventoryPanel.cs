// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Display;

public static class InventoryPanel
{
	private sealed class PanelRenderState
	{
		internal bool Valid;

		internal int Current;

		internal int Maximum;

		internal int Value;

		internal bool Blink;

		internal int GradientRevision = -1;
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	public static class Hud_OnDestroy_Clear
	{
		public static void Postfix()
		{
			if (subscribedConfig != null)
			{
				subscribedConfig.SettingChanged -= OnPanelSettingChanged;
			}
			subscribedConfig = null;
			layoutDirty = (statsDirty = true);
			weightState.Valid = (slotsState.Valid = false);
			totalWeight = (maxWeight = (emptySlots = (maxSlots = 0)));
			weight = null;
			slots = null;
			weightText = null;
			slotsText = null;
			weightBar = null;
			slotsBar = null;
			weightBackground = null;
			slotsBackground = null;
		}
	}

	[HarmonyPatch(typeof(Player), "OnInventoryChanged")]
	public static class Player_OnInventoryChanged_UpdateStats
	{
		public static void Postfix(Player __instance)
		{
			if (DisplayModule.Enabled && !(__instance != Player.m_localPlayer) && !__instance.m_isLoading)
			{
				UpdateStats();
			}
		}
	}

	[HarmonyPatch]
	public static class Humanoid_UpdateStats
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Humanoid), "EquipItem");
			yield return AccessTools.Method(typeof(Humanoid), "UnequipItem");
		}

		private static void Postfix(Humanoid __instance)
		{
			if (DisplayModule.Enabled && !(__instance != Player.m_localPlayer) && !(__instance as Player).m_isLoading)
			{
				UpdateStats();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	public static class Player_OnSpawned_UpdateStats
	{
		public static void Postfix(Player __instance)
		{
			if (DisplayModule.Enabled && !(__instance != Player.m_localPlayer))
			{
				UpdateStats();
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	public static class Hud_Update_UpdateVisuals
	{
		public static void Postfix()
		{
			UpdateVisuals();
		}
	}

	[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
	{
		typeof(StatusEffect),
		typeof(bool),
		typeof(int),
		typeof(float),
		typeof(short)
	})]
	public static class SEManAddStatusEffect_UpdateStats
	{
		public static void Postfix(SEMan __instance, StatusEffect __result)
		{
			if (DisplayModule.Enabled && (bool)Player.m_localPlayer && __instance == Player.m_localPlayer.GetSEMan() && __result is SE_Stats { m_addMaxCarryWeight: not 0f })
			{
				UpdateStats();
			}
		}
	}

	private const string objectWeightName = "Weight";

	private const string objectSlotsName = "Slots";

	public static RectTransform weight;

	public static RectTransform slots;

	public static TMP_Text weightText;

	public static TMP_Text slotsText;

	public static GuiBar weightBar;

	public static GuiBar slotsBar;

	private static Image weightBackground;

	private static Image slotsBackground;

	private static int totalWeight;

	private static int maxWeight;

	private static int emptySlots;

	private static int maxSlots;

	private static Gradient gradient;

	private static ConfigFile subscribedConfig;

	private static bool layoutDirty = true;

	private static bool statsDirty = true;

	private static int gradientRevision;

	private static readonly GradientColorKey[] gradientKeys = new GradientColorKey[4];

	private static readonly PanelRenderState weightState = new PanelRenderState();

	private static readonly PanelRenderState slotsState = new PanelRenderState();

	private static void OnPanelSettingChanged(object sender, SettingChangedEventArgs args)
	{
		string section = args.ChangedSetting.Definition.Section;
		if (AllInOne.ConfigSchema.InGroup(section, AllInOne.ConfigSchema.Interface + ".Info.Inventory") ||
			section == AllInOne.ConfigSchema.Interface + ".General")
		{
			layoutDirty = true;
			statsDirty = true;
		}
	}

	private static void SubscribeSettings()
	{
		ConfigFile config = DisplayModule.instance.Config;
		if (subscribedConfig != config)
		{
			if (subscribedConfig != null)
			{
				subscribedConfig.SettingChanged -= OnPanelSettingChanged;
			}
			subscribedConfig = config;
			subscribedConfig.SettingChanged += OnPanelSettingChanged;
		}
	}

	internal static void AddBlock(GameObject parentObject)
	{
		if (!(parentObject == null))
		{
			SubscribeSettings();
			layoutDirty = (statsDirty = true);
			weightState.Valid = (slotsState.Valid = false);
			weight = new GameObject("Weight", typeof(RectTransform))
			{
				layer = DisplayModule.layerUI
			}.GetComponent<RectTransform>();
			weight.SetParent(parentObject.transform, worldPositionStays: false);
			weight.SetAnchor(DisplayModule.ElementAnchor.BottomLeft);
			weight.sizeDelta = Vector2.one * 64f;
			weight.anchoredPosition = new Vector2(62f, 332f);
			RectTransform rectTransform = UnityEngine.Object.Instantiate(InventoryGui.instance.m_weight?.transform.parent.Find("weight_icon")?.transform as RectTransform, weight);
			rectTransform.name = "Icon";
			rectTransform.anchorMin = Vector2.one * 0.5f;
			rectTransform.anchorMax = Vector2.one * 0.5f;
			rectTransform.sizeDelta = Vector2.one * 32f;
			rectTransform.anchoredPosition = new Vector2(0f, 12f);
			RectTransform rectTransform2 = UnityEngine.Object.Instantiate(InventoryGui.instance.m_weight?.transform as RectTransform, weight);
			rectTransform2.name = "Text";
			rectTransform2.anchorMin = Vector2.one * 0.5f;
			rectTransform2.anchorMax = Vector2.one * 0.5f;
			rectTransform2.sizeDelta = new Vector2(64f, 22f);
			rectTransform2.anchoredPosition = new Vector2(0f, -11f);
			weightText = rectTransform2.GetComponent<TMP_Text>();
			RectTransform rectTransform3 = UnityEngine.Object.Instantiate(InventoryGui.instance.m_playerGrid.m_elementPrefab?.transform.Find("durability"), weight)?.GetComponent<RectTransform>();
			rectTransform3.name = "Bar";
			rectTransform3.anchorMin = Vector2.one * 0.5f;
			rectTransform3.anchorMax = Vector2.one * 0.5f;
			rectTransform3.sizeDelta = new Vector2(54f, 5f);
			rectTransform3.anchoredPosition = new Vector2(0f, -25f);
			weightBar = rectTransform3.GetComponent<GuiBar>();
			Image component = InventoryGui.instance.m_playerGrid.m_elementPrefab.GetComponent<Image>();
			weightBackground = weight.gameObject.AddComponent<Image>();
			weightBackground.sprite = component.sprite;
			weightBackground.color = new Color(0f, 0f, 0f, 0.5f);
			slots = UnityEngine.Object.Instantiate(weight, parentObject.transform);
			slots.name = "Slots";
			slots.anchoredPosition = new Vector2(62f, 265f);
			RectTransform rectTransform4 = slots.Find("Icon") as RectTransform;
			rectTransform4.GetComponent<Image>().sprite = Minimap.instance.m_locationIcons.Select((Minimap.LocationSpriteData loc) => loc.m_icon).FirstOrDefault((Sprite icon) => icon.name == "mapicon_trader");
			rectTransform4.anchoredPosition = new Vector2(0f, 12.5f);
			rectTransform4.sizeDelta = Vector2.one * 38f;
			slotsText = slots.Find("Text").GetComponent<TMP_Text>();
			slotsBar = slots.Find("Bar").GetComponent<GuiBar>();
			slotsBackground = slots.GetComponent<Image>();
		}
	}

	public static void UpdateStats()
	{
		statsDirty = true;
	}

	private static void RefreshStats()
	{
		if ((bool)Player.m_localPlayer)
		{
			statsDirty = false;
			UpdateGradient();
			totalWeight = Mathf.FloorToInt(Player.m_localPlayer.GetInventory().GetTotalWeight());
			GetCurrentSlotsAmount(out emptySlots, out maxSlots);
		}
	}

	public static void UpdateGradient()
	{
		Color value = DisplayModule.weightSlotsFine.Value;
		Color value2 = DisplayModule.weightSlotsHalf.Value;
		Color value3 = DisplayModule.weightSlotsALot.Value;
		Color value4 = DisplayModule.weightSlotsFull.Value;
		if (gradient == null || !(gradientKeys[0].color == value) || !(gradientKeys[1].color == value2) || !(gradientKeys[2].color == value3) || !(gradientKeys[3].color == value4))
		{
			if (gradient == null)
			{
				gradient = new Gradient();
			}
			gradientKeys[0] = new GradientColorKey(value, 0f);
			gradientKeys[1] = new GradientColorKey(value2, 0.5f);
			gradientKeys[2] = new GradientColorKey(value3, 0.75f);
			gradientKeys[3] = new GradientColorKey(value4, 1f);
			gradient.SetKeys(gradientKeys, Array.Empty<GradientAlphaKey>());
			gradientRevision++;
		}
	}

	public static void UpdateConfigurableValues()
	{
		layoutDirty = false;
		weightState.Valid = (slotsState.Valid = false);
		if ((bool)weightBackground)
		{
			weightBackground.color = DisplayModule.weightBackgroundColor.Value;
		}
		if ((bool)slotsBackground)
		{
			slotsBackground.color = DisplayModule.slotsBackgroundColor.Value;
		}
		if ((bool)weight)
		{
			weight.gameObject.SetActive(DisplayModule.Enabled && DisplayModule.showWeight.Value);
			if (weight.gameObject.activeInHierarchy)
			{
				weight.SetAnchor(DisplayModule.weightPositionAnchor.Value);
				weight.anchoredPosition = DisplayModule.weightPosition.Value;
				if ((bool)weightText)
				{
					weightText.color = DisplayModule.weightFontColor.Value;
				}
			}
		}
		if (!slots)
		{
			return;
		}
		slots.gameObject.SetActive(DisplayModule.Enabled && DisplayModule.showSlots.Value);
		if (slots.gameObject.activeInHierarchy)
		{
			slots.SetAnchor(DisplayModule.slotsPositionAnchor.Value);
			slots.anchoredPosition = DisplayModule.slotsPosition.Value;
			if ((bool)slotsText)
			{
				slotsText.color = DisplayModule.slotsFontColor.Value;
			}
		}
	}

	public static void UpdateVisuals()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return;
		}
		if (layoutDirty)
		{
			UpdateConfigurableValues();
		}
		bool flag = (bool)weight && weight.gameObject.activeInHierarchy;
		bool flag2 = (bool)slots && slots.gameObject.activeInHierarchy;
		if (flag || flag2)
		{
			if (statsDirty)
			{
				RefreshStats();
			}
			if (flag)
			{
				bool unlimited = CarryWeight.Unlimited;
				maxWeight = unlimited ? 0 : Mathf.FloorToInt(localPlayer.GetMaxCarryWeight());
				int current = !unlimited && DisplayModule.showWeightLeft.Value ? maxWeight - totalWeight : totalWeight;
				RenderPanel(weightState, weightText, weightBar, current, maxWeight, unlimited ? 0 : totalWeight,
					!unlimited && totalWeight > maxWeight, hideNonpositiveMaximum: true);
			}
			if (flag2)
			{
				int current2 = (DisplayModule.showSlotsTaken.Value ? (maxSlots - emptySlots) : emptySlots);
				RenderPanel(slotsState, slotsText, slotsBar, current2, maxSlots, maxSlots - emptySlots, emptySlots <= 0, hideNonpositiveMaximum: false);
			}
		}
	}

	private static void RenderPanel(PanelRenderState state, TMP_Text text, GuiBar bar, int current, int maximum, int value, bool warning, bool hideNonpositiveMaximum)
	{
		bool flag = warning && Mathf.Sin(Time.time * 10f) > 0f;
		bool flag2 = !state.Valid || state.Maximum != maximum || state.Value != value;
		if ((bool)text && (!state.Valid || state.Current != current || state.Maximum != maximum || state.Blink != flag))
		{
			string text2 = ((hideNonpositiveMaximum && maximum <= 0) ? current.ToFastString() : (flag ? $"<color=red>{current}</color>/{maximum}" : $"{current}/{maximum}"));
			text.SetText(text2);
		}
		if ((bool)bar)
		{
			if (flag2)
			{
				bar.SetMaxValue(Math.Max(1, maximum));
				bar.SetValue(value);
			}
			if ((flag2 || state.GradientRevision != gradientRevision) && gradient != null && bar.m_maxValue != 0f)
			{
				bar.SetColor(gradient.Evaluate(Mathf.Clamp01(bar.m_value / bar.m_maxValue)));
			}
		}
		state.Valid = true;
		state.Current = current;
		state.Maximum = maximum;
		state.Value = value;
		state.Blink = flag;
		state.GradientRevision = gradientRevision;
	}

	public static void GetCurrentSlotsAmount(out int emptySlots, out int slotsAmount)
	{
		int width = Player.m_localPlayer.GetInventory().GetWidth();
		int num = Player.m_localPlayer.GetInventory().GetHeight();
		if (AzuInventory.IsLoaded())
		{
			num -= AzuInventory.GetAddedRows(width);
		}
		else if (global::ExtraSlots.API.IsReady())
		{
			num = global::ExtraSlots.API.GetInventoryHeightPlayer();
		}
		slotsAmount = width * num;
		emptySlots = slotsAmount;
		List<ItemDrop.ItemData> inventory = Player.m_localPlayer.GetInventory().m_inventory;
		for (int i = 0; i < inventory.Count; i++)
		{
			ItemDrop.ItemData itemData = inventory[i];
			if (itemData != null && itemData.m_gridPos.x >= 0 && itemData.m_gridPos.y >= 0 && itemData.m_gridPos.x < width && itemData.m_gridPos.y < num)
			{
				emptySlots--;
			}
		}
		PluginInfo value;
		ConfigEntry<bool> entry;
		if (AzuInventory.IsLoaded())
		{
			int num2 = AzuInventory.QuickCount;
			emptySlots += num2 - AzuInventory.QuickUsed;
			slotsAmount += num2;
		}
		else if (global::ExtraSlots.API.IsReady())
		{
			int num3 = global::ExtraSlots.API.GetQuickSlots().Count(slot => slot.IsActive);
			emptySlots += num3 - global::ExtraSlots.API.GetQuickSlotsItems().Count;
			slotsAmount += num3;
		}
		else if (Chainloader.PluginInfos.TryGetValue("randyknapp.mods.equipmentandquickslots", out value) && value.Instance.Config.TryGetEntry("Toggles", "Enable Quick Slots", out entry) && entry.Value)
		{
			slotsAmount += 3;
			emptySlots = Player.m_localPlayer.GetInventory().GetEmptySlots();
		}
	}
}
