using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode;

internal static class UiKit
{
	internal static Action<string> Warn = (string text) =>
	{
	};

	internal static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

	internal static Sprite panelSprite;

	internal static Image.Type panelType;

	internal static Color panelColor = new Color(0.25f, 0.17f, 0.1f, 0.97f);

	internal static float panelPpu = 1f;

	internal static Material panelMaterial;

	internal static Button buttonTemplate;

	internal static TMP_FontAsset font;

	internal static TMP_FontAsset titleFont;

	internal static Color titleColor = new Color(1f, 0.63f, 0.235f);

	internal static Color bodyColor = new Color(0.98f, 0.95f, 0.9f);

	internal static bool skin;

	internal static Sprite flat;

	internal static TMP_FontAsset BodyFont()
	{
		if (font == null)
		{
			Discover();
		}
		return font;
	}

	internal static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
	{
		RectTransform component = new GameObject(name, typeof(RectTransform))
		{
			layer = LayerMask.NameToLayer("UI")
		}.GetComponent<RectTransform>();
		component.SetParent(parent, worldPositionStays: false);
		component.anchorMin = aMin;
		component.anchorMax = aMax;
		component.offsetMin = oMin;
		component.offsetMax = oMax;
		return component;
	}

	internal static Image Box(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
	{
		Image image = Rect(name, parent, aMin, aMax, oMin, oMax).gameObject.AddComponent<Image>();
		image.color = color;
		return image;
	}

	internal static Sprite FindSprite(string name)
	{
		if (sprites.TryGetValue(name, out var value) && value != null)
		{
			return value;
		}
		value = null;
		Sprite[] array = Resources.FindObjectsOfTypeAll<Sprite>();
		foreach (Sprite sprite in array)
		{
			if (sprite != null && sprite.name == name)
			{
				value = sprite;
				break;
			}
		}
		sprites[name] = value;
		return value;
	}

	internal static bool Draws(TMP_FontAsset f)
	{
		if (f == null)
		{
			return false;
		}
		try
		{
			return f.HasCharacter('A', searchFallbacks: true, tryAddCharacter: true) && f.HasCharacter('g', searchFallbacks: true, tryAddCharacter: true) && f.HasCharacter('7', searchFallbacks: true, tryAddCharacter: true);
		}
		catch
		{
			return false;
		}
	}

	internal static void Discover()
	{
		skin = false;
		panelSprite = null;
		buttonTemplate = null;
		InventoryGui instance = InventoryGui.instance;
		TMP_FontAsset tMP_FontAsset = null;
		try
		{
			tMP_FontAsset = ((instance != null && instance.m_recipeDecription != null) ? instance.m_recipeDecription.font : null);
			if (instance != null && instance.m_recipeDecription != null)
			{
				bodyColor = instance.m_recipeDecription.color;
			}
		}
		catch
		{
		}
		try
		{
			titleFont = ((instance != null && instance.m_recipeName != null && Draws(instance.m_recipeName.font)) ? instance.m_recipeName.font : null);
		}
		catch
		{
			titleFont = null;
		}
		TMP_FontAsset tMP_FontAsset2 = (Draws(tMP_FontAsset) ? tMP_FontAsset : null);
		if (tMP_FontAsset2 == null)
		{
			TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			foreach (TMP_FontAsset tMP_FontAsset3 in array)
			{
				if (tMP_FontAsset3 != null && tMP_FontAsset3.name.IndexOf("Averia", StringComparison.OrdinalIgnoreCase) >= 0 && Draws(tMP_FontAsset3))
				{
					tMP_FontAsset2 = tMP_FontAsset3;
					break;
				}
			}
		}
		if (tMP_FontAsset2 == null)
		{
			try
			{
				TMP_FontAsset defaultFontAsset = TMP_Settings.defaultFontAsset;
				if (Draws(defaultFontAsset))
				{
					tMP_FontAsset2 = defaultFontAsset;
				}
			}
			catch
			{
			}
		}
		if (tMP_FontAsset2 == null)
		{
			TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			foreach (TMP_FontAsset tMP_FontAsset4 in array)
			{
				if (Draws(tMP_FontAsset4))
				{
					tMP_FontAsset2 = tMP_FontAsset4;
					break;
				}
			}
		}
		font = tMP_FontAsset2 ?? tMP_FontAsset;
		if (instance == null || instance.m_crafting == null)
		{
			return;
		}
		try
		{
			List<Image> list = instance.m_crafting.GetComponentsInChildren<Image>(includeInactive: true).ToList();
			Transform parent = instance.m_crafting.parent;
			int num = 0;
			while (num < 3 && parent != null)
			{
				Image component = parent.GetComponent<Image>();
				if (component != null)
				{
					list.Add(component);
				}
				num++;
				parent = parent.parent;
			}
			Func<Image, bool> bad = (Image image2) =>
			{
				string text = (image2.name + " " + image2.sprite.name).ToLowerInvariant();
				string[] array2 = new string[12]
				{
					"darken", "blob", "shadow", "glow", "select", "icon", "scroll", "handle", "bar", "highlight",
					"button", "tab"
				};
				foreach (string value in array2)
				{
					if (text.Contains(value))
					{
						return true;
					}
				}
				return false;
			};
			Image image = (from image2 in list
				where image2.sprite != null && !bad(image2) && image2.color.a > 0.5f
				orderby image2.rectTransform.rect.width * image2.rectTransform.rect.height descending
				select image2).FirstOrDefault();
			if (image != null)
			{
				panelSprite = image.sprite;
				panelType = image.type;
				panelColor = image.color;
				panelPpu = image.pixelsPerUnitMultiplier;
				panelMaterial = image.material;
			}
			buttonTemplate = instance.m_craftButton;
			skin = image != null;
		}
		catch (Exception ex)
		{
			Warn("HypnoCode: the game's skin was not found (" + ex.Message + "), plain colours are used.");
		}
	}

	internal static TMP_Text Label(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, string text, float size, Color color, TextAlignmentOptions align, bool ellipsis = false)
	{
		GameObject gameObject = Rect(name, parent, aMin, aMax, oMin, oMax).gameObject;
		gameObject.SetActive(value: false);
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		if (font != null)
		{
			textMeshProUGUI.font = font;
		}
		textMeshProUGUI.text = text;
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.color = color;
		textMeshProUGUI.alignment = align;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.enableWordWrapping = false;
		textMeshProUGUI.overflowMode = (ellipsis ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow);
		gameObject.SetActive(value: true);
		return textMeshProUGUI;
	}

	internal static bool Keep(Component c)
	{
		if (!(c is Graphic) && !(c is Selectable) && !(c is Mask) && !(c is RectMask2D) && !(c is LayoutGroup) && !(c is ContentSizeFitter) && !(c is LayoutElement))
		{
			return c is BaseMeshEffect;
		}
		return true;
	}

	internal static Button MakeButton(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, string text, Color colour, Action click, out TMP_Text labelOut, float size = 30f, bool edge = false)
	{
		Image image;
		Button button;
		if (skin && buttonTemplate != null)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(buttonTemplate.gameObject, parent, worldPositionStays: false);
			gameObject.name = name;
			gameObject.SetActive(value: true);
			ColorBlock colors = buttonTemplate.colors;
			Selectable.Transition transition = buttonTemplate.transition;
			SpriteState spriteState = buttonTemplate.spriteState;
			foreach (MonoBehaviour item in gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).ToList())
			{
				if (item != null && !Keep(item))
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
			foreach (Selectable item2 in gameObject.GetComponentsInChildren<Selectable>(includeInactive: true).ToList())
			{
				if (item2 != null)
				{
					UnityEngine.Object.DestroyImmediate(item2);
				}
			}
			image = gameObject.GetComponent<Image>();
			button = gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			button.transition = transition;
			button.colors = colors;
			button.spriteState = spriteState;
			TMP_Text[] componentsInChildren = gameObject.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.SetActive(value: false);
			}
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.anchorMin = aMin;
			rectTransform.anchorMax = aMax;
			rectTransform.offsetMin = oMin;
			rectTransform.offsetMax = oMax;
		}
		else
		{
			image = Box(name, parent, aMin, aMax, oMin, oMax, new Color(0.1f, 0.07f, 0.04f, 0.9f));
			button = image.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
		}
		button.onClick.AddListener(() =>
		{
			ClickSound();
			click();
		});
		TMP_Text tMP_Text = Label("text", image.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, text, size, colour, TextAlignmentOptions.Center);
		GameObject edge2 = null;
		if (edge)
		{
			RectTransform rectTransform2 = Rect("edge", button.transform, Vector2.zero, Vector2.one, new Vector2(-1f, -1f), new Vector2(1f, 1f));
			Image image2 = rectTransform2.gameObject.AddComponent<Image>();
			image2.raycastTarget = false;
			Sprite sprite = FindSprite("selection_frame");
			if (sprite != null && sprite.border.sqrMagnitude > 0f)
			{
				image2.sprite = sprite;
				image2.type = Image.Type.Sliced;
				image2.color = new Color(colour.r, colour.g, colour.b, 0.95f);
			}
			else
			{
				image2.color = new Color(colour.r, colour.g, colour.b, 0f);
				Outline outline = rectTransform2.gameObject.AddComponent<Outline>();
				outline.effectColor = new Color(colour.r, colour.g, colour.b, 0.9f);
				outline.effectDistance = new Vector2(2f, -2f);
			}
			rectTransform2.SetAsFirstSibling();
			edge2 = rectTransform2.gameObject;
		}
		UiButtonTint uiButtonTint = button.gameObject.AddComponent<UiButtonTint>();
		uiButtonTint.Target = button;
		uiButtonTint.Label = tMP_Text;
		uiButtonTint.Colour = colour;
		uiButtonTint.Edge = edge2;
		labelOut = tMP_Text;
		return button;
	}

	internal static void ClickSound()
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("sfx_gui_button") : null);
		if (gameObject != null && Utils.GetMainCamera() != null)
		{
			UnityEngine.Object.Instantiate(gameObject, Utils.GetMainCamera().transform.position, Quaternion.identity);
		}
	}

	internal static Sprite FlatSprite()
	{
		if (flat != null)
		{
			return flat;
		}
		Texture2D texture2D = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] array = new Color32[16];
		for (int i = 0; i < 16; i++)
		{
			array[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		flat = Sprite.Create(texture2D, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
		flat.hideFlags = HideFlags.HideAndDontSave;
		return flat;
	}
}
