// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore;

namespace AllInOne.Display;

internal static class AmmoCountIcon
{
	internal sealed class ElementExtraData
	{
		internal readonly GameObject Cell;

		internal HotkeyBar.ElementData Element;

		internal bool Seen;

		internal TMP_Text m_ammo;

		private HotbarQuality quality;
		private HudCount ammoCount, baitCount;

		internal Image m_icon;

		internal Image m_bait;

		internal Image m_mead;

		internal ItemDrop.ItemData m_item;

		private int styleRevision = -1;

		private TMP_Text baitAmount;

		private string previousAmountText;

		private string baitAmountText;

		internal ElementExtraData(HotkeyBar.ElementData element)
		{
			Cell = element.m_go;
			Element = element;
			m_ammo = Cell.transform.Find("MLUI_AmmoAmount")?.GetComponent<TMP_Text>();
			m_icon = Cell.transform.Find("MLUI_AmmoIcon")?.GetComponent<Image>();
			m_bait = Cell.transform.Find("MLUI_AmmoBait")?.GetComponent<Image>();
			m_mead = Cell.transform.Find("MLUI_AmmoMead")?.GetComponent<Image>();
		}

		internal void Bind(HotkeyBar.ElementData element)
		{
			if (Element != element)
			{
				RestoreBaitCount();
				Element = element;
				m_item = null;
				styleRevision = -1;
			}
		}

		internal void ApplyStyle(AmmoCountTemplates templates)
		{
			if (templates.Ready && styleRevision != templates.Revision)
			{
				templates.ApplyAmount(m_ammo);
				templates.ApplyIcon(m_icon, 0);
				templates.ApplyIcon(m_bait, 1);
				templates.ApplyIcon(m_mead, 2);
				styleRevision = templates.Revision;
				PlaceDecorations();
			}
		}

		private void PlaceDecorations()
		{
			if ((bool)Cell && (bool)Element.m_icon)
			{
				int siblingIndex = Element.m_icon.transform.GetSiblingIndex() + 1;
				if ((bool)m_ammo)
				{
					m_ammo.transform.SetSiblingIndex(siblingIndex++);
				}
				if ((bool)m_icon)
				{
					m_icon.transform.SetSiblingIndex(siblingIndex++);
				}
				if ((bool)m_bait)
				{
					m_bait.transform.SetSiblingIndex(siblingIndex++);
				}
				if ((bool)m_mead)
				{
					m_mead.transform.SetSiblingIndex(siblingIndex);
				}
			}
		}

		private T CreateDecoration<T>(T template) where T : Graphic
		{
			T val = UnityEngine.Object.Instantiate(template, Cell.transform, worldPositionStays: false);
			val.name = template.name;
			return val;
		}

		internal void UpdateState(AmmoCountTemplates templates, Player player)
		{
			if (!DisplayModule.Enabled || !Cell || !Cell.activeInHierarchy || !player || player.IsDead() || m_item?.m_shared == null)
			{
				Hide();
				return;
			}
			ApplyStyle(templates);
			Inventory inventory = player.GetInventory();
			ItemDrop.ItemData currentAmmo = GetCurrentAmmo(player);
			int num = ((currentAmmo != null) ? inventory.CountItems(currentAmmo.m_shared.m_name) : 0);
			bool flag = templates.Ready && DisplayModule.ammoCountEnabled.Value && num > 0;
			if (flag)
			{
				if (!m_ammo)
				{
					m_ammo = CreateDecoration(templates.Amount);
					PlaceDecorations();
				}
				m_ammo.text = ammoCount.Format(num);
			}
			SetVisible(m_ammo, flag);
			Sprite sprite = currentAmmo?.GetIcon();
			UpdateIcon(ref m_icon, templates.Icon, sprite, templates.Ready && DisplayModule.ammoIconEnabled.Value && (bool)sprite);
			ItemDrop.ItemData currentBait = GetCurrentBait(player);
			Sprite sprite2 = currentBait?.GetIcon();
			UpdateIcon(ref m_bait, templates.Bait, sprite2, templates.Ready && DisplayModule.baitIconEnabled.Value && (bool)sprite2);
			int num2 = ((currentBait != null) ? inventory.CountItems(currentBait.m_shared.m_name) : 0);
			if (num2 > 0 && DisplayModule.baitCountEnabled.Value && (bool)Element.m_amount && !Element.m_amount.gameObject.activeSelf)
			{
				baitAmount = Element.m_amount;
				previousAmountText = baitAmount.text;
				baitAmountText = baitCount.Format(num2);
				baitAmount.SetText(baitAmountText);
				baitAmount.gameObject.SetActive(value: true);
			}
			Sprite sprite3 = GetCurrentMead(player)?.GetIcon();
			bool showMead = templates.Ready && DisplayModule.meadIconEnabled.Value && sprite3;
			UpdateIcon(ref m_mead, templates.Mead, sprite3, showMead);
			quality.Update(Cell, m_item, showMead);
		}

