using System;
using HarmonyLib;
using ImmersiveTrader.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Components;

public sealed class BenchStanding : MonoBehaviour
{
	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	internal static class AttachPatch
	{
		private static void Postfix(InventoryGui __instance)
		{
			try
			{
				if (!(__instance.m_crafting == null) && !(__instance.m_craftingStationLevelRoot == null))
				{
					GameObject gameObject = new GameObject("IT_BenchStanding", typeof(RectTransform));
					gameObject.transform.SetParent(__instance.m_crafting, worldPositionStays: false);
					RectTransform rectTransform = (RectTransform)gameObject.transform;
					rectTransform.anchorMin = Vector2.zero;
					rectTransform.anchorMax = Vector2.one;
					Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
					rectTransform.offsetMin = offsetMin;
					gameObject.AddComponent<BenchStanding>()._gui = __instance;
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("The bench's standing could not be set up: " + ex.Message);
			}
		}
	}

	private const float Width = 120f;

	private const float Height = 33f;

	private const float Every = 2f;

	private InventoryGui? _gui;

	private RectTransform? _panel;

	private RectTransform? _fill;

	private Text? _level;

	private Text? _points;

	private float _next;

	private string _trader = string.Empty;

	private bool _narrowed;

	private void LateUpdate()
	{
		if (_gui == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		string text = ((localPlayer != null) ? TraderTable.TraderHere(localPlayer) : string.Empty);
		bool known = false;
		if (text.Length > 0)
		{
			TraderTable.StandingWith(localPlayer, text, out known);
		}
		bool flag = ((text.Length > 0) & known) && _gui.m_craftingStationLevelRoot.gameObject.activeInHierarchy;
		if (flag && _panel == null)
		{
			Build();
		}
		if (!(_panel == null))
		{
			if (_panel.gameObject.activeSelf != flag)
			{
				_panel.gameObject.SetActive(flag);
				_next = 0f;
			}
			MakeRoom(flag);
			if (flag && (!(Time.unscaledTime < _next) || !(text == _trader)))
			{
				_next = Time.unscaledTime + 2f;
				_trader = text;
				int num = TraderReputation.Get(localPlayer, text);
				int num2 = TraderReputation.LevelOf(num);
				int num3 = TraderReputation.NextLevelAt(num);
				Fit(_level, Tr.F("Reputation {0}  -  {1}", num2, TraderReputation.NameOf(num2)), 12);
				Fit(_points, num + " / " + num3, 11);
				_fill.sizeDelta = new Vector2(118f * Mathf.Clamp01((float)num / (float)num3), 4f);
			}
		}
	}

	private static void Fit(Text text, string words, int size)
	{
		text.text = words;
		text.fontSize = size;
		while (text.fontSize > 8 && text.preferredWidth > 120f)
		{
			text.fontSize--;
		}
	}

	private void Build()
	{
		RectTransform craftingStationLevelRoot = _gui.m_craftingStationLevelRoot;
		Vector2 pos = craftingStationLevelRoot.anchoredPosition + new Vector2((1f - craftingStationLevelRoot.pivot.x) * craftingStationLevelRoot.rect.width, (0f - craftingStationLevelRoot.pivot.y) * craftingStationLevelRoot.rect.height - 1f);
		_panel = QuestUi.Rect("Panel", transform, craftingStationLevelRoot.anchorMax, new Vector2(1f, 1f), pos, new Vector2(120f, 33f));
		Vector2 vector = new Vector2(1f, 1f);
		_level = QuestUi.Label("Standing", _panel, vector, vector, Vector2.zero, new Vector2(120f, 14f), 12, QuestUi.HudBeige, TextAnchor.MiddleRight, outline: true);
		_points = QuestUi.Label("StandingPoints", _panel, vector, vector, new Vector2(0f, -14f), new Vector2(120f, 13f), 11, QuestUi.Grey, TextAnchor.MiddleRight, outline: true, bold: false);
		Text[] array = new Text[2] { _level, _points };
		foreach (Text obj in array)
		{
			obj.horizontalOverflow = HorizontalWrapMode.Overflow;
			obj.verticalOverflow = VerticalWrapMode.Overflow;
		}
		Vector2 vector2 = new Vector2(0f, 1f);
		QuestUi.Box("StandingBar", _panel, vector2, vector2, new Vector2(0f, -27f), new Vector2(120f, 6f), new Color(0f, 0f, 0f, 0.6f)).raycastTarget = false;
		Image image = QuestUi.Box("StandingFill", _panel, vector2, vector2, new Vector2(1f, -28f), new Vector2(0f, 4f), new Color(0.77f, 0.5f, 0.18f, 1f));
		image.raycastTarget = false;
		_fill = image.rectTransform;
		_panel.gameObject.SetActive(value: false);
	}

	private void MakeRoom(bool show)
	{
		RectTransform crafting = _gui.m_crafting;
		if (!(crafting.Find("SBQ_Search") is RectTransform rectTransform))
		{
			return;
		}
		float width = crafting.rect.width;
		float x = rectTransform.anchoredPosition.x;
		if (show)
		{
			float num = width + _panel.anchoredPosition.x - 120f - 4f;
			float num2 = Mathf.Max(60f, num - x);
			if (rectTransform.sizeDelta.x > num2)
			{
				rectTransform.sizeDelta = new Vector2(num2, rectTransform.sizeDelta.y);
				_narrowed = true;
			}
		}
		else if (_narrowed)
		{
			rectTransform.sizeDelta = new Vector2(width - 10f - x, rectTransform.sizeDelta.y);
			_narrowed = false;
		}
	}
}
