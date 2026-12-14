using System;
using BalrondExtraSkills.Compatibility;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BalrondExtraSkills;

internal static class TotalLevelHud
{
	[HarmonyPatch(typeof(Hud), "Awake")]
	private static class Hud_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix()
		{
			Ensure();
		}
	}

	private static GameObject s_instance;

	internal static void OnRootDestroyed(GameObject root)
	{
		if (s_instance == root)
		{
			s_instance = null;
		}
	}

	internal static void Release()
	{
		if (!(s_instance == null))
		{
			BaoHudEditorBridge.Withdrawn(s_instance.GetComponent<RectTransform>());
			UnityEngine.Object.Destroy(s_instance);
			s_instance = null;
		}
	}

	internal static void ApplyConfigLayout()
	{
		if (s_instance == null)
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings != null)
		{
			RectTransform component = s_instance.GetComponent<RectTransform>();
			if (!(component == null))
			{
				component.anchoredPosition = new Vector2(settings.TotalHudPositionX.Value, settings.TotalHudPositionY.Value);
				component.localScale = Vector3.one * Mathf.Clamp(settings.TotalHudScale.Value, 0.5f, 2.5f);
			}
		}
	}

	internal static void Ensure()
	{
		if (s_instance != null || Hud.instance == null)
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null)
		{
			return;
		}
		GameObject gameObject = null;
		try
		{
			AssetBundle assetBundle = ((BesRuntime.ModResourceLoader != null) ? BesRuntime.ModResourceLoader.assetBundle : null);
			if (assetBundle != null)
			{
				gameObject = assetBundle.LoadAsset<GameObject>("BES_TotalLevelHUD");
				if (gameObject == null)
				{
					string[] allAssetNames = assetBundle.GetAllAssetNames();
					int num = 0;
					while (allAssetNames != null && num < allAssetNames.Length)
					{
						if (allAssetNames[num].EndsWith("bes_totallevelhud.prefab", StringComparison.OrdinalIgnoreCase))
						{
							gameObject = assetBundle.LoadAsset<GameObject>(allAssetNames[num]);
							break;
						}
						num++;
					}
				}
			}
		}
		catch (Exception ex)
		{
			BesRuntime.Log?.LogWarning("[BES HUD] AssetBundle HUD lookup failed: " + ex.Message);
		}
		s_instance = ((gameObject != null) ? UnityEngine.Object.Instantiate(gameObject) : BuildFallback());
		if (!(s_instance == null))
		{
			s_instance.SetActive(value: false);
			s_instance.name = "BES_TotalLevelHUD_Runtime";
			s_instance.transform.SetParent(Hud.instance.transform, worldPositionStays: false);
			ApplyConfigLayout();
			CanvasGroup canvasGroup = s_instance.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = s_instance.AddComponent<CanvasGroup>();
			}
			canvasGroup.alpha = 0f;
			canvasGroup.interactable = false;
			canvasGroup.blocksRaycasts = false;
			TotalLevelHudController totalLevelHudController = s_instance.GetComponent<TotalLevelHudController>();
			if (totalLevelHudController == null)
			{
				totalLevelHudController = s_instance.AddComponent<TotalLevelHudController>();
			}
			totalLevelHudController.Bind();
			s_instance.SetActive(value: true);
			BaoHudEditorBridge.Published(s_instance.GetComponent<RectTransform>());
			BesRuntime.Log?.LogInfo("[BES HUD] Total Level HUD instantiated. Source=" + ((gameObject != null) ? "AssetBundle" : "runtime fallback") + ".");
		}
	}

	private static GameObject BuildFallback()
	{
		GameObject gameObject = new GameObject("BES_TotalLevelHUD", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
		gameObject.SetActive(value: false);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0f, 1f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0f, 1f);
		component.sizeDelta = new Vector2(330f, 58f);
		AddText(gameObject.transform, "BES_HUD_Title", "$tag_bes_total_level", 18, new Vector2(8f, -5f), new Vector2(110f, 24f));
		AddText(gameObject.transform, "BES_HUD_Level", "0", 28, new Vector2(120f, -2f), new Vector2(65f, 34f));
		GameObject gameObject2 = new GameObject("BES_HUD_ProgressBar", typeof(RectTransform), typeof(Image));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform component2 = gameObject2.GetComponent<RectTransform>();
		anchorMin = (component2.anchorMax = new Vector2(0f, 1f));
		component2.anchorMin = anchorMin;
		component2.pivot = new Vector2(0f, 1f);
		component2.anchoredPosition = new Vector2(8f, -31f);
		component2.sizeDelta = new Vector2(270f, 14f);
		GameObject gameObject3 = new GameObject("BES_HUD_ProgressFill", typeof(RectTransform), typeof(Image));
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		RectTransform component3 = gameObject3.GetComponent<RectTransform>();
		component3.anchorMin = Vector2.zero;
		component3.anchorMax = Vector2.one;
		anchorMin = (component3.offsetMax = Vector2.zero);
		component3.offsetMin = anchorMin;
		Image component4 = gameObject3.GetComponent<Image>();
		component4.type = Image.Type.Filled;
		component4.fillMethod = Image.FillMethod.Horizontal;
		component4.fillOrigin = 0;
		component4.fillAmount = 0f;
		AddText(gameObject.transform, "BES_HUD_ProgressText", "0.00%", 14, new Vector2(282f, -28f), new Vector2(48f, 20f));
		GameObject gameObject4 = AddText(gameObject.transform, "BES_HUD_Secondary", string.Empty, 10, new Vector2(8f, -47f), new Vector2(150f, 14f));
		gameObject4.SetActive(value: false);
		return gameObject;
	}

	private static GameObject AddText(Transform parent, string name, string text, int size, Vector2 pos, Vector2 dimensions)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0f, 1f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0f, 1f);
		component.anchoredPosition = pos;
		component.sizeDelta = dimensions;
		TextMeshProUGUI component2 = gameObject.GetComponent<TextMeshProUGUI>();
		component2.text = ((!string.IsNullOrEmpty(text) && text[0] == '$') ? BesLocalization.Text(text) : text);
		component2.fontSize = size;
		component2.raycastTarget = false;
		return gameObject;
	}
}
