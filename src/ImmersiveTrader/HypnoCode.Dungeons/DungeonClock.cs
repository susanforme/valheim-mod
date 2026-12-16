using System;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Dungeons;

public sealed class DungeonClock : MonoBehaviour
{
	private static readonly Color Normal = new Color(1f, 0.93f, 0.78f, 1f);

	private static readonly Color Red = new Color(1f, 0.22f, 0.18f, 1f);

	private Text text;

	private GameObject canvas;

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		double num = ((localPlayer != null && ZNet.instance != null) ? DungeonGuard.SecondsLeft(localPlayer) : (-1.0));
		if (!(num >= 0.0) || localPlayer.IsDead())
		{
			if (canvas != null && canvas.activeSelf)
			{
				canvas.SetActive(value: false);
			}
		}
		else if (!(canvas == null) || Build())
		{
			if (!canvas.activeSelf)
			{
				canvas.SetActive(value: true);
			}
			int num2 = (int)Math.Ceiling(num);
			text.text = (num2 / 60).ToString("00") + ":" + (num2 % 60).ToString("00");
			text.color = ((num2 <= 300) ? Red : Normal);
		}
	}

	private bool Build()
	{
		Font font = ((GUIManager.Instance != null) ? GUIManager.Instance.AveriaSerifBold : null);
		if (font == null)
		{
			return false;
		}
		this.canvas = new GameObject("IT dung clock", typeof(RectTransform));
		this.canvas.transform.SetParent(transform, worldPositionStays: false);
		Canvas canvas = this.canvas.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 5;
		CanvasScaler canvasScaler = this.canvas.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
		canvasScaler.matchWidthOrHeight = 1f;
		GameObject gameObject = new GameObject("Time", typeof(RectTransform));
		gameObject.transform.SetParent(this.canvas.transform, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 1f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(0f, -96f);
		rectTransform.sizeDelta = new Vector2(240f, 48f);
		text = gameObject.AddComponent<Text>();
		text.font = font;
		text.fontSize = 34;
		text.alignment = TextAnchor.MiddleCenter;
		text.raycastTarget = false;
		text.color = Normal;
		Outline outline = gameObject.AddComponent<Outline>();
		outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
		outline.effectDistance = new Vector2(2f, -2f);
		return true;
	}
}