		private void UpdateIcon(ref Image image, Image template, Sprite sprite, bool visible)
		{
			if (visible)
			{
				if (!image)
				{
					image = CreateDecoration(template);
					PlaceDecorations();
				}
				image.overrideSprite = sprite;
			}
			SetVisible(image, visible);
		}

		private static void SetVisible(Graphic graphic, bool visible)
		{
			if ((bool)graphic && graphic.gameObject.activeSelf != visible)
			{
				graphic.gameObject.SetActive(visible);
			}
		}

		internal void RestoreBaitCount()
		{
			if ((bool)baitAmount && baitAmount.text == baitAmountText)
			{
				baitAmount.SetText(previousAmountText);
				baitAmount.gameObject.SetActive(value: false);
				if (Element != null && Element.m_amount == baitAmount)
				{
					Element.m_stackText = -1;
				}
			}
			baitAmount = null;
			previousAmountText = null;
			baitAmountText = null;
		}

		internal void Hide()
		{
			RestoreBaitCount();
			quality.Hide();
			SetVisible(m_ammo, visible: false);
			SetVisible(m_icon, visible: false);
			SetVisible(m_bait, visible: false);
			SetVisible(m_mead, visible: false);
			m_item = null;
		}

		internal void Dispose()
		{
			Hide();
			quality.Dispose();
			if ((bool)m_ammo)
			{
				UnityEngine.Object.Destroy(m_ammo.gameObject);
			}
			if ((bool)m_icon)
			{
				UnityEngine.Object.Destroy(m_icon.gameObject);
			}
			if ((bool)m_bait)
			{
				UnityEngine.Object.Destroy(m_bait.gameObject);
			}
			if ((bool)m_mead)
			{
				UnityEngine.Object.Destroy(m_mead.gameObject);
			}
			m_ammo = null;
			m_icon = null;
			m_bait = null;
			m_mead = null;
			Element = null;
		}

		private ItemDrop.ItemData GetCurrentAmmo(Player player)
		{
			if (m_item == null || m_item.m_shared.m_ammoType.IsNullOrWhiteSpace() || IsBaitAmmo() || IsAmmo() || IsMeadAmmo())
			{
				return null;
			}
			ItemDrop.ItemData ammoItem = player.GetAmmoItem();
			if (ammoItem == null || ammoItem.m_shared.m_ammoType != m_item.m_shared.m_ammoType || !player.GetInventory().ContainsItem(ammoItem))
			{
				ammoItem = player.GetInventory().GetAmmoItem(m_item.m_shared.m_ammoType);
			}
			return ammoItem;
		}

		private ItemDrop.ItemData GetCurrentBait(Player player)
		{
			if (m_item == null || m_item.m_shared.m_ammoType.IsNullOrWhiteSpace() || !IsBaitAmmo() || IsAmmo())
			{
				return null;
			}
			ItemDrop.ItemData ammoItem = player.GetAmmoItem();
			if (ammoItem == null || ammoItem.m_shared.m_ammoType != m_item.m_shared.m_ammoType || !player.GetInventory().ContainsItem(ammoItem))
			{
				ammoItem = player.GetInventory().GetAmmoItem(m_item.m_shared.m_ammoType);
			}
			return ammoItem;
		}

