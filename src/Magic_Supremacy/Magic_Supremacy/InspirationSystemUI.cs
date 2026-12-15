using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Magic_Supremacy;

public static class InspirationSystemUI
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Lifecycle = true;
		public const bool Build = true;
		public const bool Update = false;
		public const bool Assets = true;
		public const bool Filter = true;
	}

	private enum InspirationProgressTextMode
	{
		Percent,
		Fraction,
		Hidden,
		Points
	}

	private sealed class UiPresetDef
	{
		public float PosX;
		public float PosY;
		public float IconScale;
		public float TextOffsetX;
		public float TextOffsetY;
		public int TextFontSize;
		public string TextColor;
	}

	private sealed class SlotRefs
	{
		public RectTransform Root;
		public Image MaxIcon;
		public Image ActiveIcon;
		public GameObject CooldownObject;
		public TMP_Text PrimaryText;
		public TMP_Text TimeText;
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	private static class InspirationSystemUI_Hud_Update_Patch
	{
		private static void Postfix(Hud __instance)
		{
			if (_initialized)
			{
				ManualUpdate();
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
	private static class InspirationSystemUI_Hud_UpdateStatusEffects_Patch
	{
		private static void Prefix(List<StatusEffect> statusEffects)
		{
			if (!_initialized || !IsCustomUiEnabled() || statusEffects == null || statusEffects.Count == 0)
			{
				return;
			}
			for (int num = statusEffects.Count - 1; num >= 0; num--)
			{
				StatusEffect statusEffect = statusEffects[num];
				if (ShouldHideFromVanillaHud(statusEffect))
				{
					if (_filterLogOnce.Add(statusEffect.NameHash()))
					{
						LogFilter("Hidden vanilla HUD icon for '" + statusEffect.name + "'.");
					}
					statusEffects.RemoveAt(num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	private static class InspirationSystemUI_Hud_OnDestroy_Patch
	{
		private static void Prefix()
		{
			CleanupUi();
			LogLifecycle("HUD destroyed. Inspiration UI cleaned up.");
		}
	}

	private const string InspirationMaxIconPrefix = "Inspiration_Max_";
	private const string InspirationActiveIconPrefix = "Inspiration_Active_";
	private const string InspirationIconSuffix = "_DO";
	private const int InspirationIconMinIndex = 0;
	private const int InspirationIconMaxIndex = 8;
	private static readonly Dictionary<int, Sprite> _inspirationMaxSprites = new Dictionary<int, Sprite>();
	private static readonly Dictionary<int, Sprite> _inspirationActiveSprites = new Dictionary<int, Sprite>();
	private static bool _inspirationSpritesLoaded;
	private static bool _initialized;
	private static bool _uiBuilt;
	private static GameObject _rootObject;
	private static RectTransform _rootRect;
	private static Hud _lastHud;
	private static SlotRefs _inspirationSlot;
	private static readonly HashSet<int> _filterLogOnce = new HashSet<int>();
	private static bool _lastInspirationVisible;
	private static string _lastInspirationText = string.Empty;
	private static Sprite _lastInspirationMaxSprite;
	private static Sprite _lastInspirationActiveSprite;
	private static void LogLifecycle(string msg)
	{
	}

	private static void LogBuild(string msg)
	{
	}

	private static void LogUpdate(string msg)
	{
	}

	private static void LogAssets(string msg)
	{
	}

	private static void LogFilter(string msg)
	{
	}

	public static void Initialize()
	{
		if (_initialized)
		{
			LogLifecycle("Initialize called more than once. Ignored.");
			return;
		}
		LoadInspirationSprites();
		_initialized = true;
		LogLifecycle("InspirationSystemUI initialized.");
	}

	public static bool IsCustomUiEnabled()
	{
		if (_initialized)
		{
			return InspirationSystemConfigs.IsCustomUiEnabled();
		}
		return false;
	}

	private static void LoadInspirationSprites()
	{
		_inspirationSpritesLoaded = true;
		_inspirationMaxSprites.Clear();
		_inspirationActiveSprites.Clear();
		AssetBundle mainAssetBundle = Magic_SupremacyPlugin.MainAssetBundle;
		if (mainAssetBundle == null)
		{
			LogAssets("MainAssetBundle is null. Inspiration sprites could not be loaded.");
			return;
		}
		for (int i = 0; i <= 8; i++)
		{
			string text = string.Format("{0}{1}{2}", "Inspiration_Max_", i, "_DO");
			string text2 = string.Format("{0}{1}{2}", "Inspiration_Active_", i, "_DO");
			try
			{
				Sprite sprite = mainAssetBundle.LoadAsset<Sprite>(text);
				if (sprite != null)
				{
					_inspirationMaxSprites[i] = sprite;
					LogAssets("Loaded Inspiration max sprite '" + text + "'.");
				}
				else
				{
					LogAssets("Inspiration max sprite not found: '" + text + "'.");
				}
			}
			catch (Exception arg)
			{
				LogAssets($"Exception while loading Inspiration max sprite '{text}': {arg}");
			}
			try
			{
				Sprite sprite2 = mainAssetBundle.LoadAsset<Sprite>(text2);
				if (sprite2 != null)
				{
					_inspirationActiveSprites[i] = sprite2;
					LogAssets("Loaded Inspiration active sprite '" + text2 + "'.");
				}
				else
				{
					LogAssets("Inspiration active sprite not found: '" + text2 + "'.");
				}
			}
			catch (Exception arg2)
			{
				LogAssets($"Exception while loading Inspiration active sprite '{text2}': {arg2}");
			}
		}
	}

	private static Sprite GetInspirationMaxSprite(int maxPoints)
	{
		if (!_inspirationSpritesLoaded)
		{
			LoadInspirationSprites();
		}
		int key = Mathf.Clamp(maxPoints, 0, 8);
		if (_inspirationMaxSprites.TryGetValue(key, out var value))
		{
			return value;
		}
		if (_inspirationMaxSprites.TryGetValue(0, out var value2))
		{
			return value2;
		}
		return null;
	}

	private static Sprite GetInspirationActiveSprite(int currentPoints)
	{
		if (!_inspirationSpritesLoaded)
		{
			LoadInspirationSprites();
		}
		int key = Mathf.Clamp(currentPoints, 0, 8);
		if (_inspirationActiveSprites.TryGetValue(key, out var value))
		{
			return value;
		}
		if (_inspirationActiveSprites.TryGetValue(0, out var value2))
		{
			return value2;
		}
		return null;
	}

	private static UiPresetDef BuildInspirationPreset()
	{
		return new UiPresetDef
		{
			PosX = InspirationSystemConfigs.GetUiPosX(),
			PosY = InspirationSystemConfigs.GetUiPosY(),
			IconScale = InspirationSystemConfigs.GetUiIconScale(),
			TextOffsetX = InspirationSystemConfigs.GetUiTextOffsetX(),
			TextOffsetY = InspirationSystemConfigs.GetUiTextOffsetY(),
			TextFontSize = InspirationSystemConfigs.GetUiTextFontSize(),
			TextColor = InspirationSystemConfigs.GetUiTextColor()
		};
	}

	private static void EnsureUiBuilt()
	{
		if (_initialized)
		{
			Hud instance = Hud.instance;
			if (!(instance == null) && !(instance.m_rootObject == null) && !(instance.m_statusEffectTemplate == null) && (!_uiBuilt || !(_lastHud == instance) || !(_rootObject != null)))
			{
				CleanupUi();
				_lastHud = instance;
				_rootObject = new GameObject("Magic_Supremacy_InspirationSystemUI");
				_rootRect = _rootObject.AddComponent<RectTransform>();
				_rootRect.SetParent(instance.m_rootObject.transform, worldPositionStays: false);
				_rootRect.anchorMin = Vector2.zero;
				_rootRect.anchorMax = Vector2.one;
				_rootRect.offsetMin = Vector2.zero;
				_rootRect.offsetMax = Vector2.zero;
				_rootRect.SetAsLastSibling();
				_inspirationSlot = CreateSlot("InspirationSlot");
				_uiBuilt = true;
				LogBuild("Inspiration UI root and slot created.");
			}
		}
	}

	private static SlotRefs CreateSlot(string objectName)
	{
		RectTransform rectTransform = UnityEngine.Object.Instantiate(Hud.instance.m_statusEffectTemplate, _rootRect);
		rectTransform.gameObject.name = objectName;
		rectTransform.gameObject.SetActive(value: true);
		Image image = FindChildComponent<Image>(rectTransform, "Icon");
		Transform transform = rectTransform.Find("Cooldown");
		TMP_Text timeText = FindChildComponent<TMP_Text>(rectTransform, "TimeText");
		TMP_Text tMP_Text = FindPrimaryText(rectTransform);
		Image image2 = image;
		Image image3 = null;
		if (image2 != null)
		{
			image2.gameObject.name = "MaxIcon";
			image2.gameObject.SetActive(value: true);
			GameObject gameObject = UnityEngine.Object.Instantiate(image2.gameObject, image2.transform.parent);
			gameObject.name = "ActiveIcon";
			image3 = gameObject.GetComponent<Image>();
			RectTransform rectTransform2 = image2.rectTransform;
			RectTransform rectTransform3 = image3.rectTransform;
			CopyRectTransform(rectTransform2, rectTransform3);
			image2.transform.SetAsFirstSibling();
			image3.transform.SetSiblingIndex(image2.transform.GetSiblingIndex() + 1);
			if (tMP_Text != null)
			{
				tMP_Text.transform.SetAsLastSibling();
			}
		}
		SlotRefs slotRefs = new SlotRefs
		{
			Root = rectTransform,
			MaxIcon = image2,
			ActiveIcon = image3,
			CooldownObject = ((transform != null) ? transform.gameObject : null),
			PrimaryText = tMP_Text,
			TimeText = timeText
		};
		if (slotRefs.TimeText != null)
		{
			slotRefs.TimeText.gameObject.SetActive(value: false);
		}
		if (slotRefs.CooldownObject != null)
		{
			slotRefs.CooldownObject.SetActive(value: false);
		}
		return slotRefs;
	}

	private static void CleanupUi()
	{
		if (_rootObject != null)
		{
			UnityEngine.Object.Destroy(_rootObject);
		}
		_rootObject = null;
		_rootRect = null;
		_inspirationSlot = null;
		_uiBuilt = false;
		_lastHud = null;
		_lastInspirationVisible = false;
		_lastInspirationText = string.Empty;
		_lastInspirationMaxSprite = null;
		_lastInspirationActiveSprite = null;
	}

	private static void ManualUpdate()
	{
		if (!_initialized)
		{
			return;
		}
		EnsureUiBuilt();
		if (!_uiBuilt || _rootObject == null || _rootRect == null)
		{
			return;
		}
		Hud instance = Hud.instance;
		if (instance == null || !instance.IsVisible() || Minimap.IsOpen())
		{
			if (_rootObject.activeSelf)
			{
				_rootObject.SetActive(value: false);
			}
			return;
		}
		if (!_rootObject.activeSelf)
		{
			_rootObject.SetActive(value: true);
		}
		if (!IsCustomUiEnabled())
		{
			SetSlotVisible(_inspirationSlot, visible: false);
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			SetSlotVisible(_inspirationSlot, visible: false);
		}
		else
		{
			UpdateInspirationSlot(localPlayer);
		}
	}

	private static void UpdateInspirationSlot(Player player)
	{
		if (_inspirationSlot == null)
		{
			return;
		}
		UiPresetDef preset = BuildInspirationPreset();
		ApplyPreset(_inspirationSlot, preset);
		if (!InspirationSystem.TryGetUIData(player, out var data))
		{
			SetSlotVisible(_inspirationSlot, visible: false);
			_lastInspirationVisible = false;
			return;
		}
		Sprite inspirationMaxSprite = GetInspirationMaxSprite(data.MaxPoints);
		Sprite inspirationActiveSprite = GetInspirationActiveSprite(data.CurrentPoints);
		string text = BuildInspirationDisplayText(data);
		SetSlotVisible(_inspirationSlot, visible: true);
		if (_inspirationSlot.MaxIcon != null && _lastInspirationMaxSprite != inspirationMaxSprite)
		{
			_inspirationSlot.MaxIcon.sprite = inspirationMaxSprite;
			_lastInspirationMaxSprite = inspirationMaxSprite;
		}
		if (_inspirationSlot.ActiveIcon != null && _lastInspirationActiveSprite != inspirationActiveSprite)
		{
			_inspirationSlot.ActiveIcon.sprite = inspirationActiveSprite;
			_lastInspirationActiveSprite = inspirationActiveSprite;
		}
		bool flag = string.IsNullOrEmpty(text);
		if (_inspirationSlot.PrimaryText != null)
		{
			if (_inspirationSlot.PrimaryText.gameObject.activeSelf == flag)
			{
				_inspirationSlot.PrimaryText.gameObject.SetActive(!flag);
			}
			if (!flag && !string.Equals(_lastInspirationText, text, StringComparison.Ordinal))
			{
				_inspirationSlot.PrimaryText.text = text;
				_lastInspirationText = text;
			}
			else if (flag)
			{
				_lastInspirationText = string.Empty;
			}
		}
		_lastInspirationVisible = true;
		LogUpdate($"Inspiration UI updated. Points={data.CurrentPoints}/{data.MaxPoints}, Text='{text}'");
	}

	private static string BuildInspirationDisplayText(InspirationSystem.InspirationUIData data)
	{
		InspirationProgressTextMode inspirationProgressTextMode = ParseProgressTextMode(InspirationSystemConfigs.GetUiProgressTextMode());
		bool flag = data.MaxPoints > 0 && data.CurrentPoints >= data.MaxPoints;
		switch (inspirationProgressTextMode)
		{
		case InspirationProgressTextMode.Percent:
		{
			if (flag)
			{
				return "100%";
			}
			int num4 = Mathf.Clamp(Mathf.RoundToInt(data.ProgressNormalized * 100f), 0, 100);
			return $"{num4}%";
		}
		case InspirationProgressTextMode.Fraction:
		{
			if (flag)
			{
				return "100/100";
			}
			int num2 = Mathf.FloorToInt(data.Progress);
			int num3 = Mathf.RoundToInt(data.ProgressMax);
			return $"{num2}/{num3}";
		}
		case InspirationProgressTextMode.Hidden:
			return string.Empty;
		case InspirationProgressTextMode.Points:
			return $"{data.CurrentPoints}/{data.MaxPoints}";
		default:
		{
			if (flag)
			{
				return "100%";
			}
			int num = Mathf.Clamp(Mathf.RoundToInt(data.ProgressNormalized * 100f), 0, 100);
			return $"{num}%";
		}
		}
	}

	private static bool ShouldHideFromVanillaHud(StatusEffect statusEffect)
	{
		if (statusEffect == null)
		{
			return false;
		}
		int num = statusEffect.NameHash();
		int visualStatusEffectNameHash = InspirationSystem.GetVisualStatusEffectNameHash();
		if (visualStatusEffectNameHash != 0 && num == visualStatusEffectNameHash)
		{
			return true;
		}
		return false;
	}

	private static InspirationProgressTextMode ParseProgressTextMode(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return InspirationProgressTextMode.Percent;
		}
		if (Enum.TryParse<InspirationProgressTextMode>(raw, ignoreCase: true, out var result))
		{
			return result;
		}
		return InspirationProgressTextMode.Percent;
	}

	private static void ApplyPreset(SlotRefs slot, UiPresetDef preset)
	{
		if (slot != null && !(slot.Root == null) && preset != null)
		{
			slot.Root.anchorMin = new Vector2(0f, 0f);
			slot.Root.anchorMax = new Vector2(0f, 0f);
			slot.Root.pivot = new Vector2(0f, 0f);
			slot.Root.anchoredPosition = new Vector2(preset.PosX, preset.PosY);
			slot.Root.localScale = Vector3.one * preset.IconScale;
			if (slot.MaxIcon != null)
			{
				slot.MaxIcon.gameObject.SetActive(value: true);
			}
			if (slot.ActiveIcon != null)
			{
				slot.ActiveIcon.gameObject.SetActive(value: true);
			}
			if (slot.PrimaryText != null)
			{
				slot.PrimaryText.rectTransform.anchoredPosition = new Vector2(preset.TextOffsetX, preset.TextOffsetY);
				slot.PrimaryText.enableAutoSizing = false;
				slot.PrimaryText.fontSize = preset.TextFontSize;
				slot.PrimaryText.fontSizeMin = preset.TextFontSize;
				slot.PrimaryText.fontSizeMax = preset.TextFontSize;
				slot.PrimaryText.color = ParseColorOrDefault(preset.TextColor, Color.white);
			}
			if (slot.TimeText != null)
			{
				slot.TimeText.gameObject.SetActive(value: false);
			}
			if (slot.CooldownObject != null)
			{
				slot.CooldownObject.SetActive(value: false);
			}
		}
	}

	private static void CopyRectTransform(RectTransform source, RectTransform target)
	{
		if (!(source == null) && !(target == null))
		{
			target.anchorMin = source.anchorMin;
			target.anchorMax = source.anchorMax;
			target.pivot = source.pivot;
			target.anchoredPosition = source.anchoredPosition;
			target.sizeDelta = source.sizeDelta;
			target.offsetMin = source.offsetMin;
			target.offsetMax = source.offsetMax;
			target.localScale = source.localScale;
			target.localRotation = source.localRotation;
		}
	}

	private static Color ParseColorOrDefault(string raw, Color fallback)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return fallback;
		}
		if (ColorUtility.TryParseHtmlString(raw, out var color))
		{
			return color;
		}
		return fallback;
	}

	private static void SetSlotVisible(SlotRefs slot, bool visible)
	{
		if (!(slot?.Root == null) && slot.Root.gameObject.activeSelf != visible)
		{
			slot.Root.gameObject.SetActive(visible);
		}
	}

	private static T FindChildComponent<T>(RectTransform root, string childName) where T : Component
	{
		if (root == null || string.IsNullOrEmpty(childName))
		{
			return null;
		}
		Transform transform = root.Find(childName);
		if (transform == null)
		{
			return null;
		}
		return transform.GetComponent<T>();
	}

	private static TMP_Text FindPrimaryText(RectTransform root)
	{
		if (root == null)
		{
			return null;
		}
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(componentsInChildren[i] == null) && !string.Equals(componentsInChildren[i].name, "TimeText", StringComparison.Ordinal))
			{
				return componentsInChildren[i];
			}
		}
		return null;
	}
}
