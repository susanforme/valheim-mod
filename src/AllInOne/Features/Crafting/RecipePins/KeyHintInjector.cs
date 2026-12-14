// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal static class KeyHintInjector
{
	private sealed class SavedPlacement
	{
		public Vector2 Pivot;

		public Vector2 SizeDelta;

		public Vector3 Scale;

		public float AppliedScale;
	}

	private const string PinEntryName = "RecipePinnerPin";

	private const string UnpinEntryName = "RecipePinnerUnpin";

	private static KeyHints _injectedInto;

	private const float MinBarScale = 0.6f;

	private static readonly Dictionary<RectTransform, SavedPlacement> _savedPlacements = new Dictionary<RectTransform, SavedPlacement>();

	private static readonly Dictionary<KeyCode, string> GameKeyTokens = new Dictionary<KeyCode, string>
	{
		{
			KeyCode.Mouse0,
			"$button_mouse0"
		},
		{
			KeyCode.Mouse1,
			"$button_mouse1"
		},
		{
			KeyCode.Mouse2,
			"$button_mouse2"
		},
		{
			KeyCode.Space,
			"$button_space"
		},
		{
			KeyCode.Return,
			"$button_return"
		},
		{
			KeyCode.LeftShift,
			"$button_lshift"
		},
		{
			KeyCode.RightShift,
			"$button_rshift"
		},
		{
			KeyCode.LeftAlt,
			"$button_lalt"
		},
		{
			KeyCode.RightAlt,
			"$button_ralt"
		},
		{
			KeyCode.LeftControl,
			"$button_lctrl"
		},
		{
			KeyCode.RightControl,
			"$button_rctrl"
		}
	};

	public static void EnsureInjected()
	{
		KeyHints instance = KeyHints.instance;
		if (!(instance == null) && !(_injectedInto == instance))
		{
			_injectedInto = instance;
			_savedPlacements.Clear();
			InjectInto(instance.m_inventoryHints);
			InjectInto(instance.m_inventoryWithContainerHints);
			InjectInto(instance.m_buildHints);
		}
	}

	public static void RefreshKeys()
	{
		KeyHints instance = KeyHints.instance;
		if (!(instance == null))
		{
			RefreshBar(instance.m_inventoryHints);
			RefreshBar(instance.m_inventoryWithContainerHints);
			RefreshBar(instance.m_buildHints);
		}
	}

	public static void UpdateHintVisibility()
	{
		KeyHints instance = KeyHints.instance;
		if (!(instance == null))
		{
			bool flag = GetPinKey() != KeyCode.None;
			bool flag2 = flag && GetUnpinKey() != KeyCode.None && HasHotkeyRemovablePin();
			bool flag3 = IsBuildMenuOpen();
			SetEntriesActive(instance.m_inventoryHints, flag, flag2);
			SetEntriesActive(instance.m_inventoryWithContainerHints, flag, flag2);
			SetEntriesActive(instance.m_buildHints, flag3 && flag, flag3 && flag2);
			FitBar(instance.m_inventoryHints);
			FitBar(instance.m_inventoryWithContainerHints);
			FitBar(instance.m_buildHints);
		}
	}

	public static void HideAll()
	{
		RestoreBarScales();
		_savedPlacements.Clear();
		_injectedInto = null;
		KeyHints instance = KeyHints.instance;
		if (!(instance == null))
		{
			SetEntriesActive(instance.m_inventoryHints, pinVisible: false, unpinVisible: false);
			SetEntriesActive(instance.m_inventoryWithContainerHints, pinVisible: false, unpinVisible: false);
			SetEntriesActive(instance.m_buildHints, pinVisible: false, unpinVisible: false);
		}
	}

	private static void FitBar(GameObject bar)
	{
		if (bar == null || !bar.activeInHierarchy)
		{
			return;
		}
		RectTransform rectTransform = bar.transform.Find("Keyboard") as RectTransform;
		if (rectTransform == null)
		{
			return;
		}
		RectTransform rectTransform2 = rectTransform.parent as RectTransform;
		if (!(rectTransform2 == null))
		{
			float width = rectTransform2.rect.width;
			float preferredWidth = LayoutUtility.GetPreferredWidth(rectTransform);
			float scale = 1f;
			if ((PinModule.FitKeyHintBar == null || PinModule.FitKeyHintBar.Value) && width > 0f && preferredWidth > width)
			{
				scale = Mathf.Max(0.6f, width / preferredWidth);
			}
			ApplyBarScale(rectTransform, width, scale);
		}
	}

	private static void ApplyBarScale(RectTransform mode, float available, float scale)
	{
		if (!_savedPlacements.TryGetValue(mode, out var value))
		{
			if (scale >= 1f || mode.anchorMin != Vector2.zero || mode.anchorMax != Vector2.one || mode.sizeDelta != Vector2.zero || mode.anchoredPosition != Vector2.zero)
			{
				return;
			}
			value = new SavedPlacement
			{
				Pivot = mode.pivot,
				SizeDelta = mode.sizeDelta,
				Scale = mode.localScale,
				AppliedScale = 1f
			};
			_savedPlacements[mode] = value;
		}
		if (!(Mathf.Abs(value.AppliedScale - scale) < 0.001f))
		{
			value.AppliedScale = scale;
			if (scale >= 1f)
			{
				RestorePlacement(mode, value);
				return;
			}
			mode.pivot = new Vector2(1f, 0.5f);
			mode.sizeDelta = new Vector2(available / scale - available, value.SizeDelta.y);
			mode.localScale = new Vector3(value.Scale.x * scale, value.Scale.y * scale, value.Scale.z);
		}
	}

	private static void RestoreBarScales()
	{
		foreach (KeyValuePair<RectTransform, SavedPlacement> savedPlacement in _savedPlacements)
		{
			if (!(savedPlacement.Key == null) && !(savedPlacement.Value.AppliedScale >= 1f))
			{
				savedPlacement.Value.AppliedScale = 1f;
				RestorePlacement(savedPlacement.Key, savedPlacement.Value);
			}
		}
	}

	private static void RestorePlacement(RectTransform mode, SavedPlacement saved)
	{
		mode.pivot = saved.Pivot;
		mode.sizeDelta = saved.SizeDelta;
		mode.localScale = saved.Scale;
	}

	private static bool HasHotkeyRemovablePin()
	{
		PinModule instance = PinModule.Instance;
		if (instance == null)
		{
			return false;
		}
		RecipeManager recipeMgr = instance.RecipeMgr;
		if (recipeMgr == null)
		{
			return false;
		}
		foreach (PinnedRecipeData cachedPin in recipeMgr.CachedPins)
		{
			if (cachedPin != null && !cachedPin.IsGroup)
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsBuildMenuOpen()
	{
		return Hud.InBuildUi();
	}

	private static void SetEntriesActive(GameObject bar, bool pinVisible, bool unpinVisible)
	{
		if (!(bar == null))
		{
			Transform transform = bar.transform.Find("Keyboard");
			if (!(transform == null))
			{
				SetEntryActive(transform.Find("RecipePinnerPin"), pinVisible);
				SetEntryActive(transform.Find("RecipePinnerUnpin"), unpinVisible);
			}
		}
	}

	private static void SetEntryActive(Transform entry, bool visible)
	{
		if (!(entry == null) && entry.gameObject.activeSelf != visible)
		{
			entry.gameObject.SetActive(visible);
		}
	}

	private static void InjectInto(GameObject bar)
	{
		if (bar == null)
		{
			return;
		}
		Transform transform = bar.transform.Find("Keyboard");
		if (!(transform == null) && !(transform.Find("RecipePinnerPin") != null))
		{
			Transform transform2 = FindTemplate(transform, 1);
			if (transform2 != null)
			{
				AddEntry(transform, transform2, "RecipePinnerPin", "hint_pin", GetPinKey(), KeyCode.None);
			}
			Transform transform3 = FindTemplate(transform, 2);
			if (transform3 != null)
			{
				AddEntry(transform, transform3, "RecipePinnerUnpin", "hint_unpin", GetUnpinKey(), GetPinKey());
			}
		}
	}

	private static void RefreshBar(GameObject bar)
	{
		if (bar == null)
		{
			return;
		}
		Transform transform = bar.transform.Find("Keyboard");
		if (!(transform == null))
		{
			Transform transform2 = transform.Find("RecipePinnerPin");
			if (transform2 != null)
			{
				ApplyTexts(transform2.gameObject, "hint_pin", GetPinKey(), KeyCode.None);
			}
			Transform transform3 = transform.Find("RecipePinnerUnpin");
			if (transform3 != null)
			{
				ApplyTexts(transform3.gameObject, "hint_unpin", GetUnpinKey(), GetPinKey());
			}
		}
	}

	private static Transform FindTemplate(Transform mode, int wantedKeys)
	{
		Transform transform = null;
		for (int i = 0; i < mode.childCount; i++)
		{
			Transform child = mode.GetChild(i);
			if (child.name == "RecipePinnerPin" || child.name == "RecipePinnerUnpin")
			{
				continue;
			}
			int num = 0;
			bool flag = false;
			bool flag2 = false;
			TMP_Text[] componentsInChildren = child.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				string name = componentsInChildren[j].gameObject.name;
				if (name == "Key")
				{
					num++;
				}
				else if (name == "Text")
				{
					flag = true;
				}
				else if (componentsInChildren[j].text != null && componentsInChildren[j].text.Trim() == "+")
				{
					flag2 = true;
				}
			}
			if (flag && num == wantedKeys)
			{
				if (wantedKeys < 2 || flag2)
				{
					return child;
				}
				if (transform == null)
				{
					transform = child;
				}
			}
		}
		return transform;
	}

	private static void AddEntry(Transform parent, Transform template, string entryName, string labelKey, KeyCode firstKey, KeyCode secondKey)
	{
		GameObject gameObject = Object.Instantiate(template.gameObject, parent);
		gameObject.name = entryName;
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(value: true);
		}
		Transform transform = gameObject.transform.Find("Text");
		LayoutElement layoutElement = ((transform == null) ? null : transform.GetComponent<LayoutElement>());
		if (layoutElement != null)
		{
			layoutElement.preferredWidth = -1f;
		}
		ApplyTexts(gameObject, labelKey, firstKey, secondKey);
		DebugLogger.Log("Added key hint '" + entryName + "' to '" + parent.parent.name + "'");
	}

	private static void ApplyTexts(GameObject entry, string labelKey, KeyCode firstKey, KeyCode secondKey)
	{
		string label = GetLabel(labelKey);
		int num = 0;
		TMP_Text[] componentsInChildren = entry.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			string name = tMP_Text.gameObject.name;
			if (name == "Text")
			{
				tMP_Text.text = label;
			}
			else if (name == "Key")
			{
				tMP_Text.text = DescribeKey((num == 0) ? firstKey : secondKey);
				num++;
			}
		}
	}

	private static string DescribeKey(KeyCode code)
	{
		if (code == KeyCode.None)
		{
			return string.Empty;
		}
		if (GameKeyTokens.TryGetValue(code, out var value) && Localization.instance != null)
		{
			string text = Localization.instance.Localize(value);
			if (!string.IsNullOrEmpty(text) && !text.Contains("MISSING KEY"))
			{
				return text;
			}
		}
		string text2 = ZInput.KeyCodeToDisplayName(code);
		if (string.IsNullOrEmpty(text2) || text2.Contains("did not have corresponding"))
		{
			return code.ToString();
		}
		return text2;
	}

	private static string GetLabel(string labelKey)
	{
		PinModule instance = PinModule.Instance;
		LocalizationManager localizationManager = ((instance == null) ? null : instance.LocalizationMgr);
		if (localizationManager == null)
		{
			return labelKey;
		}
		return localizationManager.GetText(labelKey);
	}

	private static KeyCode GetPinKey()
	{
		if (PinModule.HotkeyPin != null)
		{
			return PinModule.HotkeyPin.Value;
		}
		return KeyCode.Mouse2;
	}

	private static KeyCode GetUnpinKey()
	{
		if (PinModule.HotkeyUnpin != null)
		{
			return PinModule.HotkeyUnpin.Value;
		}
		return KeyCode.LeftShift;
	}
}