		private ItemDrop.ItemData GetCurrentMead(Player player)
		{
			if (m_item == null || m_item.m_shared.m_ammoType.IsNullOrWhiteSpace() || IsBaitAmmo() || IsAmmo() || !IsMeadAmmo())
			{
				return null;
			}
			return player.GetInventory().GetAmmoItem(m_item.m_shared.m_ammoType);
		}

		private bool IsAmmo()
		{
			return m_item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo || m_item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable || m_item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable;
		}

		private bool IsBaitAmmo()
		{
			return m_item.m_shared.m_ammoType == "$item_fishingbait";
		}

		private bool IsMeadAmmo()
		{
			return m_item.m_shared.m_ammoType == "mead";
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "OnEnable")]
	private static class HotkeyBar_OnEnable_PrepareAmmoTemplates
	{
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "Azumatt.AzuExtendedPlayerInventory", "shudnal.ExtraSlots" })]
		private static void Postfix(HotkeyBar __instance)
		{
			GetState(__instance).Refresh(Player.m_localPlayer, refreshDonors: true);
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "OnDisable")]
	private static class HotkeyBar_OnDisable_HideAmmoDecorations
	{
		private static void Postfix(HotkeyBar __instance)
		{
			if (bars.TryGetValue(__instance, out var value) && (bool)value)
			{
				value.Hide();
			}
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
	private static class HotkeyBar_UpdateIcons_UpdateAmmoCountAndIcon
	{
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "Azumatt.AzuExtendedPlayerInventory", "shudnal.ExtraSlots" })]
		private static void Prefix(HotkeyBar __instance)
		{
			if (bars.TryGetValue(__instance, out var value) && (bool)value)
			{
				value.RestoreBaitCounts();
			}
		}

		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "Azumatt.AzuExtendedPlayerInventory", "shudnal.ExtraSlots" })]
		private static void Postfix(HotkeyBar __instance, Player player)
		{
			GetState(__instance).Refresh(player);
		}
	}

	internal const string objectAmmoName = "MLUI_AmmoAmount";

	internal const string objectIconName = "MLUI_AmmoIcon";

	internal const string objectBaitName = "MLUI_AmmoBait";

	internal const string objectMeadName = "MLUI_AmmoMead";

	private static readonly Dictionary<HotkeyBar, AmmoCountBarState> bars = new Dictionary<HotkeyBar, AmmoCountBarState>();

	private static AmmoCountBarState GetState(HotkeyBar bar)
	{
		if (!bars.TryGetValue(bar, out var value) || !value)
		{
			value = bar.GetComponent<AmmoCountBarState>();
			if (!value)
			{
				value = bar.gameObject.AddComponent<AmmoCountBarState>();
			}
			value.Initialize(bar);
			bars[bar] = value;
		}
		return value;
	}

	internal static void Unregister(HotkeyBar bar, AmmoCountBarState state)
	{
		if ((object)bar != null && bars.TryGetValue(bar, out var value) && (object)value == state)
		{
			bars.Remove(bar);
		}
	}

	public static void UpdateVisibility()
	{
		foreach (AmmoCountBarState value in bars.Values)
		{
			if ((bool)value)
			{
				value.UpdateSettings();
			}
		}
	}

	internal static void Shutdown()
	{
		foreach (AmmoCountBarState item in new List<AmmoCountBarState>(bars.Values))
		{
			if ((bool)item)
			{
				item.Dispose();
				UnityEngine.Object.Destroy(item);
			}
		}
		bars.Clear();
	}
}
[DisallowMultipleComponent]
internal sealed class AmmoCountBarState : MonoBehaviour
{
	private HotkeyBar bar;

	private readonly AmmoCountTemplates templates = new AmmoCountTemplates();

	private readonly Dictionary<GameObject, AmmoCountIcon.ElementExtraData> cells = new Dictionary<GameObject, AmmoCountIcon.ElementExtraData>();

	private readonly List<GameObject> removedCells = new List<GameObject>();

	internal void Initialize(HotkeyBar owner)
	{
		bar = owner;
	}

