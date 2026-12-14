// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal static class UIBuilder
{
	private static Color DividerColor = new Color(1f, 1f, 1f, 0.1f);

	private static Sprite _cachedUiSprite;

	private static bool _spriteSearchDone = false;

	private static Sprite _cachedPinIcon;

	private static bool _pinIconLoadAttempted = false;

	private static bool _vanillaBtnCached = false;

	private static Sprite _vanillaBtnSprite;

	private static Material _vanillaBtnMaterial;

	private static ColorBlock _vanillaBtnColors;

	private static Font _vanillaBtnFont;

	private static int _vanillaBtnFontSize;

	private static FontStyle _vanillaBtnFontStyle;

	private static Color _vanillaBtnTextColor;

	private static bool _vanillaBtnHasOutline;

	private static Color _vanillaBtnOutlineColor;

	private static Vector2 _vanillaBtnOutlineDistance;

	private static Selectable.Transition _vanillaBtnTransition;

	private static SpriteState _vanillaBtnSpriteState;

	private static AnimationTriggers _vanillaBtnAnimTriggers;

	private static GameObject _cachedButtonSfxPrefab;

	private static Color ValheimOrange => PinModule.ButtonTextColor?.Value ?? new Color(1f, 0.631f, 0.239f, 1f);

	internal static Sprite GetBackgroundSprite()
	{
		if (_cachedUiSprite != null)
		{
			return _cachedUiSprite;
		}
		if (_spriteSearchDone)
		{
			return null;
		}
		Sprite[] array = Resources.FindObjectsOfTypeAll<Sprite>();
		Sprite sprite = null;
		Sprite[] array2 = array;
		foreach (Sprite sprite2 in array2)
		{
			if (!(sprite2 == null))
			{
				if (sprite2.name == "UISprite")
				{
					_cachedUiSprite = sprite2;
					break;
				}
				if (sprite == null && sprite2.name == "Knob")
				{
					sprite = sprite2;
				}
			}
		}
		if (_cachedUiSprite == null)
		{
			_cachedUiSprite = sprite;
		}
		_spriteSearchDone = true;
		if (_cachedUiSprite != null)
		{
			DebugLogger.Verbose("Found background sprite: " + _cachedUiSprite.name);
		}
		else
		{
			DebugLogger.Warning("No suitable background sprite found");
		}
		return _cachedUiSprite;
	}

	public static void PlayButtonSFX()
	{
		if (_cachedButtonSfxPrefab == null)
		{
			InventoryGui instance = InventoryGui.instance;
			if (instance != null)
			{
				EffectList setActiveGroupEffects = instance.m_setActiveGroupEffects;
				if (setActiveGroupEffects != null && setActiveGroupEffects.m_effectPrefabs?.Length > 0)
				{
					_cachedButtonSfxPrefab = instance.m_setActiveGroupEffects.m_effectPrefabs[0].m_prefab;
					if (_cachedButtonSfxPrefab != null)
					{
						DebugLogger.Log("Cached button SFX prefab: " + _cachedButtonSfxPrefab.name);
					}
				}
			}
		}
		if (_cachedButtonSfxPrefab != null)
		{
			Player localPlayer = Player.m_localPlayer;
			Vector3 position = ((localPlayer != null) ? localPlayer.transform.position : Vector3.zero);
			UnityEngine.Object.Instantiate(_cachedButtonSfxPrefab, position, Quaternion.identity);
		}
	}

	private static void CacheVanillaButtonStyle()
	{
		if (_vanillaBtnCached)
		{
			return;
		}
		_vanillaBtnCached = true;
		if (InventoryGui.instance == null)
		{
			return;
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(InventoryGui), "m_craftButton");
		if (fieldInfo == null)
		{
			DebugLogger.Warning("Vanilla button style: m_craftButton field not found");
			return;
		}
		Button button = fieldInfo.GetValue(InventoryGui.instance) as Button;
		if (button == null)
		{
			DebugLogger.Warning("Vanilla button style: m_craftButton value is null");
			return;
		}
		Image component = button.GetComponent<Image>();
		if (component != null)
		{
			_vanillaBtnSprite = component.sprite;
			_vanillaBtnMaterial = component.material;
		}
		_vanillaBtnColors = button.colors;
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			_vanillaBtnFont = componentInChildren.font;
			_vanillaBtnFontSize = componentInChildren.fontSize;
			_vanillaBtnFontStyle = componentInChildren.fontStyle;
			_vanillaBtnTextColor = componentInChildren.color;
		}
		Outline componentInChildren2 = button.GetComponentInChildren<Outline>();
		if (componentInChildren2 != null)
		{
			_vanillaBtnHasOutline = true;
			_vanillaBtnOutlineColor = componentInChildren2.effectColor;
			_vanillaBtnOutlineDistance = componentInChildren2.effectDistance;
		}
		_vanillaBtnTransition = button.transition;
		_vanillaBtnSpriteState = button.spriteState;
		_vanillaBtnAnimTriggers = button.animationTriggers;
		DebugLogger.Log($"Vanilla button style cached (sprite={_vanillaBtnSprite?.name}, font={_vanillaBtnFont?.name}, transition={_vanillaBtnTransition})");
	}

	public static Button CreateVanillaButton(Transform parent, string label, float minWidth = -1f, float minHeight = 35f)
	{
		CacheVanillaButtonStyle();
		GameObject gameObject = new GameObject("Btn_" + label, typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Image image = gameObject.AddComponent<Image>();
		if (_vanillaBtnSprite != null)
		{
			image.sprite = _vanillaBtnSprite;
			image.material = _vanillaBtnMaterial;
			image.type = ((_vanillaBtnSprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image.color = Color.white;
		}
		else
		{
			Sprite sprite = (image.sprite = GetBackgroundSprite());
			if (sprite != null && sprite.border != Vector4.zero)
			{
				image.type = Image.Type.Sliced;
			}
			image.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
		}
		image.raycastTarget = true;
		Button button = gameObject.AddComponent<Button>();
		if (_vanillaBtnSprite != null)
		{
			button.colors = _vanillaBtnColors;
			button.transition = _vanillaBtnTransition;
			if (_vanillaBtnTransition == Selectable.Transition.SpriteSwap)
			{
				button.spriteState = _vanillaBtnSpriteState;
			}
			if (_vanillaBtnTransition == Selectable.Transition.Animation && _vanillaBtnAnimTriggers != null)
			{
				button.animationTriggers = _vanillaBtnAnimTriggers;
			}
		}
		else
		{
			ColorBlock colors = button.colors;
			colors.normalColor = new Color(1f, 0.77f, 0.31f, 0.9f);
			colors.highlightedColor = new Color(1f, 0.85f, 0.5f, 1f);
			colors.pressedColor = new Color(0.8f, 0.6f, 0.2f, 1f);
			button.colors = colors;
		}
		button.targetGraphic = image;
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = minHeight;
		if (minWidth > 0f)
		{
			layoutElement.minWidth = minWidth;
		}
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject2 = new GameObject("Text", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject2.AddComponent<Text>();
		text.raycastTarget = false;
		text.text = label;
		text.alignment = TextAnchor.MiddleCenter;
		if (_vanillaBtnFont != null)
		{
			text.font = UIManager.GetGameFont();
			text.fontSize = _vanillaBtnFontSize;
			text.fontStyle = _vanillaBtnFontStyle;
		}
		else
		{
			text.font = UIManager.GetGameFont();
			text.fontSize = 16;
			text.fontStyle = FontStyle.Bold;
		}
		text.color = ValheimOrange;
		Outline outline = gameObject2.AddComponent<Outline>();
		if (_vanillaBtnHasOutline)
		{
			outline.effectColor = _vanillaBtnOutlineColor;
			outline.effectDistance = _vanillaBtnOutlineDistance;
		}
		else
		{
			outline.effectColor = Color.black;
			outline.effectDistance = new Vector2(1f, -1f);
		}
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		button.onClick.AddListener(PlayButtonSFX);
		return button;
	}

	public static Button CreateSmallVanillaButton(Transform parent, string label, float size = 32f)
	{
		Button button = CreateVanillaButton(parent, label, -1f, size);
		LayoutElement component = button.GetComponent<LayoutElement>();
		component.minWidth = size;
		component.minHeight = size;
		component.preferredWidth = size;
		component.preferredHeight = size;
		component.flexibleWidth = 0f;
		return button;
	}

	public static GameObject CreateModalOverlay(Transform parent, Action onClick)
	{
		DebugLogger.Log("Creating modal overlay");
		GameObject gameObject = new GameObject("ModalOverlay", typeof(RectTransform));
		gameObject.layer = 5;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		Image image = gameObject.AddComponent<Image>();
		image.color = new Color(0f, 0f, 0f, 0.35f);
		image.raycastTarget = true;
		Button button = gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = Color.white;
		colors.pressedColor = Color.white;
		colors.selectedColor = Color.white;
		colors.disabledColor = Color.white;
		button.colors = colors;
		if (onClick != null)
		{
			button.onClick.AddListener(delegate
			{
				onClick();
			});
		}
		gameObject.SetActive(value: false);
		DebugLogger.Log("Modal overlay created");
		return gameObject;
	}

	private static ControlsInfoPanel CreateControlsInfoPanel(Transform panelParent, Font font, Font titleFont)
	{
		GameObject gameObject = new GameObject("ControlsInfoPanel", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(panelParent, worldPositionStays: false);
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(-80f, -155f);
		component.offsetMax = new Vector2(80f, 20f);
		Image image = gameObject.AddComponent<Image>();
		image.raycastTarget = true;
		if (TryGetTrophiesPanelBackground(out var sprite, out var material))
		{
			image.sprite = sprite;
			image.material = material;
			image.type = ((sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image.color = Color.white;
		}
		else
		{
			Sprite backgroundSprite = GetBackgroundSprite();
			if (backgroundSprite != null)
			{
				image.sprite = backgroundSprite;
				image.type = Image.Type.Sliced;
			}
			image.color = new Color(0f, 0f, 0f, 0.92f);
		}
		ControlsInfoPanel controlsInfoPanel = gameObject.AddComponent<ControlsInfoPanel>();
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.spacing = 6f;
		verticalLayoutGroup.padding = new RectOffset(20, 20, 14, 14);
		GameObject gameObject2 = new GameObject("Title", typeof(RectTransform));
		gameObject2.layer = 5;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject2.AddComponent<Text>();
		text.text = PinModule.Instance?.LocalizationMgr.GetText("controls_title");
		text.font = titleFont;
		text.fontSize = 28;
		text.fontStyle = ((!(titleFont != font)) ? FontStyle.Bold : FontStyle.Normal);
		text.alignment = TextAnchor.MiddleCenter;
		text.color = new Color(1f, 0.718f, 0.357f, 1f);
		text.raycastTarget = false;
		Outline outline = gameObject2.AddComponent<Outline>();
		outline.effectColor = Color.black;
		outline.effectDistance = new Vector2(2f, -2f);
		LayoutElement layoutElement = gameObject2.AddComponent<LayoutElement>();
		layoutElement.minHeight = 36f;
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject3 = new GameObject("Rows", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		VerticalLayoutGroup verticalLayoutGroup2 = gameObject3.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup2.childControlHeight = true;
		verticalLayoutGroup2.childControlWidth = true;
		verticalLayoutGroup2.childForceExpandHeight = false;
		verticalLayoutGroup2.childForceExpandWidth = true;
		verticalLayoutGroup2.spacing = 4f;
		LayoutElement layoutElement2 = gameObject3.AddComponent<LayoutElement>();
		layoutElement2.flexibleWidth = 1f;
		layoutElement2.flexibleHeight = 1f;
		controlsInfoPanel.RowsParent = gameObject3.transform;
		GameObject gameObject4 = new GameObject("Note", typeof(RectTransform));
		gameObject4.layer = 5;
		gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text2 = gameObject4.AddComponent<Text>();
		text2.text = PinModule.Instance?.LocalizationMgr.GetText("controls_config_note_single");
		text2.font = font;
		text2.fontSize = 14;
		text2.fontStyle = FontStyle.Italic;
		text2.alignment = TextAnchor.MiddleCenter;
		text2.horizontalOverflow = HorizontalWrapMode.Overflow;
		text2.color = new Color(0.7f, 0.67f, 0.58f, 1f);
		text2.raycastTarget = false;
		LayoutElement layoutElement3 = gameObject4.AddComponent<LayoutElement>();
		layoutElement3.flexibleWidth = 1f;
		layoutElement3.minHeight = 22f;
		GameObject gameObject5 = new GameObject("CloseButtonContainer", typeof(RectTransform));
		gameObject5.layer = 5;
		gameObject5.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject5.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		LayoutElement layoutElement4 = gameObject5.AddComponent<LayoutElement>();
		layoutElement4.minHeight = 47f;
		layoutElement4.preferredHeight = 47f;
		layoutElement4.flexibleHeight = 0f;
		layoutElement4.flexibleWidth = 1f;
		Button button = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("close_button"), parent: gameObject5.transform, minWidth: 175f, minHeight: 47f);
		button.gameObject.name = "ControlsCloseButton";
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.fontSize = 20;
		}
		LayoutElement component2 = button.GetComponent<LayoutElement>();
		component2.flexibleWidth = 0f;
		component2.minWidth = 175f;
		component2.preferredWidth = 175f;
		component2.minHeight = 47f;
		component2.preferredHeight = 47f;
		button.GetComponent<RectTransform>().sizeDelta = new Vector2(175f, 47f);
		controlsInfoPanel.CloseButton = button;
		controlsInfoPanel.Initialize(font, GetBackgroundSprite());
		gameObject.SetActive(value: false);
		DebugLogger.Log("ControlsInfoPanel created");
		return controlsInfoPanel;
	}

	public static GroupNameDialog CreateGroupNameDialog(Transform parent, Font font)
	{
		DebugLogger.Log("Creating Group Name Dialog");
		GameObject gameObject = new GameObject("GroupNameDialogOverlay", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		GroupNameDialog groupNameDialog = gameObject.AddComponent<GroupNameDialog>();
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		Image image = gameObject.AddComponent<Image>();
		image.color = new Color(0f, 0f, 0f, 0.5f);
		image.raycastTarget = true;
		groupNameDialog.OverlayBg = image;
		GameObject gameObject2 = new GameObject("DialogBox", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		groupNameDialog.DialogRect = gameObject2.GetComponent<RectTransform>();
		groupNameDialog.DialogRect.anchorMin = new Vector2(0.5f, 0.5f);
		groupNameDialog.DialogRect.anchorMax = new Vector2(0.5f, 0.5f);
		groupNameDialog.DialogRect.pivot = new Vector2(0.5f, 0.5f);
		groupNameDialog.DialogRect.sizeDelta = new Vector2(320f, 160f);
		Image image2 = gameObject2.AddComponent<Image>();
		if (TryGetTrophiesPanelBackground(out var sprite, out var material))
		{
			image2.sprite = sprite;
			image2.material = material;
			image2.type = ((sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image2.color = Color.white;
		}
		else
		{
			Sprite backgroundSprite = GetBackgroundSprite();
			image2.sprite = backgroundSprite;
			image2.type = Image.Type.Simple;
			image2.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
		}
		image2.raycastTarget = true;
		groupNameDialog.BgImage = image2;
		VerticalLayoutGroup verticalLayoutGroup = gameObject2.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.spacing = 10f;
		verticalLayoutGroup.padding = new RectOffset(20, 20, 16, 16);
		GameObject gameObject3 = new GameObject("Prompt", typeof(RectTransform));
		gameObject3.layer = 5;
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		Text text = gameObject3.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = 16;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = ValheimOrange;
		string text2 = PinModule.Instance?.LocalizationMgr.GetText("group_name_prompt");
		text.text = text2;
		LayoutElement layoutElement = gameObject3.AddComponent<LayoutElement>();
		layoutElement.minHeight = 24f;
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject4 = new GameObject("InputField", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject4.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		Image image3 = gameObject4.AddComponent<Image>();
		if (TryGetVanillaInputFieldStyle(out var sprite2, out var material2, out var color, out var source))
		{
			image3.sprite = sprite2;
			image3.material = material2;
			image3.type = ((sprite2.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image3.color = color;
		}
		else
		{
			image3.color = new Color(0.15f, 0.12f, 0.08f, 0.9f);
		}
		InputField inputField = gameObject4.AddComponent<InputField>();
		inputField.characterLimit = 30;
		inputField.targetGraphic = image3;
		if (source != null)
		{
			inputField.transition = source.transition;
			inputField.colors = source.colors;
			inputField.spriteState = source.spriteState;
		}
		GameObject gameObject5 = new GameObject("Text", typeof(RectTransform));
		gameObject5.layer = 5;
		gameObject5.transform.SetParent(gameObject4.transform, worldPositionStays: false);
		Text text3 = gameObject5.AddComponent<Text>();
		text3.font = font;
		text3.fontSize = 16;
		text3.alignment = TextAnchor.MiddleLeft;
		text3.color = new Color(0.95f, 0.95f, 0.95f, 1f);
		text3.supportRichText = false;
		RectTransform component2 = gameObject5.GetComponent<RectTransform>();
		component2.anchorMin = Vector2.zero;
		component2.anchorMax = Vector2.one;
		component2.offsetMin = new Vector2(8f, 2f);
		component2.offsetMax = new Vector2(-8f, -2f);
		GameObject gameObject6 = new GameObject("Placeholder", typeof(RectTransform));
		gameObject6.layer = 5;
		gameObject6.transform.SetParent(gameObject4.transform, worldPositionStays: false);
		Text text4 = gameObject6.AddComponent<Text>();
		text4.font = font;
		text4.fontSize = 16;
		text4.fontStyle = FontStyle.Italic;
		text4.alignment = TextAnchor.MiddleLeft;
		text4.color = new Color(0.6f, 0.6f, 0.6f, 0.5f);
		text4.text = "...";
		RectTransform component3 = gameObject6.GetComponent<RectTransform>();
		component3.anchorMin = Vector2.zero;
		component3.anchorMax = Vector2.one;
		component3.offsetMin = new Vector2(8f, 2f);
		component3.offsetMax = new Vector2(-8f, -2f);
		inputField.textComponent = text3;
		inputField.placeholder = text4;
		groupNameDialog.NameInput = inputField;
		LayoutElement layoutElement2 = gameObject4.AddComponent<LayoutElement>();
		layoutElement2.minHeight = 32f;
		layoutElement2.flexibleWidth = 1f;
		GameObject gameObject7 = new GameObject("ButtonRow", typeof(RectTransform));
		gameObject7.layer = 5;
		gameObject7.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject7.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandWidth = true;
		horizontalLayoutGroup.spacing = 12f;
		LayoutElement layoutElement3 = gameObject7.AddComponent<LayoutElement>();
		layoutElement3.minHeight = 35f;
		layoutElement3.flexibleWidth = 1f;
		Button cancelButton = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("group_cancel"), parent: gameObject7.transform);
		groupNameDialog.CancelButton = cancelButton;
		Button confirmButton = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("group_confirm"), parent: gameObject7.transform);
		groupNameDialog.ConfirmButton = confirmButton;
		DebugLogger.Log("Group Name Dialog created");
		return groupNameDialog;
	}

	public static ConfirmDialog CreateConfirmDialog(Transform parent, Font font)
	{
		DebugLogger.Log("Creating Confirm Dialog");
		GameObject gameObject = new GameObject("ConfirmDialogOverlay", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		ConfirmDialog confirmDialog = gameObject.AddComponent<ConfirmDialog>();
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		Image image = gameObject.AddComponent<Image>();
		image.color = new Color(0f, 0f, 0f, 0.5f);
		image.raycastTarget = true;
		confirmDialog.OverlayBg = image;
		GameObject gameObject2 = new GameObject("DialogBox", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		confirmDialog.DialogRect = gameObject2.GetComponent<RectTransform>();
		confirmDialog.DialogRect.anchorMin = new Vector2(0.5f, 0.5f);
		confirmDialog.DialogRect.anchorMax = new Vector2(0.5f, 0.5f);
		confirmDialog.DialogRect.pivot = new Vector2(0.5f, 0.5f);
		confirmDialog.DialogRect.sizeDelta = new Vector2(320f, 140f);
		Image image2 = gameObject2.AddComponent<Image>();
		if (TryGetTrophiesPanelBackground(out var sprite, out var material))
		{
			image2.sprite = sprite;
			image2.material = material;
			image2.type = ((sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image2.color = Color.white;
		}
		else
		{
			Sprite backgroundSprite = GetBackgroundSprite();
			image2.sprite = backgroundSprite;
			image2.type = Image.Type.Simple;
			image2.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
		}
		image2.raycastTarget = true;
		confirmDialog.BgImage = image2;
		VerticalLayoutGroup verticalLayoutGroup = gameObject2.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.spacing = 12f;
		verticalLayoutGroup.padding = new RectOffset(20, 20, 20, 16);
		verticalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		GameObject gameObject3 = new GameObject("Message", typeof(RectTransform));
		gameObject3.layer = 5;
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		Text text = gameObject3.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = 16;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = new Color(0.95f, 0.95f, 0.95f, 1f);
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		confirmDialog.MessageText = text;
		LayoutElement layoutElement = gameObject3.AddComponent<LayoutElement>();
		layoutElement.minHeight = 40f;
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject4 = new GameObject("ButtonRow", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject4.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject4.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = true;
		horizontalLayoutGroup.spacing = 16f;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		gameObject4.AddComponent<LayoutElement>().minHeight = 32f;
		LocalizationManager obj = PinModule.Instance?.LocalizationMgr;
		string label = obj.GetText("cancel_button");
		string label2 = obj.GetText("confirm_button");
		confirmDialog.CancelButton = CreateVanillaButton(gameObject4.transform, label, -1f, 40f);
		confirmDialog.ConfirmButton = CreateVanillaButton(gameObject4.transform, label2, -1f, 40f);
		gameObject.SetActive(value: false);
		DebugLogger.Log("Confirm Dialog created");
		return confirmDialog;
	}

	public static PinCountPanel CreatePinCountPanel(Transform parent, Font font)
	{
		DebugLogger.Log("Creating Pin Count Panel");
		GameObject gameObject = new GameObject("PinCountPanelRoot", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		PinCountPanel pinCountPanel = gameObject.AddComponent<PinCountPanel>();
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		GameObject gameObject2 = new GameObject("Backdrop", typeof(RectTransform));
		gameObject2.layer = 5;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform component2 = gameObject2.GetComponent<RectTransform>();
		component2.anchorMin = Vector2.zero;
		component2.anchorMax = Vector2.one;
		component2.offsetMin = Vector2.zero;
		component2.offsetMax = Vector2.zero;
		Image image = gameObject2.AddComponent<Image>();
		image.color = new Color(0f, 0f, 0f, 0.25f);
		image.raycastTarget = true;
		Button button = gameObject2.AddComponent<Button>();
		button.targetGraphic = image;
		button.transition = Selectable.Transition.None;
		pinCountPanel.BackdropButton = button;
		GameObject gameObject3 = new GameObject("Panel", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform component3 = gameObject3.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(0.5f, 0.5f);
		component3.anchorMax = new Vector2(0.5f, 0.5f);
		component3.pivot = new Vector2(0.5f, 1f);
		component3.sizeDelta = new Vector2(380f, 170f);
		pinCountPanel.PanelRect = component3;
		Image image2 = gameObject3.AddComponent<Image>();
		if (TryGetTrophiesPanelBackground(out var sprite, out var material))
		{
			image2.sprite = sprite;
			image2.material = material;
			image2.type = ((sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image2.color = Color.white;
		}
		else
		{
			Sprite backgroundSprite = GetBackgroundSprite();
			image2.sprite = backgroundSprite;
			image2.type = Image.Type.Simple;
			image2.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
		}
		image2.raycastTarget = true;
		VerticalLayoutGroup verticalLayoutGroup = gameObject3.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.spacing = 10f;
		verticalLayoutGroup.padding = new RectOffset(20, 20, 16, 10);
		GameObject gameObject4 = new GameObject("Title", typeof(RectTransform));
		gameObject4.layer = 5;
		gameObject4.transform.SetParent(gameObject3.transform, worldPositionStays: false);
		Text text = gameObject4.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = 18;
		text.resizeTextForBestFit = true;
		text.resizeTextMinSize = 12;
		text.resizeTextMaxSize = 18;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = ValheimOrange;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Truncate;
		LayoutElement layoutElement = gameObject4.AddComponent<LayoutElement>();
		layoutElement.minHeight = 28f;
		layoutElement.preferredHeight = 28f;
		layoutElement.flexibleWidth = 1f;
		pinCountPanel.TitleText = text;
		GameObject gameObject5 = new GameObject("CountRow", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject5.transform.SetParent(gameObject3.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject5.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		horizontalLayoutGroup.spacing = 12f;
		LayoutElement layoutElement2 = gameObject5.AddComponent<LayoutElement>();
		layoutElement2.minHeight = 34f;
		layoutElement2.preferredHeight = 34f;
		layoutElement2.flexibleWidth = 1f;
		GameObject gameObject6 = new GameObject("Slider", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject6.transform.SetParent(gameObject5.transform, worldPositionStays: false);
		LayoutElement layoutElement3 = gameObject6.AddComponent<LayoutElement>();
		layoutElement3.minHeight = 28f;
		layoutElement3.preferredHeight = 28f;
		layoutElement3.flexibleWidth = 1f;
		GameObject gameObject7 = new GameObject("Background", typeof(RectTransform));
		gameObject7.layer = 5;
		gameObject7.transform.SetParent(gameObject6.transform, worldPositionStays: false);
		RectTransform component4 = gameObject7.GetComponent<RectTransform>();
		component4.anchorMin = new Vector2(0f, 0.35f);
		component4.anchorMax = new Vector2(1f, 0.65f);
		component4.offsetMin = Vector2.zero;
		component4.offsetMax = Vector2.zero;
		Image image3 = gameObject7.AddComponent<Image>();
		image3.color = new Color(0.15f, 0.12f, 0.08f, 0.95f);
		image3.raycastTarget = true;
		GameObject gameObject8 = new GameObject("Fill Area", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject8.transform.SetParent(gameObject6.transform, worldPositionStays: false);
		RectTransform component5 = gameObject8.GetComponent<RectTransform>();
		component5.anchorMin = new Vector2(0f, 0.35f);
		component5.anchorMax = new Vector2(1f, 0.65f);
		component5.offsetMin = Vector2.zero;
		component5.offsetMax = Vector2.zero;
		GameObject gameObject9 = new GameObject("Fill", typeof(RectTransform));
		gameObject9.layer = 5;
		gameObject9.transform.SetParent(gameObject8.transform, worldPositionStays: false);
		RectTransform component6 = gameObject9.GetComponent<RectTransform>();
		component6.anchorMin = Vector2.zero;
		component6.anchorMax = new Vector2(0f, 1f);
		component6.offsetMin = Vector2.zero;
		component6.offsetMax = Vector2.zero;
		Image image4 = gameObject9.AddComponent<Image>();
		image4.color = new Color(1f, 0.631f, 0.239f, 0.85f);
		image4.raycastTarget = false;
		GameObject gameObject10 = new GameObject("Handle Slide Area", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject10.transform.SetParent(gameObject6.transform, worldPositionStays: false);
		RectTransform component7 = gameObject10.GetComponent<RectTransform>();
		component7.anchorMin = Vector2.zero;
		component7.anchorMax = Vector2.one;
		component7.offsetMin = new Vector2(12f, 0f);
		component7.offsetMax = new Vector2(-12f, 0f);
		GameObject gameObject11 = new GameObject("Handle", typeof(RectTransform));
		gameObject11.layer = 5;
		gameObject11.transform.SetParent(gameObject10.transform, worldPositionStays: false);
		RectTransform component8 = gameObject11.GetComponent<RectTransform>();
		component8.anchorMin = new Vector2(0f, 0f);
		component8.anchorMax = new Vector2(0f, 1f);
		component8.sizeDelta = new Vector2(24f, 0f);
		Image image5 = gameObject11.AddComponent<Image>();
		CacheVanillaButtonStyle();
		if (_vanillaBtnSprite != null)
		{
			image5.sprite = _vanillaBtnSprite;
			image5.material = _vanillaBtnMaterial;
			image5.type = ((_vanillaBtnSprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image5.color = Color.white;
		}
		else
		{
			image5.color = new Color(1f, 0.85f, 0.5f, 1f);
		}
		image5.raycastTarget = true;
		Slider slider = gameObject6.AddComponent<Slider>();
		slider.fillRect = component6;
		slider.handleRect = component8;
		slider.targetGraphic = image5;
		if (_vanillaBtnSprite != null)
		{
			slider.colors = _vanillaBtnColors;
			slider.transition = _vanillaBtnTransition;
			if (_vanillaBtnTransition == Selectable.Transition.SpriteSwap)
			{
				slider.spriteState = _vanillaBtnSpriteState;
			}
		}
		slider.direction = Slider.Direction.LeftToRight;
		slider.minValue = 1f;
		slider.maxValue = 20f;
		slider.wholeNumbers = true;
		slider.value = 1f;
		pinCountPanel.CountSlider = slider;
		GameObject gameObject12 = new GameObject("CountInput", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject12.transform.SetParent(gameObject5.transform, worldPositionStays: false);
		Image image6 = gameObject12.AddComponent<Image>();
		if (TryGetVanillaInputFieldStyle(out var sprite2, out var material2, out var color, out var source))
		{
			image6.sprite = sprite2;
			image6.material = material2;
			image6.type = ((sprite2.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image6.color = color;
		}
		else
		{
			image6.color = new Color(0.15f, 0.12f, 0.08f, 0.9f);
		}
		InputField inputField = gameObject12.AddComponent<InputField>();
		inputField.contentType = InputField.ContentType.IntegerNumber;
		inputField.characterLimit = 2;
		inputField.targetGraphic = image6;
		if (source != null)
		{
			inputField.transition = source.transition;
			inputField.colors = source.colors;
			inputField.spriteState = source.spriteState;
		}
		GameObject gameObject13 = new GameObject("Text", typeof(RectTransform));
		gameObject13.layer = 5;
		gameObject13.transform.SetParent(gameObject12.transform, worldPositionStays: false);
		Text text2 = gameObject13.AddComponent<Text>();
		text2.font = font;
		text2.fontSize = 18;
		text2.alignment = TextAnchor.MiddleCenter;
		text2.color = new Color(0.95f, 0.95f, 0.95f, 1f);
		text2.supportRichText = false;
		RectTransform component9 = gameObject13.GetComponent<RectTransform>();
		component9.anchorMin = Vector2.zero;
		component9.anchorMax = Vector2.one;
		component9.offsetMin = new Vector2(4f, 2f);
		component9.offsetMax = new Vector2(-4f, -2f);
		inputField.textComponent = text2;
		pinCountPanel.CountInput = inputField;
		LayoutElement layoutElement4 = gameObject12.AddComponent<LayoutElement>();
		layoutElement4.minWidth = 60f;
		layoutElement4.preferredWidth = 60f;
		layoutElement4.minHeight = 32f;
		layoutElement4.preferredHeight = 32f;
		layoutElement4.flexibleWidth = 0f;
		GameObject gameObject14 = new GameObject("ButtonRow", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject14.transform.SetParent(gameObject3.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup2 = gameObject14.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup2.childControlHeight = true;
		horizontalLayoutGroup2.childControlWidth = true;
		horizontalLayoutGroup2.childForceExpandHeight = false;
		horizontalLayoutGroup2.childForceExpandWidth = true;
		horizontalLayoutGroup2.spacing = 16f;
		horizontalLayoutGroup2.childAlignment = TextAnchor.MiddleCenter;
		gameObject14.AddComponent<LayoutElement>().minHeight = 62f;
		LocalizationManager obj = PinModule.Instance?.LocalizationMgr;
		string label = obj.GetText("cancel_button");
		string label2 = obj.GetText("confirm_button");
		string label3 = obj.GetText("pin_count_remove");
		pinCountPanel.RemoveButton = CreateVanillaButton(gameObject14.transform, label3, -1f, 36f);
		pinCountPanel.CancelButton = CreateVanillaButton(gameObject14.transform, label, -1f, 36f);
		pinCountPanel.ConfirmButton = CreateVanillaButton(gameObject14.transform, label2, -1f, 36f);
		Button[] array = new Button[3] { pinCountPanel.RemoveButton, pinCountPanel.CancelButton, pinCountPanel.ConfirmButton };
		for (int i = 0; i < array.Length; i++)
		{
			Text componentInChildren = array[i].GetComponentInChildren<Text>();
			if (!(componentInChildren == null))
			{
				componentInChildren.resizeTextForBestFit = true;
				componentInChildren.resizeTextMinSize = 10;
				componentInChildren.resizeTextMaxSize = componentInChildren.fontSize;
			}
		}
		gameObject.SetActive(value: false);
		DebugLogger.Log("Pin Count Panel created");
		return pinCountPanel;
	}

	public static GatheringListUI CreateGatheringListPanel(Transform parent, Font font, string title)
	{
		GameObject gameObject = new GameObject("GatheringListPanel", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		GatheringListUI gatheringListUI = gameObject.AddComponent<GatheringListUI>();
		gatheringListUI.PanelRect = gameObject.GetComponent<RectTransform>();
		Image image = gameObject.AddComponent<Image>();
		Sprite sprite = (image.sprite = GetBackgroundSprite());
		if (sprite != null && sprite.border != Vector4.zero)
		{
			image.type = Image.Type.Sliced;
		}
		else
		{
			image.type = Image.Type.Simple;
		}
		float a = ((PinModule.BackgroundOpacity != null) ? PinModule.BackgroundOpacity.Value : 0.45f);
		image.color = new Color(0f, 0f, 0f, a);
		image.raycastTarget = false;
		gatheringListUI.BgImage = image;
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.spacing = 4f;
		verticalLayoutGroup.padding = new RectOffset(14, 8, 8, 8);
		ContentSizeFitter contentSizeFitter = gameObject.AddComponent<ContentSizeFitter>();
		contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		GameObject gameObject2 = new GameObject("Header", typeof(RectTransform));
		gameObject2.layer = 5;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject2.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		int fontSize = ((PinModule.GatheringListFontSizeTitle != null) ? PinModule.GatheringListFontSizeTitle.Value : 15);
		text.fontSize = fontSize;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = PinModule.ColorHeader?.Value ?? ValheimOrange;
		text.text = title;
		LayoutElement layoutElement = gameObject2.AddComponent<LayoutElement>();
		layoutElement.minHeight = 24f;
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject3 = new GameObject("Divider", typeof(RectTransform));
		gameObject3.layer = 5;
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image2 = gameObject3.AddComponent<Image>();
		image2.sprite = GetBackgroundSprite();
		if (sprite != null && sprite.border != Vector4.zero)
		{
			image2.type = Image.Type.Sliced;
		}
		else
		{
			image2.type = Image.Type.Simple;
		}
		image2.color = DividerColor;
		image2.raycastTarget = false;
		LayoutElement layoutElement2 = gameObject3.AddComponent<LayoutElement>();
		layoutElement2.minHeight = 2f;
		layoutElement2.preferredHeight = 2f;
		layoutElement2.flexibleWidth = 1f;
		GameObject gameObject4 = new GameObject("ItemList", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
		GridLayoutGroup gridLayoutGroup = gameObject4.AddComponent<GridLayoutGroup>();
		gridLayoutGroup.cellSize = new Vector2(58f, GatheringCellHeight());
		gridLayoutGroup.spacing = new Vector2(4f, 3f);
		gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		gridLayoutGroup.constraintCount = 4;
		gridLayoutGroup.childAlignment = TextAnchor.UpperCenter;
		gameObject4.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		gatheringListUI.ItemListRoot = gameObject4.transform;
		GameObject gameObject5 = new GameObject("HintText", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject5.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text2 = gameObject5.AddComponent<Text>();
		text2.raycastTarget = false;
		text2.font = font;
		text2.fontSize = 20;
		text2.alignment = TextAnchor.MiddleCenter;
		text2.color = new Color(0.7f, 0.7f, 0.7f, 0.7f);
		text2.text = "";
		gatheringListUI.HintText = text2;
		LayoutElement layoutElement3 = gameObject5.AddComponent<LayoutElement>();
		layoutElement3.minHeight = 22f;
		layoutElement3.flexibleWidth = 1f;
		DebugLogger.Verbose("Created gathering list panel");
		return gatheringListUI;
	}

	public static float GatheringCellHeight()
	{
		int num = ((PinModule.GatheringListFontSizeMaterials != null) ? PinModule.GatheringListFontSizeMaterials.Value : 15);
		return 65f + (float)Mathf.Max(0, Mathf.CeilToInt((float)(num - 15) * 1.25f));
	}

	public static GatheringItemUI CreateGatheringItemSlot(Transform parent, Font font)
	{
		GameObject gameObject = new GameObject("GatherItem", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		GatheringItemUI gatheringItemUI = gameObject.AddComponent<GatheringItemUI>();
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = false;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.childForceExpandWidth = false;
		verticalLayoutGroup.childAlignment = TextAnchor.UpperCenter;
		verticalLayoutGroup.spacing = 1f;
		verticalLayoutGroup.padding = new RectOffset(0, 0, 1, 0);
		GameObject gameObject2 = new GameObject("Icon", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gatheringItemUI.Icon = gameObject2.AddComponent<Image>();
		gatheringItemUI.Icon.raycastTarget = false;
		gatheringItemUI.Icon.preserveAspect = true;
		LayoutElement layoutElement = gameObject2.AddComponent<LayoutElement>();
		layoutElement.minWidth = 45f;
		layoutElement.minHeight = 45f;
		layoutElement.preferredWidth = 45f;
		layoutElement.preferredHeight = 45f;
		GameObject gameObject3 = new GameObject("Amount", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gatheringItemUI.AmountText = gameObject3.AddComponent<Text>();
		gatheringItemUI.AmountText.raycastTarget = false;
		gatheringItemUI.AmountText.font = font;
		int fontSize = ((PinModule.GatheringListFontSizeMaterials != null) ? PinModule.GatheringListFontSizeMaterials.Value : 15);
		gatheringItemUI.AmountText.fontSize = fontSize;
		gatheringItemUI.AmountText.alignment = TextAnchor.MiddleCenter;
		gatheringItemUI.AmountText.horizontalOverflow = HorizontalWrapMode.Overflow;
		gatheringItemUI.AmountText.verticalOverflow = VerticalWrapMode.Overflow;
		gameObject3.AddComponent<LayoutElement>().minHeight = 16f;
		return gatheringItemUI;
	}

	public static PinSlotUI CreatePinSlot(Transform parent, Font font)
	{
		GameObject gameObject = new GameObject("PinSlot", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		PinSlotUI pinSlotUI = gameObject.AddComponent<PinSlotUI>();
		pinSlotUI.Rect = gameObject.GetComponent<RectTransform>();
		Image image = gameObject.AddComponent<Image>();
		Sprite sprite = (image.sprite = GetBackgroundSprite());
		if (sprite != null && sprite.border != Vector4.zero)
		{
			image.type = Image.Type.Sliced;
		}
		else
		{
			image.type = Image.Type.Simple;
		}
		float a = ((PinModule.BackgroundOpacity != null) ? PinModule.BackgroundOpacity.Value : 0.45f);
		image.color = new Color(0f, 0f, 0f, a);
		image.raycastTarget = false;
		GameObject gameObject2 = new GameObject("AccentBar", typeof(RectTransform));
		gameObject2.layer = 5;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image2 = gameObject2.AddComponent<Image>();
		image2.raycastTarget = false;
		image2.color = new Color(0.9f, 0.25f, 0.25f, 0.5f);
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 0f);
		component.anchorMax = new Vector2(0f, 1f);
		component.pivot = new Vector2(0f, 0.5f);
		component.sizeDelta = new Vector2(4f, 0f);
		component.anchoredPosition = Vector2.zero;
		gameObject2.AddComponent<LayoutElement>().ignoreLayout = true;
		pinSlotUI.AccentBar = image2;
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.spacing = 5f;
		verticalLayoutGroup.padding = new RectOffset(14, 8, 8, 8);
		ContentSizeFitter contentSizeFitter = gameObject.AddComponent<ContentSizeFitter>();
		contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		GameObject gameObject3 = new GameObject("HeaderRow", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject3.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.spacing = 8f;
		LayoutElement layoutElement = gameObject3.AddComponent<LayoutElement>();
		layoutElement.minHeight = 30f;
		layoutElement.flexibleHeight = 0f;
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject4 = new GameObject("Icon", typeof(RectTransform));
		gameObject4.layer = 5;
		gameObject4.transform.SetParent(gameObject3.transform, worldPositionStays: false);
		Image image3 = gameObject4.AddComponent<Image>();
		image3.raycastTarget = false;
		image3.preserveAspect = true;
		pinSlotUI.IconImage = image3;
		LayoutElement layoutElement2 = gameObject4.AddComponent<LayoutElement>();
		int num = PinModule.HudRecipeIconSize?.Value ?? 28;
		layoutElement2.minWidth = num;
		layoutElement2.minHeight = num;
		layoutElement2.preferredWidth = num;
		layoutElement2.preferredHeight = num;
		layoutElement2.flexibleWidth = 0f;
		int size = PinModule.HudGroupIconSize?.Value ?? 28;
		var (gameObject5, groupCountText) = CreateGroupIconWidget(gameObject3.transform, font, size);
		gameObject5.SetActive(value: false);
		pinSlotUI.GroupIconContainer = gameObject5.transform;
		pinSlotUI.GroupCountText = groupCountText;
		GameObject gameObject6 = new GameObject("Title", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject6.transform.SetParent(gameObject3.transform, worldPositionStays: false);
		Text text = gameObject6.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = 18;
		text.alignment = TextAnchor.MiddleLeft;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.color = ValheimOrange;
		pinSlotUI.HeaderText = text;
		LayoutElement layoutElement3 = gameObject6.AddComponent<LayoutElement>();
		layoutElement3.minHeight = 24f;
		layoutElement3.flexibleWidth = 1f;
		pinSlotUI.Badge = CreateStationBadge(gameObject3.transform, font, num, PinModule.FontSizeRecipeName?.Value ?? 16, fillWidth: false);
		GameObject gameObject7 = new GameObject("Divider", typeof(RectTransform));
		gameObject7.layer = 5;
		gameObject7.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image4 = gameObject7.AddComponent<Image>();
		image4.sprite = GetBackgroundSprite();
		if (sprite != null && sprite.border != Vector4.zero)
		{
			image4.type = Image.Type.Sliced;
		}
		else
		{
			image4.type = Image.Type.Simple;
		}
		image4.color = DividerColor;
		image4.raycastTarget = false;
		LayoutElement layoutElement4 = gameObject7.AddComponent<LayoutElement>();
		layoutElement4.minHeight = 2f;
		layoutElement4.preferredHeight = 2f;
		layoutElement4.flexibleWidth = 1f;
		GameObject gameObject8 = new GameObject("ResourceList", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject8.transform.SetParent(gameObject.transform, worldPositionStays: false);
		VerticalLayoutGroup verticalLayoutGroup2 = gameObject8.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup2.childControlHeight = true;
		verticalLayoutGroup2.childControlWidth = true;
		verticalLayoutGroup2.childForceExpandHeight = false;
		verticalLayoutGroup2.spacing = 3f;
		gameObject8.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		pinSlotUI.ResourceListRoot = gameObject8.transform;
		GameObject gameObject9 = new GameObject("CompactResourceList", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject9.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject9.SetActive(value: false);
		GridLayoutGroup gridLayoutGroup = gameObject9.AddComponent<GridLayoutGroup>();
		gridLayoutGroup.cellSize = new Vector2(58f, GatheringCellHeight());
		gridLayoutGroup.spacing = new Vector2(4f, 3f);
		gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		gridLayoutGroup.constraintCount = 4;
		gridLayoutGroup.childAlignment = TextAnchor.UpperCenter;
		gameObject9.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		pinSlotUI.CompactResourceRoot = gameObject9.transform;
		DebugLogger.Verbose("Created pin slot UI");
		return pinSlotUI;
	}

	public static (GameObject root, Text countText) CreateGroupIconWidget(Transform parent, Font font, int size = 28)
	{
		GameObject gameObject = new GameObject("GroupIconWidget", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minWidth = size;
		layoutElement.minHeight = size;
		layoutElement.preferredWidth = size;
		layoutElement.preferredHeight = size;
		layoutElement.flexibleWidth = 0f;
		Sprite backgroundSprite = GetBackgroundSprite();
		bool flag = backgroundSprite != null && backgroundSprite.border != Vector4.zero;
		GameObject gameObject2 = new GameObject("BackCard", typeof(RectTransform));
		gameObject2.layer = 5;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image = gameObject2.AddComponent<Image>();
		image.sprite = backgroundSprite;
		image.type = (flag ? Image.Type.Sliced : Image.Type.Simple);
		image.color = new Color(0.65f, 0.52f, 0.34f, 0.92f);
		image.raycastTarget = false;
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(1f, -2f);
		component.offsetMax = new Vector2(3f, -1f);
		component.localRotation = Quaternion.Euler(0f, 0f, -10f);
		GameObject gameObject3 = new GameObject("FrontCard", typeof(RectTransform));
		gameObject3.layer = 5;
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image2 = gameObject3.AddComponent<Image>();
		image2.sprite = backgroundSprite;
		image2.type = (flag ? Image.Type.Sliced : Image.Type.Simple);
		image2.color = new Color(0.92f, 0.82f, 0.62f, 0.97f);
		image2.raycastTarget = false;
		RectTransform component2 = gameObject3.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0.05f, 0.07f);
		component2.anchorMax = new Vector2(0.93f, 0.95f);
		component2.offsetMin = Vector2.zero;
		component2.offsetMax = Vector2.zero;
		GameObject gameObject4 = new GameObject("GroupCount", typeof(RectTransform));
		gameObject4.layer = 5;
		gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject4.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = PinModule.GroupIconFontSize?.Value ?? 16;
		text.fontStyle = FontStyle.Bold;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = new Color(0.22f, 0.13f, 0.04f, 1f);
		text.text = "?";
		RectTransform component3 = gameObject4.GetComponent<RectTransform>();
		component3.anchorMin = Vector2.zero;
		component3.anchorMax = Vector2.one;
		component3.offsetMin = Vector2.zero;
		component3.offsetMax = Vector2.zero;
		return (root: gameObject, countText: text);
	}

	public static StationBadgeUI CreateStationBadge(Transform parent, Font font, int iconSize, int fontSize, bool fillWidth)
	{
		GameObject gameObject = new GameObject("StationBadge", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		StationBadgeUI stationBadgeUI = gameObject.AddComponent<StationBadgeUI>();
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleRight;
		horizontalLayoutGroup.spacing = 2f;
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.flexibleWidth = (fillWidth ? 1 : 0);
		layoutElement.flexibleHeight = 1f;
		GameObject gameObject2 = new GameObject("Icon", typeof(RectTransform));
		gameObject2.layer = 5;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image = gameObject2.AddComponent<Image>();
		image.raycastTarget = false;
		image.preserveAspect = true;
		gameObject2.GetComponent<RectTransform>().sizeDelta = new Vector2(iconSize, iconSize);
		LayoutElement layoutElement2 = gameObject2.AddComponent<LayoutElement>();
		layoutElement2.minWidth = iconSize;
		layoutElement2.minHeight = iconSize;
		layoutElement2.preferredWidth = iconSize;
		layoutElement2.preferredHeight = iconSize;
		layoutElement2.flexibleWidth = 0f;
		stationBadgeUI.Icon = image;
		stationBadgeUI.IconSize = iconSize;
		GameObject gameObject3 = new GameObject("Level", typeof(RectTransform));
		gameObject3.layer = 5;
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject3.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = fontSize;
		text.alignment = TextAnchor.MiddleLeft;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		stationBadgeUI.LevelText = text;
		gameObject.SetActive(value: false);
		return stationBadgeUI;
	}

	public static ResourceSlotUI CreateResourceSlot(Transform parent, Font font)
	{
		GameObject gameObject = new GameObject("ResSlot", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		ResourceSlotUI resourceSlotUI = gameObject.AddComponent<ResourceSlotUI>();
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.spacing = 6f;
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = 22f;
		layoutElement.flexibleHeight = 0f;
		GameObject gameObject2 = new GameObject("Icon", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		resourceSlotUI.ResIcon = gameObject2.AddComponent<Image>();
		resourceSlotUI.ResIcon.raycastTarget = false;
		resourceSlotUI.ResIcon.preserveAspect = true;
		LayoutElement layoutElement2 = gameObject2.AddComponent<LayoutElement>();
		int num = PinModule.HudMaterialIconSize?.Value ?? 20;
		layoutElement2.minWidth = num;
		layoutElement2.minHeight = num;
		layoutElement2.preferredWidth = num;
		layoutElement2.preferredHeight = num;
		layoutElement2.flexibleWidth = 0f;
		GameObject gameObject3 = new GameObject("Name", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		resourceSlotUI.ResName = gameObject3.AddComponent<Text>();
		resourceSlotUI.ResName.raycastTarget = false;
		resourceSlotUI.ResName.font = font;
		resourceSlotUI.ResName.fontSize = 15;
		resourceSlotUI.ResName.alignment = TextAnchor.MiddleLeft;
		resourceSlotUI.ResName.horizontalOverflow = HorizontalWrapMode.Wrap;
		resourceSlotUI.ResName.color = new Color(0.9f, 0.9f, 0.9f, 1f);
		gameObject3.AddComponent<LayoutElement>().flexibleWidth = 1f;
		GameObject gameObject4 = new GameObject("Amount", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
		resourceSlotUI.ResAmount = gameObject4.AddComponent<Text>();
		resourceSlotUI.ResAmount.raycastTarget = false;
		resourceSlotUI.ResAmount.font = font;
		resourceSlotUI.ResAmount.fontSize = 15;
		resourceSlotUI.ResAmount.alignment = TextAnchor.MiddleRight;
		gameObject4.AddComponent<LayoutElement>().minWidth = 40f;
		DebugLogger.Verbose("Created resource slot UI");
		return resourceSlotUI;
	}

	public static GameObject CreatePaginationContainer(Transform parent)
	{
		GameObject gameObject = new GameObject("PaginationDots", typeof(RectTransform));
		gameObject.layer = 5;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = false;
		horizontalLayoutGroup.childControlWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.spacing = PinModule.PaginationDotSpacing.Value;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		ContentSizeFitter contentSizeFitter = gameObject.AddComponent<ContentSizeFitter>();
		contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		return gameObject;
	}

	public static Image CreatePageDot(Transform parent)
	{
		GameObject gameObject = new GameObject("PageDot", typeof(RectTransform));
		gameObject.layer = 5;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Image image = gameObject.AddComponent<Image>();
		image.type = Image.Type.Simple;
		image.raycastTarget = false;
		int value = PinModule.PaginationDotSize.Value;
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.sizeDelta = new Vector2(value, value);
		component.localRotation = Quaternion.Euler(0f, 0f, 45f);
		return image;
	}

	public static Button CreateMyPinsButton(Transform parent, Font font)
	{
		DebugLogger.Log("Creating My Pins button");
		int num = PinModule.MyPinsButtonSize?.Value ?? 50;
		Sprite sprite = LoadPinIconSprite();
		Vector2 sizeDelta = ((sprite != null) ? new Vector2(num, num) : new Vector2(120f, num));
		string label = ((sprite != null) ? string.Empty : (PinModule.Instance?.LocalizationMgr.GetText("mypins_button")));
		Button button = CreateVanillaButton(parent, label, (int)sizeDelta.x, (int)sizeDelta.y);
		button.gameObject.name = "MyPinsButton";
		LayoutElement component = button.GetComponent<LayoutElement>();
		component.flexibleWidth = 0f;
		component.preferredWidth = sizeDelta.x;
		button.GetComponent<RectTransform>().sizeDelta = sizeDelta;
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (sprite != null)
		{
			if (componentInChildren != null)
			{
				componentInChildren.gameObject.SetActive(value: false);
			}
			GameObject gameObject = new GameObject("PinIcon", typeof(RectTransform));
			gameObject.layer = 5;
			gameObject.transform.SetParent(button.transform, worldPositionStays: false);
			RectTransform component2 = gameObject.GetComponent<RectTransform>();
			float num2 = 6f;
			component2.anchorMin = Vector2.zero;
			component2.anchorMax = Vector2.one;
			component2.offsetMin = new Vector2(num2, num2);
			component2.offsetMax = new Vector2(0f - num2, 0f - num2);
			Image image = gameObject.AddComponent<Image>();
			image.sprite = sprite;
			image.preserveAspect = true;
			Color color = PinModule.ButtonTextColor?.Value ?? ((_vanillaBtnTextColor != default(Color)) ? _vanillaBtnTextColor : Color.white);
			image.color = color;
			image.raycastTarget = false;
			DebugLogger.Log("My Pins button: icon mode");
		}
		else
		{
			if (componentInChildren != null)
			{
				componentInChildren.fontSize = 16;
			}
			DebugLogger.Log("My Pins button: text fallback mode");
		}
		TMP_FontAsset tMP_FontAsset = null;
		float num3 = 16f;
		Color color2 = Color.white;
		UITooltip[] array = Resources.FindObjectsOfTypeAll<UITooltip>();
		foreach (UITooltip uITooltip in array)
		{
			if (!(uITooltip == null) && !(uITooltip.m_tooltipPrefab == null) && !(uITooltip.m_tooltipPrefab.name != "Tooltip"))
			{
				TMP_Text componentInChildren2 = uITooltip.m_tooltipPrefab.GetComponentInChildren<TMP_Text>(includeInactive: true);
				if (!(componentInChildren2 == null) && !(componentInChildren2.font == null))
				{
					tMP_FontAsset = componentInChildren2.font;
					num3 = componentInChildren2.fontSize;
					color2 = componentInChildren2.color;
					DebugLogger.Log($"My Pins button: hover label font '{tMP_FontAsset.name}' size {num3}");
					break;
				}
			}
		}
		GameObject gameObject2 = new GameObject("MyPinsHoverLabel", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(button.transform, worldPositionStays: false);
		gameObject2.SetActive(value: false);
		RectTransform component3 = gameObject2.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(0f, 1f);
		component3.anchorMax = new Vector2(0f, 1f);
		component3.pivot = new Vector2(0f, 0f);
		component3.anchoredPosition = new Vector2(0f, 4f);
		component3.sizeDelta = new Vector2(200f, 22f);
		string text = PinModule.Instance?.LocalizationMgr.GetText("mypins_title");
		if (tMP_FontAsset != null)
		{
			TextMeshProUGUI textMeshProUGUI = gameObject2.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.font = tMP_FontAsset;
			textMeshProUGUI.fontSize = num3;
			textMeshProUGUI.color = color2;
			textMeshProUGUI.alignment = TextAlignmentOptions.MidlineLeft;
			textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
			textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
			textMeshProUGUI.parseCtrlCharacters = false;
			textMeshProUGUI.text = text;
		}
		else
		{
			Text text2 = gameObject2.AddComponent<Text>();
			text2.raycastTarget = false;
			text2.alignment = TextAnchor.MiddleLeft;
			text2.horizontalOverflow = HorizontalWrapMode.Overflow;
			text2.verticalOverflow = VerticalWrapMode.Overflow;
			text2.color = Color.white;
			text2.text = text;
			text2.font = UIManager.GetGameFont();
			text2.fontSize = ((_vanillaBtnFont != null) ? _vanillaBtnFontSize : 16);
			text2.fontStyle = ((!(_vanillaBtnFont != null)) ? FontStyle.Bold : _vanillaBtnFontStyle);
			Outline outline = gameObject2.AddComponent<Outline>();
			outline.effectColor = Color.black;
			outline.effectDistance = new Vector2(1f, -1f);
			DebugLogger.Log("My Pins button: no vanilla tooltip font found, hover label uses the mod's button font");
		}
		button.gameObject.AddComponent<HoverLabel>().Label = gameObject2;
		DebugLogger.Log("My Pins button: hover label '" + text + "'");
		DebugLogger.Log("My Pins button created");
		return button;
	}

	public static MyPinsPanelUI CreateMyPinsPanel(Transform parent, Font font)
	{
		DebugLogger.Log("Creating My Pins panel");
		GameObject gameObject = new GameObject("MyPinsPanel", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		MyPinsPanelUI panel = gameObject.AddComponent<MyPinsPanelUI>();
		panel.PanelRect = gameObject.GetComponent<RectTransform>();
		float x = PinModule.MyPinsPanelWidth?.Value ?? 340f;
		float y = PinModule.MyPinsPanelHeight?.Value ?? 450f;
		panel.PanelRect.sizeDelta = new Vector2(x, y);
		Image image = gameObject.AddComponent<Image>();
		if (TryGetTrophiesPanelBackground(out var sprite, out var material))
		{
			image.sprite = sprite;
			image.material = material;
			image.type = ((sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			image.color = Color.white;
			DebugLogger.Log("My Pins panel: Using trophies panel background");
		}
		else
		{
			Sprite sprite2 = (image.sprite = GetBackgroundSprite());
			if (sprite2 != null && sprite2.border != Vector4.zero)
			{
				image.type = Image.Type.Sliced;
			}
			else
			{
				image.type = Image.Type.Simple;
			}
			image.color = new Color(0f, 0f, 0f, 0.85f);
			DebugLogger.Warning("My Pins panel: Using fallback background");
		}
		image.raycastTarget = true;
		panel.BgImage = image;
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.spacing = 6f;
		verticalLayoutGroup.padding = new RectOffset(14, 14, 12, 12);
		GameObject gameObject2 = new GameObject("Title", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject2.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = 28;
		text.fontStyle = FontStyle.Bold;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = new Color(1f, 0.718f, 0.357f, 1f);
		string text2 = PinModule.Instance?.LocalizationMgr.GetText("mypins_title");
		text.text = text2;
		Outline outline = gameObject2.AddComponent<Outline>();
		outline.effectColor = Color.black;
		outline.effectDistance = new Vector2(2f, -2f);
		LayoutElement layoutElement = gameObject2.AddComponent<LayoutElement>();
		layoutElement.minHeight = 36f;
		layoutElement.flexibleWidth = 1f;
		GameObject gameObject3 = new GameObject("TopButtonRow", typeof(RectTransform));
		gameObject3.layer = 5;
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject3.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 6f;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		LayoutElement layoutElement2 = gameObject3.AddComponent<LayoutElement>();
		layoutElement2.minHeight = 47f;
		layoutElement2.preferredHeight = 47f;
		layoutElement2.flexibleHeight = 0f;
		layoutElement2.flexibleWidth = 1f;
		Button button = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("group_button"), parent: gameObject3.transform, minWidth: -1f, minHeight: 47f);
		button.gameObject.name = "GroupButton";
		panel.GroupButton = button;
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.fontSize = 20;
		}
		LayoutElement component = button.GetComponent<LayoutElement>();
		if (component != null)
		{
			component.minHeight = 47f;
			component.preferredHeight = 47f;
			component.flexibleHeight = 0f;
		}
		Button button2 = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("clear_button"), parent: gameObject3.transform, minWidth: -1f, minHeight: 47f);
		button2.gameObject.name = "ClearButton";
		panel.ClearButton = button2;
		Text componentInChildren2 = button2.GetComponentInChildren<Text>();
		if (componentInChildren2 != null)
		{
			componentInChildren2.fontSize = 20;
		}
		LayoutElement component2 = button2.GetComponent<LayoutElement>();
		if (component2 != null)
		{
			component2.minHeight = 47f;
			component2.preferredHeight = 47f;
			component2.flexibleHeight = 0f;
		}
		GameObject gameObject4 = new GameObject("ScrollView", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image image2 = gameObject4.AddComponent<Image>();
		image2.color = new Color(0f, 0f, 0f, 0.35f);
		image2.raycastTarget = true;
		ScrollRect scrollRect = gameObject4.AddComponent<ScrollRect>();
		scrollRect.horizontal = false;
		scrollRect.vertical = true;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.scrollSensitivity = 200f;
		LayoutElement layoutElement3 = gameObject4.AddComponent<LayoutElement>();
		layoutElement3.flexibleHeight = 1f;
		layoutElement3.flexibleWidth = 1f;
		float num = 10f;
		GameObject gameObject5 = new GameObject("Scrollbar", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject5.transform.SetParent(gameObject4.transform, worldPositionStays: false);
		RectTransform component3 = gameObject5.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(1f, 0f);
		component3.anchorMax = new Vector2(1f, 1f);
		component3.pivot = new Vector2(1f, 0.5f);
		component3.sizeDelta = new Vector2(num, 0f);
		component3.anchoredPosition = Vector2.zero;
		gameObject5.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
		GameObject gameObject6 = new GameObject("HandleArea", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject6.transform.SetParent(gameObject5.transform, worldPositionStays: false);
		RectTransform component4 = gameObject6.GetComponent<RectTransform>();
		component4.anchorMin = Vector2.zero;
		component4.anchorMax = Vector2.one;
		component4.offsetMin = Vector2.zero;
		component4.offsetMax = Vector2.zero;
		GameObject gameObject7 = new GameObject("Handle", typeof(RectTransform));
		gameObject7.layer = 5;
		gameObject7.transform.SetParent(gameObject6.transform, worldPositionStays: false);
		RectTransform component5 = gameObject7.GetComponent<RectTransform>();
		component5.anchorMin = Vector2.zero;
		component5.anchorMax = new Vector2(1f, 0.3f);
		component5.offsetMin = Vector2.zero;
		component5.offsetMax = Vector2.zero;
		Image image3 = gameObject7.AddComponent<Image>();
		image3.color = Color.white;
		Scrollbar scrollbar = gameObject5.AddComponent<Scrollbar>();
		scrollbar.handleRect = component5;
		scrollbar.targetGraphic = image3;
		scrollbar.direction = Scrollbar.Direction.BottomToTop;
		scrollbar.transition = Selectable.Transition.ColorTint;
		ColorBlock colors = scrollbar.colors;
		colors.normalColor = new Color(0.89f, 0.62f, 0.33f, 1f);
		colors.highlightedColor = new Color(0.96f, 0.76f, 0.08f, 1f);
		colors.pressedColor = new Color(0.75f, 0.58f, 0.05f, 1f);
		colors.selectedColor = new Color(0.89f, 0.62f, 0.33f, 1f);
		colors.disabledColor = new Color(0.89f, 0.62f, 0.33f, 0.5f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.1f;
		scrollbar.colors = colors;
		scrollRect.verticalScrollbar = scrollbar;
		scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		GameObject gameObject8 = new GameObject("Viewport", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject8.transform.SetParent(gameObject4.transform, worldPositionStays: false);
		RectTransform component6 = gameObject8.GetComponent<RectTransform>();
		component6.anchorMin = Vector2.zero;
		component6.anchorMax = Vector2.one;
		component6.offsetMin = Vector2.zero;
		component6.offsetMax = Vector2.zero;
		gameObject8.AddComponent<RectMask2D>();
		scrollRect.viewport = component6;
		ScrollbarViewportFitter scrollbarViewportFitter = gameObject4.AddComponent<ScrollbarViewportFitter>();
		scrollbarViewportFitter.VerticalScrollbar = scrollbar;
		scrollbarViewportFitter.Viewport = component6;
		scrollbarViewportFitter.ScrollbarWidth = num;
		GameObject gameObject9 = new GameObject("Content", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject9.transform.SetParent(gameObject8.transform, worldPositionStays: false);
		RectTransform component7 = gameObject9.GetComponent<RectTransform>();
		component7.anchorMin = new Vector2(0f, 1f);
		component7.anchorMax = new Vector2(1f, 1f);
		component7.pivot = new Vector2(0.5f, 1f);
		component7.offsetMin = new Vector2(0f, 0f);
		component7.offsetMax = new Vector2(0f, 0f);
		VerticalLayoutGroup verticalLayoutGroup2 = gameObject9.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup2.childControlHeight = true;
		verticalLayoutGroup2.childControlWidth = true;
		verticalLayoutGroup2.childForceExpandHeight = false;
		verticalLayoutGroup2.spacing = 4f;
		gameObject9.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		scrollRect.content = component7;
		panel.PinListRoot = gameObject9.transform;
		GameObject gameObject10 = new GameObject("EmptyText", typeof(RectTransform));
		gameObject10.layer = 5;
		gameObject10.transform.SetParent(gameObject9.transform, worldPositionStays: false);
		Text text3 = gameObject10.AddComponent<Text>();
		text3.raycastTarget = false;
		text3.font = font;
		text3.fontSize = 16;
		text3.alignment = TextAnchor.MiddleCenter;
		text3.color = new Color(0.7f, 0.7f, 0.7f, 0.6f);
		string text4 = PinModule.Instance?.LocalizationMgr.GetText("mypins_empty");
		text3.text = text4;
		panel.EmptyText = text3;
		LayoutElement layoutElement4 = gameObject10.AddComponent<LayoutElement>();
		layoutElement4.minHeight = 40f;
		layoutElement4.flexibleWidth = 1f;
		GameObject gameObject11 = new GameObject("ConfirmRowContainer", typeof(RectTransform));
		gameObject11.layer = 5;
		gameObject11.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup2 = gameObject11.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup2.childControlHeight = true;
		horizontalLayoutGroup2.childControlWidth = true;
		horizontalLayoutGroup2.childForceExpandWidth = true;
		horizontalLayoutGroup2.childForceExpandHeight = false;
		horizontalLayoutGroup2.spacing = 6f;
		LayoutElement layoutElement5 = gameObject11.AddComponent<LayoutElement>();
		layoutElement5.minHeight = 47f;
		layoutElement5.preferredHeight = 47f;
		layoutElement5.flexibleHeight = 0f;
		layoutElement5.flexibleWidth = 1f;
		Button button3 = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("group_cancel"), parent: gameObject11.transform, minWidth: -1f, minHeight: 47f);
		button3.gameObject.name = "CancelButton";
		panel.CancelButton = button3;
		Text componentInChildren3 = button3.GetComponentInChildren<Text>();
		if (componentInChildren3 != null)
		{
			componentInChildren3.fontSize = 20;
		}
		LayoutElement component8 = button3.GetComponent<LayoutElement>();
		if (component8 != null)
		{
			component8.minHeight = 47f;
			component8.preferredHeight = 47f;
			component8.flexibleHeight = 0f;
		}
		Button button4 = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("group_confirm"), parent: gameObject11.transform, minWidth: -1f, minHeight: 47f);
		button4.gameObject.name = "ConfirmButton";
		panel.ConfirmButton = button4;
		Text componentInChildren4 = button4.GetComponentInChildren<Text>();
		if (componentInChildren4 != null)
		{
			componentInChildren4.fontSize = 20;
		}
		LayoutElement component9 = button4.GetComponent<LayoutElement>();
		if (component9 != null)
		{
			component9.minHeight = 47f;
			component9.preferredHeight = 47f;
			component9.flexibleHeight = 0f;
		}
		gameObject11.SetActive(value: false);
		GameObject gameObject12 = new GameObject("CloseButtonContainer", typeof(RectTransform));
		gameObject12.layer = 5;
		gameObject12.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup3 = gameObject12.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup3.childControlHeight = true;
		horizontalLayoutGroup3.childControlWidth = false;
		horizontalLayoutGroup3.childForceExpandWidth = false;
		horizontalLayoutGroup3.childAlignment = TextAnchor.MiddleCenter;
		LayoutElement layoutElement6 = gameObject12.AddComponent<LayoutElement>();
		layoutElement6.minHeight = 47f;
		layoutElement6.preferredHeight = 47f;
		layoutElement6.flexibleHeight = 0f;
		layoutElement6.flexibleWidth = 1f;
		Button button5 = CreateVanillaButton(label: PinModule.Instance?.LocalizationMgr.GetText("close_button"), parent: gameObject12.transform, minWidth: 175f, minHeight: 47f);
		button5.gameObject.name = "CloseButton";
		panel.CloseButton = button5;
		Text componentInChildren5 = button5.GetComponentInChildren<Text>();
		if (componentInChildren5 != null)
		{
			componentInChildren5.fontSize = 20;
		}
		LayoutElement component10 = button5.GetComponent<LayoutElement>();
		component10.flexibleWidth = 0f;
		component10.minWidth = 175f;
		component10.minHeight = 47f;
		component10.preferredWidth = 175f;
		component10.preferredHeight = 47f;
		button5.GetComponent<RectTransform>().sizeDelta = new Vector2(175f, 47f);
		Button button6 = CreateInfoButton(gameObject.transform);
		button6.onClick.AddListener(delegate
		{
			panel.ControlsPanel?.Show();
		});
		ControlsInfoPanel controlsInfoPanel = CreateControlsInfoPanel(gameObject.transform, font, font);
		panel.ControlsPanel = controlsInfoPanel;
		controlsInfoPanel.InfoButton = button6;
		controlsInfoPanel.transform.SetAsLastSibling();
		button6.transform.SetAsLastSibling();
		DebugLogger.Log("My Pins panel created");
		return panel;
	}

	private static Button CreateInfoButton(Transform panelParent)
	{
		Button button = CreateVanillaButton(panelParent, "i", 32f, 32f);
		button.gameObject.name = "InfoButton";
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.fontStyle = FontStyle.Italic;
			componentInChildren.fontSize = 18;
		}
		LayoutElement component = button.GetComponent<LayoutElement>();
		component.ignoreLayout = true;
		component.preferredWidth = 32f;
		component.preferredHeight = 32f;
		component.minWidth = 32f;
		component.minHeight = 32f;
		component.flexibleWidth = 0f;
		RectTransform component2 = button.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(1f, 1f);
		component2.anchorMax = new Vector2(1f, 1f);
		component2.pivot = new Vector2(1f, 1f);
		component2.sizeDelta = new Vector2(32f, 32f);
		component2.anchoredPosition = new Vector2(-8f, -8f);
		return button;
	}

	public static MyPinItemUI CreateMyPinItem(Transform parent, Font font)
	{
		GameObject gameObject = new GameObject("MyPinItem", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		MyPinItemUI myPinItemUI = gameObject.AddComponent<MyPinItemUI>();
		Image image = gameObject.AddComponent<Image>();
		image.color = new Color(0f, 0f, 0f, 0f);
		image.raycastTarget = true;
		VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childAlignment = TextAnchor.UpperLeft;
		verticalLayoutGroup.spacing = 2f;
		verticalLayoutGroup.padding = new RectOffset(6, 6, 4, 4);
		myPinItemUI.RowLayout = verticalLayoutGroup;
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = 38f;
		layoutElement.flexibleWidth = 1f;
		myPinItemUI.RowHeight = layoutElement;
		GameObject gameObject2 = new GameObject("TopRow", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject2.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.spacing = 10f;
		horizontalLayoutGroup.padding = new RectOffset(0, 0, 0, 0);
		myPinItemUI.TopRowLayout = horizontalLayoutGroup;
		LayoutElement layoutElement2 = gameObject2.AddComponent<LayoutElement>();
		layoutElement2.minHeight = 30f;
		layoutElement2.flexibleWidth = 1f;
		GameObject gameObject3 = new GameObject("Materials", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup2 = gameObject3.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup2.childControlHeight = true;
		horizontalLayoutGroup2.childControlWidth = true;
		horizontalLayoutGroup2.childForceExpandHeight = false;
		horizontalLayoutGroup2.childForceExpandWidth = false;
		horizontalLayoutGroup2.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup2.spacing = 8f;
		horizontalLayoutGroup2.padding = new RectOffset(2, 2, 0, 0);
		LayoutElement layoutElement3 = gameObject3.AddComponent<LayoutElement>();
		float num = (layoutElement3.preferredHeight = (layoutElement3.minHeight = MyPinItemUI.MaterialsStripHeight));
		layoutElement3.flexibleWidth = 1f;
		myPinItemUI.MaterialsRoot = gameObject3.transform;
		myPinItemUI.MaterialsLayout = layoutElement3;
		myPinItemUI.Badge = CreateStationBadge(gameObject3.transform, font, 28, 15, fillWidth: true);
		gameObject3.SetActive(value: false);
		GameObject gameObject4 = new GameObject("Materials2", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup3 = gameObject4.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup3.childControlHeight = true;
		horizontalLayoutGroup3.childControlWidth = true;
		horizontalLayoutGroup3.childForceExpandHeight = false;
		horizontalLayoutGroup3.childForceExpandWidth = false;
		horizontalLayoutGroup3.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup3.spacing = horizontalLayoutGroup2.spacing;
		horizontalLayoutGroup3.padding = new RectOffset(2, 2, 0, 0);
		LayoutElement layoutElement4 = gameObject4.AddComponent<LayoutElement>();
		layoutElement4.minHeight = num;
		layoutElement4.preferredHeight = num;
		layoutElement4.flexibleWidth = 1f;
		myPinItemUI.MaterialsLine2 = gameObject4.transform;
		myPinItemUI.MaterialsLine2Layout = layoutElement4;
		gameObject4.SetActive(value: false);
		Button button = CreateSmallVanillaButton(gameObject2.transform, "►", 26f);
		button.gameObject.name = "ExpandBtn";
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.fontSize = 11;
		}
		button.gameObject.SetActive(value: false);
		myPinItemUI.ExpandButton = button;
		myPinItemUI.ExpandButtonText = componentInChildren;
		GameObject gameObject5 = new GameObject("SelectToggle", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject5.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		Toggle toggle = gameObject5.AddComponent<Toggle>();
		Image image2 = gameObject5.AddComponent<Image>();
		image2.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
		toggle.targetGraphic = image2;
		GameObject gameObject6 = new GameObject("Checkmark", typeof(RectTransform));
		gameObject6.layer = 5;
		gameObject6.transform.SetParent(gameObject5.transform, worldPositionStays: false);
		Image image3 = gameObject6.AddComponent<Image>();
		image3.color = ValheimOrange;
		RectTransform component = gameObject6.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0.15f, 0.15f);
		component.anchorMax = new Vector2(0.85f, 0.85f);
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		toggle.graphic = image3;
		LayoutElement layoutElement5 = gameObject5.AddComponent<LayoutElement>();
		layoutElement5.minWidth = 22f;
		layoutElement5.minHeight = 22f;
		layoutElement5.preferredWidth = 22f;
		layoutElement5.preferredHeight = 22f;
		gameObject5.SetActive(value: false);
		myPinItemUI.SelectToggle = toggle;
		GameObject gameObject7 = new GameObject("IconRoot", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject7.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		myPinItemUI.IconRoot = gameObject7.transform;
		HorizontalLayoutGroup horizontalLayoutGroup4 = gameObject7.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup4.childControlHeight = false;
		horizontalLayoutGroup4.childControlWidth = false;
		horizontalLayoutGroup4.childForceExpandHeight = false;
		horizontalLayoutGroup4.childForceExpandWidth = false;
		horizontalLayoutGroup4.childAlignment = TextAnchor.MiddleCenter;
		horizontalLayoutGroup4.spacing = 2f;
		LayoutElement layoutElement6 = gameObject7.AddComponent<LayoutElement>();
		layoutElement6.minWidth = 30f;
		layoutElement6.minHeight = 30f;
		layoutElement6.preferredWidth = 30f;
		layoutElement6.preferredHeight = 30f;
		GameObject gameObject8 = new GameObject("Icon", typeof(RectTransform));
		gameObject8.layer = 5;
		gameObject8.transform.SetParent(gameObject7.transform, worldPositionStays: false);
		Image image4 = gameObject8.AddComponent<Image>();
		image4.raycastTarget = false;
		image4.preserveAspect = true;
		gameObject8.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
		myPinItemUI.Icon = image4;
		GameObject gameObject9 = new GameObject("Name", typeof(RectTransform));
		gameObject9.layer = 5;
		gameObject9.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		Text text = gameObject9.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = 15;
		text.alignment = TextAnchor.MiddleLeft;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.color = new Color(0.95f, 0.95f, 0.95f, 1f);
		myPinItemUI.NameText = text;
		LayoutElement layoutElement7 = gameObject9.AddComponent<LayoutElement>();
		layoutElement7.flexibleWidth = 1f;
		layoutElement7.minWidth = 60f;
		GameObject gameObject10 = new GameObject("Count", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject10.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		Text text2 = gameObject10.AddComponent<Text>();
		text2.raycastTarget = false;
		text2.font = font;
		text2.fontSize = 15;
		text2.alignment = TextAnchor.MiddleCenter;
		text2.color = ValheimOrange;
		myPinItemUI.CountText = text2;
		gameObject10.AddComponent<LayoutElement>().minWidth = 30f;
		Button minusButton = CreateSmallVanillaButton(gameObject2.transform, "-");
		myPinItemUI.MinusButton = minusButton;
		Button plusButton = CreateSmallVanillaButton(gameObject2.transform, "+");
		myPinItemUI.PlusButton = plusButton;
		Button button2 = CreateSmallVanillaButton(gameObject2.transform, "⊘");
		button2.gameObject.SetActive(value: false);
		myPinItemUI.DisbandButton = button2;
		Button deleteButton = CreateSmallVanillaButton(gameObject2.transform, "X");
		myPinItemUI.DeleteButton = deleteButton;
		myPinItemUI.BorderTop = CreateGroupBorderEdge(gameObject.transform, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -2f), new Vector2(-1f, 0f));
		myPinItemUI.BorderBottom = CreateGroupBorderEdge(gameObject.transform, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 2f));
		myPinItemUI.BorderLeft = CreateGroupBorderEdge(gameObject.transform, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(3f, 0f));
		myPinItemUI.BorderRight = CreateGroupBorderEdge(gameObject.transform, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-3f, 0f), new Vector2(-1f, 0f));
		return myPinItemUI;
	}

	private static RectTransform CreateGroupBorderEdge(Transform row, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(row, worldPositionStays: false);
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		Image image = gameObject.AddComponent<Image>();
		image.color = new Color(1f, 0.631f, 0.239f, 0.55f);
		image.raycastTarget = false;
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = anchorMin;
		component.anchorMax = anchorMax;
		component.offsetMin = offsetMin;
		component.offsetMax = offsetMax;
		gameObject.SetActive(value: false);
		return component;
	}

	public static Transform CreateMyPinMaterialLine(Transform row, float spacing, out LayoutElement layout)
	{
		GameObject gameObject = new GameObject("MaterialsExtra", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(row, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.spacing = spacing;
		horizontalLayoutGroup.padding = new RectOffset(2, 2, 0, 0);
		layout = gameObject.AddComponent<LayoutElement>();
		float materialsStripHeight = MyPinItemUI.MaterialsStripHeight;
		layout.minHeight = materialsStripHeight;
		layout.preferredHeight = materialsStripHeight;
		layout.flexibleWidth = 1f;
		gameObject.SetActive(value: false);
		return gameObject.transform;
	}

	public static MyPinMaterialUI CreateMyPinMaterialCell(Transform parent, Font font)
	{
		GameObject gameObject = new GameObject("MatCell", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		MyPinMaterialUI myPinMaterialUI = gameObject.AddComponent<MyPinMaterialUI>();
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.spacing = 2f;
		float num = ((PinModule.MaterialIconSize == null) ? 18f : PinModule.MaterialIconSize.Value);
		GameObject gameObject2 = new GameObject("Icon", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		myPinMaterialUI.Icon = gameObject2.AddComponent<Image>();
		myPinMaterialUI.Icon.raycastTarget = false;
		myPinMaterialUI.Icon.preserveAspect = true;
		gameObject2.GetComponent<RectTransform>().sizeDelta = new Vector2(num, num);
		LayoutElement layoutElement = gameObject2.AddComponent<LayoutElement>();
		layoutElement.minWidth = num;
		layoutElement.minHeight = num;
		layoutElement.preferredWidth = num;
		layoutElement.preferredHeight = num;
		GameObject gameObject3 = new GameObject("Amount", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Text text = gameObject3.AddComponent<Text>();
		text.raycastTarget = false;
		text.font = font;
		text.fontSize = ((PinModule.MaterialFontSize == null) ? 12 : PinModule.MaterialFontSize.Value);
		text.alignment = TextAnchor.MiddleLeft;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.supportRichText = true;
		myPinMaterialUI.AmountText = text;
		LayoutElement layoutElement2 = gameObject3.AddComponent<LayoutElement>();
		layoutElement2.minHeight = num;
		layoutElement2.preferredHeight = num;
		return myPinMaterialUI;
	}

	private static Sprite LoadPinIconSprite()
	{
		if (_pinIconLoadAttempted)
		{
			return _cachedPinIcon;
		}
		_pinIconLoadAttempted = true;
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AllInOne.assets.RecipePinner.pinIcon.png");
			if (stream == null)
			{
				DebugLogger.Warning("pin.png embedded resource not found");
				return null;
			}
			byte[] array;
			using (MemoryStream memoryStream = new MemoryStream())
			{
				stream.CopyTo(memoryStream);
				array = memoryStream.ToArray();
			}
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
			texture2D.filterMode = FilterMode.Bilinear;
			bool flag = UiImages.LoadImage(texture2D, array);
			if (!flag)
			{
				DebugLogger.Warning("pin.png: LoadImage failed (reflection)");
				return null;
			}
			_cachedPinIcon = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
			DebugLogger.Log($"pin.png loaded: {texture2D.width}x{texture2D.height}");
			return _cachedPinIcon;
		}
		catch (Exception ex)
		{
			DebugLogger.Warning("pin.png load error: " + ex.Message);
			return null;
		}
	}

	private static bool TryGetTrophiesPanelBackground(out Sprite sprite, out Material material)
	{
		sprite = null;
		material = null;
		if (InventoryGui.instance == null || InventoryGui.instance.m_trophiesPanel == null)
		{
			DebugLogger.Warning("TryGetTrophiesPanelBackground: InventoryGui or m_trophiesPanel is null");
			return false;
		}
		GameObject trophiesPanel = InventoryGui.instance.m_trophiesPanel;
		Image component = trophiesPanel.GetComponent<Image>();
		if (component != null && component.sprite != null)
		{
			sprite = component.sprite;
			material = component.material;
			DebugLogger.Verbose("TryGetTrophiesPanelBackground: Found on root - sprite=" + sprite.name + ", material=" + ((material != null) ? material.name : "null"));
			return true;
		}
		Transform transform = trophiesPanel.transform.Find("background") ?? trophiesPanel.transform.Find("Background") ?? trophiesPanel.transform.Find("bg");
		if (transform != null)
		{
			Image component2 = transform.GetComponent<Image>();
			if (component2 != null && component2.sprite != null)
			{
				sprite = component2.sprite;
				material = component2.material;
				DebugLogger.Verbose("TryGetTrophiesPanelBackground: Found on child '" + transform.name + "' - sprite=" + sprite.name);
				return true;
			}
		}
		Image[] componentsInChildren = trophiesPanel.GetComponentsInChildren<Image>(includeInactive: true);
		foreach (Image image in componentsInChildren)
		{
			if (image != null && image.sprite != null && image.gameObject != trophiesPanel)
			{
				sprite = image.sprite;
				material = image.material;
				DebugLogger.Verbose("TryGetTrophiesPanelBackground: Found on child '" + image.gameObject.name + "' via iteration");
				return true;
			}
		}
		DebugLogger.Warning("TryGetTrophiesPanelBackground: No suitable background found");
		return false;
	}

	private static bool TryGetVanillaInputFieldStyle(out Sprite sprite, out Material material, out Color color, out Selectable source)
	{
		sprite = null;
		material = null;
		color = Color.white;
		source = null;
		TextInput instance = TextInput.instance;
		if (instance == null || instance.m_inputField == null)
		{
			DebugLogger.Verbose("TryGetVanillaInputFieldStyle: TextInput or m_inputField is null");
			return false;
		}
		Image image = instance.m_inputField.targetGraphic as Image;
		if (image == null)
		{
			image = instance.m_inputField.GetComponent<Image>();
		}
		if (image == null || image.sprite == null)
		{
			DebugLogger.Verbose("TryGetVanillaInputFieldStyle: no background Image with a sprite");
			return false;
		}
		sprite = image.sprite;
		material = image.material;
		color = image.color;
		source = instance.m_inputField;
		DebugLogger.Verbose("TryGetVanillaInputFieldStyle: sprite=" + sprite.name + ", material=" + ((material != null) ? material.name : "null"));
		return true;
	}
}
