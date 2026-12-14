using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal static class BlueprintTooltipGUI
{
	private static GameObject Panel;

	private static RectTransform Background;

	private static Image BackgroundImage;

	private static Image ThumbnailImage;

	private static Text NameText;

	public static void Show(Blueprint blueprint, Sprite thumbnail, Component anchor)
	{
		if (CreatePanel())
		{
			BackgroundImage.color = Config.TooltipBackgroundConfig.Value;
			ThumbnailImage.sprite = thumbnail;
			NameText.text = blueprint.Name;
			Panel.SetActive(value: true);
			Panel.transform.position = AnchorPosition(anchor);
			global::Utils.ClampUIToScreen(Background);
		}
	}

	public static void Hide()
	{
		if ((bool)Panel)
		{
			Panel.SetActive(value: false);
		}
	}

	private static bool CreatePanel()
	{
		if ((bool)Panel)
		{
			return true;
		}
		if (!BlueprintAssets.BlueprintTooltip || !GUIManager.CustomGUIFront)
		{
			return false;
		}
		Panel = Object.Instantiate(BlueprintAssets.BlueprintTooltip, GUIManager.CustomGUIFront.transform);
		Background = (RectTransform)Panel.transform.Find("Background");
		BackgroundImage = Background.GetComponent<Image>();
		ThumbnailImage = Background.Find("BPImage").GetComponent<Image>();
		NameText = Background.Find("BPText").GetComponent<Text>();
		Graphic[] componentsInChildren = Panel.GetComponentsInChildren<Graphic>(includeInactive: true);
		foreach (Graphic graphic in componentsInChildren)
		{
			graphic.raycastTarget = false;
		}
		return true;
	}

	private static Vector3 AnchorPosition(Component anchor)
	{
		if (!(anchor?.transform is RectTransform rectTransform))
		{
			return ZInput.pointerPosition;
		}
		Vector3[] array = new Vector3[4];
		rectTransform.GetWorldCorners(array);
		return (array[1] + array[2]) / 2f;
	}
}