	internal void Refresh(Player player, bool refreshDonors = false)
	{
		if (!bar || !base.gameObject.activeInHierarchy)
		{
			Hide();
			return;
		}
		templates.Refresh(bar.m_elementPrefab, refreshDonors);
		RestoreBaitCounts();
		foreach (AmmoCountIcon.ElementExtraData value2 in cells.Values)
		{
			value2.Seen = false;
		}
		bool flag = (bool)player && !player.IsDead();
		Inventory inventory = (flag ? player.GetInventory() : null);
		int num = 0;
		for (int i = 0; i < bar.m_elements.Count; i++)
		{
			HotkeyBar.ElementData elementData = bar.m_elements[i];
			if (elementData == null)
			{
				continue;
			}
			ItemDrop.ItemData itemData = ((elementData.m_used && num < bar.m_items.Count) ? bar.m_items[num++] : null);
			if ((bool)elementData.m_go)
			{
				if (!cells.TryGetValue(elementData.m_go, out var value))
				{
					value = new AmmoCountIcon.ElementExtraData(elementData);
					cells.Add(elementData.m_go, value);
				}
				value.Bind(elementData);
				value.Seen = true;
				value.m_item = ((flag && itemData != null && inventory.ContainsItem(itemData)) ? itemData : null);
				value.UpdateState(templates, player);
			}
		}
		removedCells.Clear();
		foreach (KeyValuePair<GameObject, AmmoCountIcon.ElementExtraData> cell in cells)
		{
			if (!cell.Key || !cell.Value.Seen)
			{
				cell.Value.Dispose();
				removedCells.Add(cell.Key);
			}
		}
		foreach (GameObject removedCell in removedCells)
		{
			cells.Remove(removedCell);
		}
		removedCells.Clear();
	}

	internal void RestoreBaitCounts()
	{
		foreach (AmmoCountIcon.ElementExtraData value in cells.Values)
		{
			value.RestoreBaitCount();
		}
	}

	internal void UpdateSettings()
	{
		templates.ApplySettings();
		foreach (AmmoCountIcon.ElementExtraData value in cells.Values)
		{
			value.ApplyStyle(templates);
		}
		Refresh(Player.m_localPlayer);
	}

	internal void Hide()
	{
		foreach (AmmoCountIcon.ElementExtraData value in cells.Values)
		{
			value.Hide();
		}
	}

	internal void Dispose()
	{
		foreach (AmmoCountIcon.ElementExtraData value in cells.Values)
		{
			value.Dispose();
		}
		cells.Clear();
		removedCells.Clear();
		templates.Dispose();
		AmmoCountIcon.Unregister(bar, this);
		bar = null;
	}

	private void OnDisable()
	{
		Hide();
	}

	private void OnDestroy()
	{
		Dispose();
	}
}

internal sealed class AmmoCountTemplates
{
	private sealed class RectAppearance
	{
		private readonly Vector2 anchorMin;

		private readonly Vector2 anchorMax;

		private readonly Vector2 pivot;

		private readonly Vector2 sizeDelta;

		private readonly Vector3 anchoredPosition3D;

		private readonly Vector3 localScale;

		private readonly Quaternion localRotation;

		internal RectAppearance(RectTransform source)
		{
			anchorMin = source.anchorMin;
			anchorMax = source.anchorMax;
			pivot = source.pivot;
			sizeDelta = source.sizeDelta;
			anchoredPosition3D = source.anchoredPosition3D;
			localScale = source.localScale;
			localRotation = source.localRotation;
		}

		internal bool Matches(RectTransform source)
		{
			return anchorMin == source.anchorMin && anchorMax == source.anchorMax && pivot == source.pivot && sizeDelta == source.sizeDelta && anchoredPosition3D == source.anchoredPosition3D && localScale == source.localScale && localRotation == source.localRotation;
		}

		internal void Apply(RectTransform target)
		{
			target.anchorMin = anchorMin;
			target.anchorMax = anchorMax;
			target.pivot = pivot;
			target.sizeDelta = sizeDelta;
			target.anchoredPosition3D = anchoredPosition3D;
			target.localScale = localScale;
			target.localRotation = localRotation;
		}
	}

	private sealed class TextAppearance
	{
		private readonly RectAppearance rect;

		private readonly int layer;

		private readonly TMP_FontAsset font;

		private readonly Material fontSharedMaterial;

