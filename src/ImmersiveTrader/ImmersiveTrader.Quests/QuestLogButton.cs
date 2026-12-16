using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class QuestLogButton
{
	private static GameObject button;

	private static InventoryGui owner;

	private static float nextTry;

	private static float nextPlace;

	private static Transform slotOf;

	private static Transform rowOf;

	private static bool Runeheim => Chainloader.PluginInfos.ContainsKey("daytreee.runeheimui");

	internal static void Ensure()
	{
		if (Runeheim)
		{
			return;
		}
		InventoryGui instance = InventoryGui.instance;
		if ((bool)instance && (bool)button && owner == instance)
		{
			if (!(Time.unscaledTime < nextPlace) && InventoryGui.IsVisible())
			{
				nextPlace = Time.unscaledTime + 0.5f;
				try
				{
					Place();
				}
				catch (Exception)
				{
				}
			}
		}
		else if ((bool)instance && !(Time.unscaledTime < nextTry))
		{
			nextTry = Time.unscaledTime + 2f;
			try
			{
				Build(instance);
			}
			catch (Exception ex2)
			{
				Plugin.Instance.LoggerGarden("Quest log button could not be added: " + ex2.Message);
				nextTry = float.MaxValue;
			}
		}
	}

	private static void Build(InventoryGui ig)
	{
		if (!ig.m_infoPanel)
		{
			return;
		}
		Button[] componentsInChildren = ig.m_infoPanel.GetComponentsInChildren<Button>(includeInactive: true);
		Button button = null;
		Button[] array = componentsInChildren;
		foreach (Button button2 in array)
		{
			for (int j = 0; j < button2.onClick.GetPersistentEventCount(); j++)
			{
				if (button2.onClick.GetPersistentMethodName(j) == "OnOpenTrophies")
				{
					button = button2;
				}
			}
		}
		if (!button)
		{
			button = componentsInChildren.LastOrDefault();
		}
		if (!button)
		{
			return;
		}
		Transform transform = button.transform;
		while ((bool)transform.parent && transform.parent != ig.m_infoPanel && transform.parent.GetComponentsInChildren<Selectable>(includeInactive: true).Length <= 1)
		{
			transform = transform.parent;
		}
		Transform parent = transform.parent;
		QuestLogButton.button = UnityEngine.Object.Instantiate(transform.gameObject, parent, worldPositionStays: false);
		QuestLogButton.button.name = "IT_QuestLog";
		owner = ig;
		Button componentInChildren = QuestLogButton.button.GetComponentInChildren<Button>(includeInactive: true);
		componentInChildren.onClick = new Button.ButtonClickedEvent();
		componentInChildren.onClick.AddListener(Open);
		Sprite sprite = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.QuestLogIcon.png", "ImmersiveTraderQuestLog", null, "Quest log icon resource missing; the button keeps the trophy icon.");
		if (sprite != null)
		{
			Image[] componentsInChildren2 = QuestLogButton.button.GetComponentsInChildren<Image>(includeInactive: true);
			Image image = componentsInChildren2.FirstOrDefault((Image image2) => (bool)image2.sprite && image2.sprite.name.ToLowerInvariant().Contains("troph")) ?? (componentInChildren.targetGraphic as Image) ?? componentsInChildren2.FirstOrDefault();
			if ((bool)image)
			{
				image.sprite = sprite;
				image.preserveAspect = true;
			}
		}
		UITooltip[] componentsInChildren3 = QuestLogButton.button.GetComponentsInChildren<UITooltip>(includeInactive: true);
		foreach (UITooltip obj in componentsInChildren3)
		{
			obj.m_topic = "";
			obj.m_text = Tr.T("Quest Log");
		}
		slotOf = transform;
		rowOf = parent;
		Place();
	}

	private static void Place()
	{
		if (!button || !slotOf || !rowOf || (bool)rowOf.GetComponent<LayoutGroup>())
		{
			return;
		}
		List<Transform> list = new List<Transform>();
		float y = slotOf.localPosition.y;
		foreach (Transform item in rowOf)
		{
			if (item.gameObject.activeSelf && item != button.transform && (bool)item.GetComponentInChildren<Selectable>(includeInactive: true) && Mathf.Abs(item.localPosition.y - y) < 30f)
			{
				list.Add(item);
			}
		}
		list = list.OrderBy((Transform c) => c.localPosition.x).ToList();
		RectTransform rectTransform = (RectTransform)slotOf;
		if (list.Count < 2)
		{
			Vector3 localPosition = slotOf.localPosition;
			if (list.Count == 1)
			{
				localPosition = list[0].localPosition;
			}
			button.transform.localPosition = localPosition + new Vector3(rectTransform.rect.width + 16f, 0f, 0f);
			return;
		}
		float x = list[0].localPosition.x;
		float x2 = list[list.Count - 1].localPosition.x;
		if (rowOf is RectTransform rectTransform2 && list[0] is RectTransform rectTransform3 && button.transform is RectTransform rectTransform4)
		{
			float num = x - rectTransform3.rect.width * rectTransform3.pivot.x * rectTransform3.localScale.x - rectTransform2.rect.xMin;
			float num2 = rectTransform2.rect.xMax - num - rectTransform4.rect.width * (1f - rectTransform4.pivot.x) * rectTransform4.localScale.x;
			if (num >= 0f && num2 > x)
			{
				list.Add(button.transform);
				float num3 = (num2 - x) / (float)(list.Count - 1);
				for (int num4 = 0; num4 < list.Count; num4++)
				{
					Vector3 localPosition2 = list[num4].localPosition;
					localPosition2.x = x + num3 * (float)num4;
					if (list[num4] == button.transform)
					{
						localPosition2.y = y;
					}
					list[num4].localPosition = localPosition2;
				}
				return;
			}
		}
		float num5 = (x2 - x) / (float)(list.Count - 1);
		float num6 = ((rowOf is RectTransform { rect: { xMax: var xMax } }) ? (xMax - rectTransform.rect.width * (1f - rectTransform.pivot.x)) : float.MaxValue);
		Vector3 localPosition3 = button.transform.localPosition;
		if (x2 + num5 <= num6)
		{
			localPosition3.x = x2 + num5;
			localPosition3.y = y;
			button.transform.localPosition = localPosition3;
			return;
		}
		list.Add(button.transform);
		float num7 = (num6 - x) / (float)(list.Count - 1);
		for (int num8 = 0; num8 < list.Count; num8++)
		{
			Vector3 localPosition4 = list[num8].localPosition;
			localPosition4.x = x + num7 * (float)num8;
			if (list[num8] == button.transform)
			{
				localPosition4.y = y;
			}
			list[num8].localPosition = localPosition4;
		}
	}

	internal static void Open()
	{
		if ((bool)InventoryGui.instance)
		{
			InventoryGui.instance.Hide();
		}
		QuestWindow.OpenLog();
	}
}
