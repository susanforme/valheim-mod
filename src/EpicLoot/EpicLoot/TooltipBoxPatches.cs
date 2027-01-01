using EpicLoot.Config;
using HarmonyLib;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

[HarmonyPatch]
public static class TooltipBoxPatches
{
	public const float MIN_WIDTH = 150f;

	public const float MIN_HEIGHT = 350f;

	public const float PADDING = 10f;

	public const float CURSOR_PADDING = 20f;

	internal const float VERTICAL_PADDING = 5f;

	internal const float SCROLLBAR_WIDTH = 10f;

	private const float COMPARISON_GAP = 5f;

	private const float SCREEN_MARGIN = 5f;

	private const string BoxName = "Canvas";

	private const string ComparisonBoxName = "ComparisonCanvas";

	private static string comparisonTitle = "";

	private static string comparisonText = "";

	private static GameObject comparisonBox;

	private static string shownComparisonTitle;

	private static string shownComparisonText;

	private static UITooltip checkedOwner;

	private static bool checkedOwnerIsInventory;

	public static float MaxWidth => Mathf.Max(ELConfig.TooltipMaxWidth.Value, 150f);

	public static float MaxHeight => Mathf.Max(ELConfig.TooltipMaxHeight.Value, 350f);

	internal static void SetComparison(string title, string text)
	{
		comparisonTitle = title;
		comparisonText = text;
	}

	internal static void ClearComparison()
	{
		comparisonText = "";
	}

	internal static void OnOverrideChanged()
	{
		ClearComparison();
		DestroyComparisonBox();
		UITooltip.HideTooltip();
	}

	internal static bool IsInventoryTooltip(UITooltip owner)
	{
		if (owner != checkedOwner)
		{
			checkedOwner = owner;
			checkedOwnerIsInventory = owner != null && owner.GetComponentInParent<InventoryGrid>() != null;
		}
		return checkedOwnerIsInventory;
	}

	private static bool LeftToOverride(UITooltip owner)
	{
		if (ItemTooltip.IsOverridden)
		{
			return IsInventoryTooltip(owner);
		}
		return false;
	}

	private static void DestroyComparisonBox()
	{
		if (comparisonBox != null)
		{
			Object.Destroy(comparisonBox);
		}
		comparisonBox = null;
	}

	[HarmonyPatch(typeof(UITooltip), "OnPointerExit")]
	[HarmonyPrefix]
	public static bool KeepTooltipOnPointerExit()
	{
		return ItemTooltip.IsOverridden;
	}

	[HarmonyPatch(typeof(InventoryGrid), "CreateItemTooltip")]
	[HarmonyPostfix]
	public static void AddComparisonTooltip()
	{
		if (UITooltip.m_tooltip == null)
		{
			return;
		}
		if (comparisonText == "" || ItemTooltip.IsOverridden)
		{
			DestroyComparisonBox();
			return;
		}
		TooltipBox mainBox = GetMainBox(UITooltip.m_tooltip);
		if (!(mainBox == null))
		{
			if (comparisonBox == null || comparisonBox.transform.parent != UITooltip.m_tooltip.transform)
			{
				DestroyComparisonBox();
				comparisonBox = Object.Instantiate(mainBox.gameObject, UITooltip.m_tooltip.transform);
				comparisonBox.name = "ComparisonCanvas";
				shownComparisonTitle = null;
				shownComparisonText = null;
			}
			if (comparisonTitle != shownComparisonTitle || comparisonText != shownComparisonText)
			{
				Utils.FindChild(comparisonBox.transform, "Topic").GetComponent<TMP_Text>().text = Localization.instance.Localize(comparisonTitle);
				TMP_Text component = Utils.FindChild(comparisonBox.transform, "Text").GetComponent<TMP_Text>();
				component.text = Localization.instance.Localize(comparisonText);
				MagicTextShimmer.Ensure(component);
				shownComparisonTitle = comparisonTitle;
				shownComparisonText = comparisonText;
			}
		}
	}

	[HarmonyPatch(typeof(UITooltip), "OnHoverStart")]
	[HarmonyPostfix]
	public static void EpicLoot_SetUpTooltipBox(UITooltip __instance)
	{
		if (UITooltip.m_tooltip != null && !LeftToOverride(__instance))
		{
			AddScrollbar(UITooltip.m_tooltip);
			EnsureShimmer(UITooltip.m_tooltip);
		}
	}

	private static void EnsureShimmer(GameObject tooltipObject)
	{
		Transform transform = Utils.FindChild(tooltipObject.transform, "Text");
		if (transform != null)
		{
			MagicTextShimmer.Ensure(transform.GetComponent<TMP_Text>());
		}
	}