		private readonly TMP_SpriteAsset spriteAsset;

		private readonly FontStyles fontStyle;

		private readonly FontWeight fontWeight;

		private readonly float fontSize;

		private readonly float fontSizeMin;

		private readonly float fontSizeMax;

		private readonly bool enableAutoSizing;

		private readonly TextAlignmentOptions alignment;

		private readonly Color color;

		private readonly bool enableVertexGradient;

		private readonly VertexGradient colorGradient;

		private readonly TMP_ColorGradient colorGradientPreset;

		private readonly float characterSpacing;

		private readonly float wordSpacing;

		private readonly float lineSpacing;

		private readonly float paragraphSpacing;

		private readonly Vector4 margin;

		private readonly TextOverflowModes overflowMode;

		private readonly TextWrappingModes textWrappingMode;

		private readonly OTL_FeatureTag[] fontFeatures;

		private readonly bool richText;

		private readonly bool extraPadding;

		private readonly bool isRightToLeftText;

		private readonly bool maskable;

		internal Color Color => color;

		internal TextAppearance(TMP_Text source)
		{
			rect = new RectAppearance(source.rectTransform);
			layer = source.gameObject.layer;
			font = source.font;
			fontSharedMaterial = source.fontSharedMaterial;
			spriteAsset = source.spriteAsset;
			fontStyle = source.fontStyle;
			fontWeight = source.fontWeight;
			fontSize = source.fontSize;
			fontSizeMin = source.fontSizeMin;
			fontSizeMax = source.fontSizeMax;
			enableAutoSizing = source.enableAutoSizing;
			alignment = source.alignment;
			color = source.color;
			enableVertexGradient = source.enableVertexGradient;
			colorGradient = source.colorGradient;
			colorGradientPreset = source.colorGradientPreset;
			characterSpacing = source.characterSpacing;
			wordSpacing = source.wordSpacing;
			lineSpacing = source.lineSpacing;
			paragraphSpacing = source.paragraphSpacing;
			margin = source.margin;
			overflowMode = source.overflowMode;
			textWrappingMode = source.textWrappingMode;
			fontFeatures = source.fontFeatures?.ToArray() ?? Array.Empty<OTL_FeatureTag>();
			richText = source.richText;
			extraPadding = source.extraPadding;
			isRightToLeftText = source.isRightToLeftText;
			maskable = source.maskable;
		}

		internal bool Matches(TMP_Text source)
		{
			return rect.Matches(source.rectTransform) && layer == source.gameObject.layer && font == source.font && fontSharedMaterial == source.fontSharedMaterial && spriteAsset == source.spriteAsset && fontStyle == source.fontStyle && fontWeight == source.fontWeight && fontSize == source.fontSize && fontSizeMin == source.fontSizeMin && fontSizeMax == source.fontSizeMax && enableAutoSizing == source.enableAutoSizing && alignment == source.alignment && color == source.color && enableVertexGradient == source.enableVertexGradient && colorGradient.topLeft == source.colorGradient.topLeft && colorGradient.topRight == source.colorGradient.topRight && colorGradient.bottomLeft == source.colorGradient.bottomLeft && colorGradient.bottomRight == source.colorGradient.bottomRight && colorGradientPreset == source.colorGradientPreset && characterSpacing == source.characterSpacing && wordSpacing == source.wordSpacing && lineSpacing == source.lineSpacing && paragraphSpacing == source.paragraphSpacing && margin == source.margin && overflowMode == source.overflowMode && textWrappingMode == source.textWrappingMode && MatchesFontFeatures(source.fontFeatures) && richText == source.richText && extraPadding == source.extraPadding && isRightToLeftText == source.isRightToLeftText && maskable == source.maskable;
		}

		private bool MatchesFontFeatures(List<OTL_FeatureTag> features)
		{
			int num = features?.Count ?? 0;
			if (fontFeatures.Length != num)
			{
				return false;
			}
			for (int i = 0; i < num; i++)
			{
				if (fontFeatures[i] != features[i])
				{
					return false;
				}
			}
			return true;
		}

