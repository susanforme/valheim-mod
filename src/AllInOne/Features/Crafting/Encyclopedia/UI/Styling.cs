using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace VNEI.UI;

public static class Styling
{
	public static void ApplyAllComponents(Transform root)
	{
		Text[] componentsInChildren = root.GetComponentsInChildren<Text>(includeInactive: true);
		foreach (Text text in componentsInChildren)
		{
			if (text.name == "__Name_Text_Field__")
			{
				ApplyText(text, GUIManager.Instance.AveriaSerifBold, GUIManager.Instance.ValheimOrange, 14);
			}
			else
			{
				ApplyText(text, GUIManager.Instance.AveriaSerif, Color.white, 14);
			}
		}
		InputField[] componentsInChildren2 = root.GetComponentsInChildren<InputField>(includeInactive: true);
		foreach (InputField field in componentsInChildren2)
		{
			GUIManager.Instance.ApplyInputFieldStyle(field, 16);
		}
		Toggle[] componentsInChildren3 = root.GetComponentsInChildren<Toggle>(includeInactive: true);
		foreach (Toggle toggle in componentsInChildren3)
		{
			GUIManager.Instance.ApplyToogleStyle(toggle);
		}
		Button[] componentsInChildren4 = root.GetComponentsInChildren<Button>(includeInactive: true);
		foreach (Button button in componentsInChildren4)
		{
			if (!button.name.StartsWith("__Copy__"))
			{
				GUIManager.Instance.ApplyButtonStyle(button);
			}
		}
		ScrollRect[] componentsInChildren5 = root.GetComponentsInChildren<ScrollRect>(includeInactive: true);
		foreach (ScrollRect scrollRect in componentsInChildren5)
		{
			GUIManager.Instance.ApplyScrollRectStyle(scrollRect);
		}
		var chinese = AllInOne.RecipePins.UIManager.GetGameFont();
		if (chinese)
			foreach (var text in componentsInChildren) text.font = chinese;
		ApplyAllDarken(root);
		ApplyAllSunken(root);
	}

	public static void ApplyText(Text text, Font font, Color color, int fontSize)
	{
		text.font = font;
		text.color = color;
		text.fontSize = fontSize;
	}

	private static void ApplyAllDarken(Transform root)
	{
		Image[] componentsInChildren = root.GetComponentsInChildren<Image>(includeInactive: true);
		foreach (Image image in componentsInChildren)
		{
			if (image.gameObject.name == "Darken")
			{
				image.sprite = GUIManager.Instance.GetSprite("darken_blob");
				image.color = Color.white;
			}
		}
	}

	private static void ApplyAllSunken(Transform root)
	{
		Image[] componentsInChildren = root.GetComponentsInChildren<Image>(includeInactive: true);
		foreach (Image image in componentsInChildren)
		{
			if (image.gameObject.name == "Sunken")
			{
				image.sprite = GUIManager.Instance.GetSprite("sunken");
				image.color = Color.white;
				image.type = Image.Type.Sliced;
				image.pixelsPerUnitMultiplier = 1f;
			}
		}
	}
}