	private static void AddScrollbar(GameObject tooltipObject)
	{
		if (tooltipObject == null || Utils.FindChild(tooltipObject.transform, "Scroll View") != null)
		{
			return;
		}
		Transform transform = Utils.FindChild(tooltipObject.transform, "Topic");
		if (transform == null)
		{
			return;
		}
		GameObject gameObject = GUIManager.Instance.CreateScrollView(tooltipObject.transform, showHorizontalScrollbar: false, showVerticalScrollbar: true, 10f, 10f, GUIManager.Instance.ValheimScrollbarHandleColorBlock, Color.grey, MaxWidth, MaxHeight);
		Scrollbar componentInChildren = gameObject.GetComponentInChildren<Scrollbar>();
		componentInChildren.gameObject.SetActive(value: false);
		Transform transform2 = Utils.FindChild(gameObject.transform, "Content");
		Transform transform3 = Utils.FindChild(tooltipObject.transform, "Text");
		transform.SetParent(transform2, worldPositionStays: false);
		transform3.SetParent(transform2, worldPositionStays: false);
		Transform transform4 = Utils.FindChild(gameObject.transform, "Scroll View");
		ScrollRect component = transform4.GetComponent<ScrollRect>();
		component.scrollSensitivity = 800f;
		component.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		// The background belongs to the fixed panel. The Content rect moves
		// and can be culled by the viewport when long item text is recycled.
		// Keep it inside Canvas so the comparison clone also gets its own panel.
		var original = tooltipObject.transform.Find("Bkg");
		var source = original ? original.GetComponent<Image>() : null;
		var panel = new GameObject("TooltipBackground", typeof(RectTransform), typeof(Image));
		panel.layer = gameObject.layer;
		panel.transform.SetParent(gameObject.transform, false);
		panel.transform.SetAsFirstSibling();
		Stretch((RectTransform)panel.transform);
		var background = panel.GetComponent<Image>();
		background.raycastTarget = false;
		background.sprite = source ? source.sprite : null;
		background.type = source ? source.type : Image.Type.Simple;
		background.color = source && source.sprite && source.color.a > .5f
			? source.color : new Color32(31, 23, 20, 244);
		if (original) original.gameObject.SetActive(false);
		VerticalLayoutGroup component3 = transform2.GetComponent<VerticalLayoutGroup>();
		component3.childControlWidth = true;
		component3.childForceExpandWidth = true;
		transform4.gameObject.AddComponent<ScrollWheelHandler>();
		RectTransform component4 = gameObject.GetComponent<RectTransform>();
		component4.anchorMin = new Vector2(0f, 1f);
		component4.anchorMax = new Vector2(0f, 1f);
		component4.pivot = new Vector2(0f, 1f);
		Stretch((RectTransform)transform4);
		Stretch(component.viewport);
		RectTransform rectTransform = (RectTransform)transform2;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.sizeDelta = new Vector2(0f, rectTransform.sizeDelta.y);
		RectTransform rectTransform2 = (RectTransform)componentInChildren.transform;
		rectTransform2.anchorMin = new Vector2(1f, 0f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.pivot = new Vector2(1f, 0.5f);
		rectTransform2.offsetMin = new Vector2(-10f, 10f);
		rectTransform2.offsetMax = new Vector2(0f, -10f);
		Stretch((RectTransform)componentInChildren.transform.Find("Sliding Area"));
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		gameObject.AddComponent<TooltipBox>();
	}

	[HarmonyPatch(typeof(UITooltip), "LateUpdate")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	public static void PlaceTooltip(UITooltip __instance)
	{
		GameObject tooltip = UITooltip.m_tooltip;
		if (UITooltip.m_current != __instance || tooltip == null || !tooltip.activeInHierarchy || LeftToOverride(__instance))
		{
			return;
		}
		TooltipBox mainBox = GetMainBox(tooltip);
		if (mainBox == null)
		{
			return;
		}
		TooltipBox tooltipBox = ((comparisonBox != null && comparisonBox.transform.parent == tooltip.transform) ? comparisonBox.GetComponent<TooltipBox>() : null);
		float num = mainBox.transform.lossyScale.y;
		if (num <= 0f)
		{
			num = 1f;
		}
		float num2 = (float)Screen.width / num;
		float num3 = (float)Screen.height / num;
		float a = Mathf.Min(MaxWidth, num2 - 10f);
		if (tooltipBox != null)
		{
			a = Mathf.Min(a, (num2 - 10f - 5f) / 2f);
		}
		float a2 = Mathf.Min(MaxHeight, num3 - 10f);
		Vector2 limit = new Vector2(Mathf.Max(a, 75f), Mathf.Max(a2, 75f));
		if (mainBox.Fit(limit, out var size))
		{
			Vector2 size2 = Vector2.zero;
			if (tooltipBox != null && !tooltipBox.Fit(limit, out size2))
			{
				tooltipBox = null;
			}
			float num4 = size.x + ((tooltipBox != null) ? (5f + size2.x) : 0f);
			float num5 = Mathf.Max(size.y, size2.y);
			Vector3 position = tooltip.transform.position;
			float num6 = position.x / num;
			float a3 = position.y / num;
			bool flag = num6 > num2 / 2f;
			float a4 = (flag ? (num6 - 10f - num4) : (num6 + 20f));
			a4 = Mathf.Max(5f, Mathf.Min(a4, num2 - 5f - num4));
			float top = Mathf.Min(num3 - 5f, Mathf.Max(a3, 5f + num5));
			if (tooltipBox == null)
			{
				mainBox.PlaceTopLeft(a4, top, num);
			}
			else if (flag)
			{
				tooltipBox.PlaceTopLeft(a4, top, num);
				mainBox.PlaceTopLeft(a4 + size2.x + 5f, top, num);
			}
			else
			{
				mainBox.PlaceTopLeft(a4, top, num);
				tooltipBox.PlaceTopLeft(a4 + size.x + 5f, top, num);
			}
		}
	}

	private static TooltipBox GetMainBox(GameObject tooltip)
	{
		Transform transform = tooltip.transform.Find("Canvas");
		if (!(transform != null))
		{
			return null;
		}
		return transform.GetComponent<TooltipBox>();
	}

	private static void Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}
}