		internal void Apply(TMP_Text target)
		{
			rect.Apply(target.rectTransform);
			target.gameObject.layer = layer;
			target.font = font;
			target.fontSharedMaterial = fontSharedMaterial;
			target.spriteAsset = spriteAsset;
			target.fontStyle = fontStyle;
			target.fontWeight = fontWeight;
			target.fontSize = fontSize;
			target.fontSizeMin = fontSizeMin;
			target.fontSizeMax = fontSizeMax;
			target.enableAutoSizing = enableAutoSizing;
			target.alignment = alignment;
			target.color = color;
			target.enableVertexGradient = enableVertexGradient;
			target.colorGradient = colorGradient;
			target.colorGradientPreset = colorGradientPreset;
			target.characterSpacing = characterSpacing;
			target.wordSpacing = wordSpacing;
			target.lineSpacing = lineSpacing;
			target.paragraphSpacing = paragraphSpacing;
			target.margin = margin;
			target.overflowMode = overflowMode;
			target.textWrappingMode = textWrappingMode;
			target.fontFeatures = new List<OTL_FeatureTag>(fontFeatures);
			target.richText = richText;
			target.extraPadding = extraPadding;
			target.isRightToLeftText = isRightToLeftText;
			target.maskable = maskable;
		}
	}

	private sealed class ImageAppearance
	{
		private readonly RectAppearance rect;

		private readonly int layer;

		private readonly Material material;

		private readonly Sprite sprite;

		private readonly Color color;

		private readonly Image.Type type;

		private readonly bool preserveAspect;

		private readonly bool fillCenter;

		private readonly Image.FillMethod fillMethod;

		private readonly int fillOrigin;

		private readonly float fillAmount;

		private readonly bool fillClockwise;

		private readonly float pixelsPerUnitMultiplier;

		private readonly bool useSpriteMesh;

		private readonly bool maskable;

		internal ImageAppearance(Image source)
		{
			rect = new RectAppearance(source.rectTransform);
			layer = source.gameObject.layer;
			material = source.material;
			sprite = source.sprite;
			color = source.color;
			type = source.type;
			preserveAspect = source.preserveAspect;
			fillCenter = source.fillCenter;
			fillMethod = source.fillMethod;
			fillOrigin = source.fillOrigin;
			fillAmount = source.fillAmount;
			fillClockwise = source.fillClockwise;
			pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
			useSpriteMesh = source.useSpriteMesh;
			maskable = source.maskable;
		}

		internal bool Matches(Image source)
		{
			return rect.Matches(source.rectTransform) && layer == source.gameObject.layer && material == source.material && sprite == source.sprite && color == source.color && type == source.type && preserveAspect == source.preserveAspect && fillCenter == source.fillCenter && fillMethod == source.fillMethod && fillOrigin == source.fillOrigin && fillAmount == source.fillAmount && fillClockwise == source.fillClockwise && pixelsPerUnitMultiplier == source.pixelsPerUnitMultiplier && useSpriteMesh == source.useSpriteMesh && maskable == source.maskable;
		}

		internal void Apply(Image target)
		{
			rect.Apply(target.rectTransform);
			target.gameObject.layer = layer;
			target.material = material;
			target.sprite = sprite;
			target.color = color;
			target.type = type;
			target.preserveAspect = preserveAspect;
			target.fillCenter = fillCenter;
			target.fillMethod = fillMethod;
			target.fillOrigin = fillOrigin;
			target.fillAmount = fillAmount;
			target.fillClockwise = fillClockwise;
			target.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
			target.useSpriteMesh = useSpriteMesh;
			target.maskable = maskable;
		}
	}

	private GameObject container;

	private GameObject sourcePrefab;

	private TMP_Text sourceAmount;

	private Image sourceIcon;

	private TextAppearance textAppearance;

	private ImageAppearance imageAppearance;

	internal TMP_Text Amount { get; private set; }

	internal Image Icon { get; private set; }

	internal Image Bait { get; private set; }

	internal Image Mead { get; private set; }

	internal bool Ready { get; private set; }

	internal int Revision { get; private set; }

