using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class TraderDock
{
	private const float Pad = 12f;

	private static bool active;

	private static GameObject divider;

	private static Transform homeParent;

	private static int homeIndex;

	private static Vector2 homeAMin;

	private static Vector2 homeAMax;

	private static Vector2 homePivot;

	private static Vector2 homePos;

	private static Vector3 homeScale;

	private static Image border;

	private static bool borderWas;

	private static RectTransform sell;

	private static Vector2 sellAMin;

	private static Vector2 sellAMax;

	private static Vector2 sellPivot;

	private static Vector2 sellPos;

	private static Vector3 sellScale;

	private static int sellIndex;

	private const float SellOut = 70f;

	private const float SellUp = 6f;

	private const string SenealGuid = "seneaL.valheim.ui";

	private const string SenealRoot = "SeneaLUI_Store";

	private static bool docked;

	private static bool waiting;

	private static float waitSince;

	private static RectTransform beside;

	private static Vector2 qHome;

	private static readonly Vector3[] qc = new Vector3[4];

	private static readonly Vector3[] sc = new Vector3[4];

	internal static bool Active => active;

	private static bool SenealShop()
	{
		try
		{
			return Chainloader.PluginInfos.ContainsKey("seneaL.valheim.ui");
		}
		catch
		{
			return false;
		}
	}

	internal static void Dock()
	{
		StoreGui instance = StoreGui.instance;
		RectTransform root = QuestWindow.Root;
		if (!active && QuestWindow.IsOpen && !(instance == null) && (bool)root && instance.m_rootPanel.activeSelf)
		{
			if (SenealShop())
			{
				active = true;
				waiting = true;
				waitSince = Time.unscaledTime;
			}
			else
			{
				DockPanel(instance, root);
			}
		}
	}

	private static void DockPanel(StoreGui store, RectTransform q)
	{
		RectTransform rectTransform = (RectTransform)store.m_rootPanel.transform;
		homeParent = rectTransform.parent;
		homeIndex = rectTransform.GetSiblingIndex();
		homeAMin = rectTransform.anchorMin;
		homeAMax = rectTransform.anchorMax;
		homePivot = rectTransform.pivot;
		homePos = rectTransform.anchoredPosition;
		homeScale = rectTransform.localScale;
		float num = 536f / rectTransform.rect.height;
		float num2 = rectTransform.rect.width * num + 24f;
		QuestWindow.SetShopWidth(num2);
		rectTransform.SetParent(q, worldPositionStays: false);
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(1f, 1f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(1f, 1f);
		rectTransform.anchoredPosition = new Vector2(-12f, -12f);
		rectTransform.localScale = Vector3.one * num;
		Transform transform = rectTransform.Find("border (1)");
		border = (transform ? transform.GetComponent<Image>() : null);
		if ((bool)border)
		{
			borderWas = border.enabled;
			border.enabled = false;
		}
		sell = rectTransform.Find("SellPanel") as RectTransform;
		if ((bool)sell)
		{
			sellAMin = sell.anchorMin;
			sellAMax = sell.anchorMax;
			sellPivot = sell.pivot;
			sellPos = sell.anchoredPosition;
			sellScale = sell.localScale;
			sellIndex = sell.GetSiblingIndex();
			sell.SetParent(q.parent, worldPositionStays: false);
			sell.SetSiblingIndex(q.GetSiblingIndex());
			float x = q.localScale.x;
			RectTransform rectTransform2 = sell;
			anchorMin = (sell.anchorMax = new Vector2(0.5f, 0.5f));
			rectTransform2.anchorMin = anchorMin;
			sell.pivot = new Vector2(1f, 0f);
			sell.localScale = Vector3.one * num * x;
			sell.anchoredPosition = new Vector2(((860f + num2) / 2f + 70f) * x, -274f * x);
		}
		Image image = QuestUi.Box("ShopDivider", q, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f - num2, 0f), new Vector2(3f, 520f), new Color(0f, 0f, 0f, 0.55f));
		image.raycastTarget = false;
		divider = image.gameObject;
		QuestUi.Box("Light", image.transform, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1f, 520f), new Color(1f, 0.85f, 0.6f, 0.12f)).raycastTarget = false;
		active = true;
		docked = true;
	}

	internal static void Tick()
	{
		if (!active)
		{
			return;
		}
		StoreGui instance = StoreGui.instance;
		if (instance == null || !instance.m_rootPanel.activeSelf)
		{
			bool isOpen = QuestWindow.IsOpen;
			Undock();
			if (isOpen)
			{
				QuestWindow.Close();
			}
		}
		else if (!QuestWindow.IsOpen)
		{
			Undock();
		}
		else if (waiting)
		{
			RectTransform rectTransform = instance.transform.Find("SeneaLUI_Store") as RectTransform;
			if ((bool)rectTransform && rectTransform.gameObject.activeInHierarchy)
			{
				beside = rectTransform;
				qHome = QuestWindow.Root.anchoredPosition;
				waiting = false;
			}
			else if (Time.unscaledTime - waitSince > 0.6f)
			{
				waiting = false;
				active = false;
				DockPanel(instance, QuestWindow.Root);
			}
		}
	}

	internal static void Late()
	{
		if (active && (bool)beside && QuestWindow.IsOpen && beside.gameObject.activeInHierarchy)
		{
			RectTransform root = QuestWindow.Root;
			Canvas canvas = (root ? root.GetComponentInParent<Canvas>() : null);
			if ((bool)root && (bool)canvas)
			{
				RectTransform rectTransform = (RectTransform)canvas.rootCanvas.transform;
				root.GetWorldCorners(qc);
				beside.GetWorldCorners(sc);
				float num = qc[2].x - qc[0].x;
				float num2 = sc[2].x - sc[0].x;
				float num3 = 12f * root.lossyScale.x;
				float num4 = rectTransform.TransformPoint(rectTransform.rect.center).x - (num + num3 + num2) * 0.5f;
				root.position += new Vector3(num4 - qc[0].x, 0f, 0f);
				beside.position += new Vector3(num4 + num + num3 + num2 - sc[2].x, (qc[0].y + qc[1].y) * 0.5f - (sc[0].y + sc[1].y) * 0.5f, 0f);
			}
		}
	}

	internal static void Undock()
	{
		if (!active)
		{
			return;
		}
		active = false;
		waiting = false;
		if ((bool)beside)
		{
			RectTransform root = QuestWindow.Root;
			if ((bool)root)
			{
				root.anchoredPosition = qHome;
			}
			beside = null;
		}
		if ((bool)divider)
		{
			Object.Destroy(divider);
		}
		divider = null;
		StoreGui instance = StoreGui.instance;
		if (instance != null)
		{
			if (docked)
			{
				RectTransform rectTransform = (RectTransform)instance.m_rootPanel.transform;
				if ((bool)homeParent)
				{
					rectTransform.SetParent(homeParent, worldPositionStays: false);
					rectTransform.SetSiblingIndex(homeIndex);
				}
				rectTransform.anchorMin = homeAMin;
				rectTransform.anchorMax = homeAMax;
				rectTransform.pivot = homePivot;
				rectTransform.anchoredPosition = homePos;
				rectTransform.localScale = homeScale;
				if ((bool)border)
				{
					border.enabled = borderWas;
				}
				if ((bool)sell)
				{
					sell.SetParent(rectTransform, worldPositionStays: false);
					sell.SetSiblingIndex(sellIndex);
					sell.anchorMin = sellAMin;
					sell.anchorMax = sellAMax;
					sell.pivot = sellPivot;
					sell.anchoredPosition = sellPos;
					sell.localScale = sellScale;
				}
			}
			if (instance.m_rootPanel.activeSelf)
			{
				instance.Hide();
			}
		}
		docked = false;
		border = null;
		sell = null;
		QuestWindow.SetShopWidth(0f);
	}

	internal static void StoreHidden()
	{
		if (active)
		{
			Undock();
			QuestWindow.Close();
		}
	}
}
