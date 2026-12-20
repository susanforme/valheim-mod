using System;
using EpicLoot.Compendium;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigStyle
{
	private class ScrollFixed : MonoBehaviour
	{
	}

	private const string LitPanelMaterial = "litpanel";

	private const string PanelSpritePrefix = "woodpanel";

	private static Material litPanel;

	private static bool warnedNoLitPanel;

	private const float ScrollSensitivity = 800f;

	private const float ScrollbarHandleSize = 0.4f;

	internal static void Apply(GameObject root)
	{
		if (root == null)
		{
			return;
		}
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			try
			{
				MagicFontManager.Apply(tMP_Text, RoleOf(tMP_Text));
			}
			catch (Exception ex)
			{
				EpicLoot.LogWarning("Quick Configure could not restyle '" + tMP_Text.name + "': " + ex.Message);
			}
		}
		ApplyPanelLighting(root);
		ApplyScrollFix(root);
	}

	private static MagicFontManager.TMP_FontOptions RoleOf(TMP_Text text)
	{
		if (text.name == "Title" || IsHeaderLabel(text.transform))
		{
			return MagicFontManager.TMP_FontOptions.NorseBoldOutline;
		}
		if (text.name == "Status" || text.GetComponentInParent<TMP_InputField>(includeInactive: true) != null)
		{
			return MagicFontManager.TMP_FontOptions.AveriaSansLibre;
		}
		return MagicFontManager.TMP_FontOptions.AveriaSansLibreOutline;
	}

	private static bool IsHeaderLabel(Transform text)
	{
		Transform parent = text.parent;
		int num = 0;
		while (parent != null && num < 3)
		{
			if (parent.name.StartsWith("Row_Header", StringComparison.Ordinal))
			{
				return true;
			}
			num++;
			parent = parent.parent;
		}
		return false;
	}

	private static void ApplyPanelLighting(GameObject root)
	{
		Material material = GetLitPanel();
		if (material == null)
		{
			return;
		}
		Image[] componentsInChildren = root.GetComponentsInChildren<Image>(includeInactive: true);
		foreach (Image image in componentsInChildren)
		{
			if (image.sprite != null && image.sprite.name.StartsWith("woodpanel", StringComparison.Ordinal))
			{
				image.material = material;
			}
		}
	}

	private static void ApplyScrollFix(GameObject root)
	{
		ScrollRect[] componentsInChildren = root.GetComponentsInChildren<ScrollRect>(includeInactive: true);
		foreach (ScrollRect scrollRect in componentsInChildren)
		{
			if (scrollRect.GetComponent<ScrollFixed>() != null)
			{
				continue;
			}
			scrollRect.gameObject.AddComponent<ScrollFixed>();
			scrollRect.scrollSensitivity = 800f;
			Scrollbar scrollbar = scrollRect.verticalScrollbar;
			if (!(scrollbar == null))
			{
				scrollbar.size = 0.4f;
				scrollRect.onValueChanged.AddListener((Vector2 _) =>
				{
					scrollbar.size = 0.4f;
				});
			}
		}
	}

	private static Material GetLitPanel()
	{
		if (litPanel != null)
		{
			return litPanel;
		}
		try
		{
			litPanel = PrefabManager.Cache.GetPrefab<Material>("litpanel");
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not look up the litpanel material: " + ex.Message);
		}
		if (litPanel == null && !warnedNoLitPanel)
		{
			warnedNoLitPanel = true;
			EpicLoot.LogWarning("Quick Configure found no litpanel material; its panels keep full brightness.");
		}
		return litPanel;
	}
}