	internal void Refresh(GameObject prefab, bool refreshDonors = false)
	{
		if (sourcePrefab != prefab || !sourceAmount || !sourceIcon || refreshDonors)
		{
			sourcePrefab = prefab;
			sourceAmount = ((!prefab) ? null : prefab.transform.Find("amount")?.GetComponent<TMP_Text>());
			sourceIcon = ((!prefab) ? null : prefab.transform.Find("icon")?.GetComponent<Image>());
		}
		Ready = (bool)sourceAmount && (bool)sourceAmount.font && (bool)sourceIcon && (bool)DisplayModule.instance;
		if (Ready && (!container || !Amount || !Icon || !Bait || !Mead || textAppearance == null || !textAppearance.Matches(sourceAmount) || imageAppearance == null || !imageAppearance.Matches(sourceIcon)))
		{
			textAppearance = new TextAppearance(sourceAmount);
			imageAppearance = new ImageAppearance(sourceIcon);
			if (!container)
			{
				container = new GameObject("MLUI_AmmoTemplates");
				container.SetActive(value: false);
				container.transform.SetParent(DisplayModule.instance.transform, worldPositionStays: false);
			}
			if (!Amount)
			{
				Amount = CreateTemplate<TextMeshProUGUI>("MLUI_AmmoAmount");
			}
			if (!Icon)
			{
				Icon = CreateTemplate<Image>("MLUI_AmmoIcon");
			}
			if (!Bait)
			{
				Bait = CreateTemplate<Image>("MLUI_AmmoBait");
			}
			if (!Mead)
			{
				Mead = CreateTemplate<Image>("MLUI_AmmoMead");
			}
			Amount.text = string.Empty;
			ApplySettings();
		}
	}

	private T CreateTemplate<T>(string name) where T : Graphic
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(container.transform, worldPositionStays: false);
		return gameObject.AddComponent<T>();
	}

	internal void ApplySettings()
	{
		if (textAppearance != null && imageAppearance != null)
		{
			ApplyAmount(Amount);
			ApplyIcon(Icon, 0);
			ApplyIcon(Bait, 1);
			ApplyIcon(Mead, 2);
			if ((bool)Amount)
			{
				Amount.gameObject.SetActive(value: false);
			}
			if ((bool)Icon)
			{
				Icon.gameObject.SetActive(value: false);
			}
			if ((bool)Bait)
			{
				Bait.gameObject.SetActive(value: false);
			}
			if ((bool)Mead)
			{
				Mead.gameObject.SetActive(value: false);
			}
			Revision++;
		}
	}

	internal void ApplyAmount(TMP_Text text)
	{
		if ((bool)text && textAppearance != null)
		{
			textAppearance.Apply(text);
			text.rectTransform.anchoredPosition = DisplayModule.ammoCountPosition.Value;
			text.fontSize = DisplayModule.ammoCountFontSize.Value;
			text.color = ((DisplayModule.ammoCountColor.Value == Color.clear) ? textAppearance.Color : DisplayModule.ammoCountColor.Value);
			text.horizontalAlignment = DisplayModule.ammoCountAlignment.Value;
			text.raycastTarget = false;
		}
	}

	internal void ApplyIcon(Image image, int kind)
	{
		if ((bool)image && imageAppearance != null)
		{
			imageAppearance.Apply(image);
			image.raycastTarget = false;
			switch (kind)
			{
			case 0:
				image.rectTransform.anchoredPosition = DisplayModule.ammoIconPosition.Value;
				image.rectTransform.sizeDelta = DisplayModule.ammoIconSize.Value;
				break;
			case 1:
				image.rectTransform.anchorMin = new Vector2(0.5f, 0f);
				image.rectTransform.anchorMax = new Vector2(1f, 0.5f);
				break;
			default:
				image.rectTransform.anchorMin = new Vector2(0.6f, 0.6f);
				image.rectTransform.anchorMax = new Vector2(1f, 1f);
				break;
			}
		}
	}

	internal void Dispose()
	{
		Ready = false;
		if ((bool)container)
		{
			UnityEngine.Object.Destroy(container);
		}
		container = null;
		sourcePrefab = null;
		sourceAmount = null;
		sourceIcon = null;
		Amount = null;
		Icon = null;
		Bait = null;
		Mead = null;
		textAppearance = null;
		imageAppearance = null;
	}
}
