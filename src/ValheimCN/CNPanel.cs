using System;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCN;

internal sealed class CNPanel : MonoBehaviour
{
	internal enum Tab
	{
		Localized,
		Inactive,
		Request
	}

	private const float PanelWFrac = 0.569f;

	private const float PanelHFrac = 0.716f;

	private const float PanelY = 20f;

	private const float TabLeft = -80f;

	private const float TabTop = -23f;

	private const float TabH = 37f;

	private const float TabGap = 7f;

	private const float TabPadX = 36f;

	private const float TabMinW = 104f;

	private const int TabFontSize = 16;

	private const float ContentLeft = 82f;

	private const float ContentRight = 30f;

	private const float ContentTop = 44f;

	private const float BottomMargin = 20f;

	private const float ButtonH = 36f;

	private const float PublishBtnW = 118f;

	private const string PublishUrl = "https://thunderstore.io/c/valheim/p/Catnip_1/ValheimCN/";

	internal static bool Opened;

	private RectTransform _content;

	private Button[] _tabs;

	private Text[] _tabTexts;

	private Tab _current;

	private int _shownActive = -1;

	private Text _title;

	private float _restoreTitleAt;

	private const string TitleText = "英灵神殿汉化MOD合集";

	private static Canvas _overlay;

	private static CanvasScaler _overlayScaler;

	private const int OverlaySortingOrder = 30000;

	private static readonly Vector2 RefResolution = new Vector2(1920f, 1080f);

	private static CNPanel Instance;

	internal static bool IsOpen => Opened;

	internal static void Toggle()
	{
		if (Opened)
		{
			Close();
		}
		else
		{
			Open();
		}
	}

	private static Canvas EnsureOverlayCanvas()
	{
		if (_overlay != null)
		{
			return _overlay;
		}
		GameObject gameObject = new GameObject("ValheimCN_Canvas");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 30000;
		CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = RefResolution;
		canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		canvasScaler.matchWidthOrHeight = 0.5f;
		gameObject.AddComponent<GraphicRaycaster>();
		_overlay = canvas;
		_overlayScaler = canvasScaler;
		return _overlay;
	}

	private static void CanvasUnits(out float w, out float h)
	{
		float num = Mathf.Max(1f, Screen.width);
		float num2 = Mathf.Max(1f, Screen.height);
		if (_overlayScaler == null || _overlayScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
		{
			w = num;
			h = num2;
			return;
		}
		Vector2 vector = _overlayScaler.referenceResolution;
		if (vector.x <= 1f || vector.y <= 1f)
		{
			vector = RefResolution;
		}
		float t = Mathf.Clamp01(_overlayScaler.matchWidthOrHeight);
		float num3 = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(num / vector.x, 2f), Mathf.Log(num2 / vector.y, 2f), t));
		if (num3 <= 0.0001f)
		{
			w = vector.x;
			h = vector.y;
		}
		else
		{
			w = num / num3;
			h = num2 / num3;
		}
	}

	internal static void Open()
	{
		if (!Opened)
		{
			LocEngine.RefreshActiveStateNow();
			Canvas canvas = EnsureOverlayCanvas();
			if (!(canvas == null))
			{
				GameObject gameObject = new GameObject("ValheimCN_Panel", typeof(RectTransform));
				RectTransform rectTransform = (RectTransform)gameObject.transform;
				rectTransform.SetParent(canvas.transform, worldPositionStays: false);
				rectTransform.localScale = Vector3.one;
				rectTransform.localRotation = Quaternion.identity;
				rectTransform.localPosition = Vector3.zero;
				UICore.Stretch(rectTransform, 0f, 0f, 0f, 0f);
				rectTransform.SetAsLastSibling();
				CanvasUnits(out var w, out var h);
				gameObject.AddComponent<CNPanel>().Build(w, h);
			}
		}
	}

	internal static void Close()
	{
		if (Instance != null)
		{
			UnityEngine.Object.Destroy(Instance.gameObject);
		}
	}

	private void Build(float canvasW, float canvasH)
	{
		Opened = true;
		Instance = this;
		float num = canvasW * 0.569f;
		float num2 = canvasH * 0.716f;
		Image image = UICore.Box(transform, "Mask", UICore.MaskColor);
		UICore.Stretch(UICore.Rect(image.gameObject), 0f, 0f, 0f, 0f);
		image.raycastTarget = true;
		Image image2 = UICore.FramedPanel(transform, "Panel", UICore.PanelColor, new Color(0.22f, 0.58f, 0.6f, 1f));
		RectTransform rectTransform = UICore.Rect(image2.gameObject);
		rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
		rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = new Vector2(0f, 20f);
		rectTransform.sizeDelta = new Vector2(num, num2);
		rectTransform.localScale = Vector3.one;
		image2.raycastTarget = true;
		_title = UICore.Label(image2.transform, "Title", "英灵神殿汉化MOD合集", 13, UICore.AccentColor, TextAnchor.MiddleLeft);
		UICore.Place(UICore.Rect(_title.gameObject), 24f, 0f - num2 + 26f, 300f, 20f);
		BuildTabs(image2.transform);
		float h = num2 - 44f - 72f;
		GameObject gameObject = new GameObject("Content", typeof(RectTransform));
		gameObject.transform.SetParent(image2.transform, worldPositionStays: false);
		_content = UICore.Rect(gameObject);
		UICore.Place(_content, 82f, -44f, num - 82f - 30f, h);
		UICore.MakeButton(image2.transform, "关闭", num - 24f - 90f, 0f - num2 + 20f + 36f, 90f, 36f, Close);
		UICore.MakeButton(image2.transform, "重载词典", num - 24f - 90f - 8f - 118f, 0f - num2 + 20f + 36f, 118f, 36f, ReloadDicts);
		UICore.MakeButton(image2.transform, "点赞支持", num - 24f - 90f - 8f - 118f - 8f - 118f, 0f - num2 + 20f + 36f, 118f, 36f, OpenPublishSite);
		ShowTab(Tab.Localized);
	}

	private void BuildTabs(Transform parent)
	{
		string[] array = { "已汉化 MOD", "未生效", "请求汉化" };
		_tabs = new Button[array.Length];
		_tabTexts = new Text[array.Length];
		float num = 104f;
		string[] array2 = array;
		foreach (string text in array2)
		{
			num = Mathf.Max(num, MeasureTextWidth(text, 16) + 36f);
		}
		float num2 = -23f;
		for (int j = 0; j < array.Length; j++)
		{
			int index = j;
			Image image = UICore.Box(parent, "Tab" + j, UICore.TabOffColor);
			UICore.Place(UICore.Rect(image.gameObject), -80f, num2, num, 37f);
			Button button = image.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			button.onClick.AddListener(() =>
			{
				ShowTab((Tab)index);
			});
			_tabs[j] = button;
			_tabTexts[j] = UICore.Label(image.transform, "Text", array[j], 16, UICore.GrayText, TextAnchor.MiddleLeft);
			UICore.Place(UICore.Rect(_tabTexts[j].gameObject), 14f, 1f, num - 18f, 35f);
			num2 -= 44f;
		}
	}

	private static float MeasureTextWidth(string text, int fontSize)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		float num = 0f;
		foreach (char c in text)
		{
			num += ((c >= '⺀') ? 1f : 0.55f);
		}
		return num * (float)fontSize;
	}

	private void ShowTab(Tab tab)
	{
		_current = tab;
		_shownActive = LocEngine.ActiveCount;
		for (int i = 0; i < _tabs.Length; i++)
		{
			bool flag = tab == (Tab)i;
			_tabs[i].GetComponent<Image>().color = (flag ? UICore.TabOnColor : UICore.TabOffColor);
			_tabTexts[i].color = (flag ? UICore.AccentColor : UICore.GrayText);
		}
		UICore.ClearChildren(_content);
		RectTransform content = UICore.MakeScroll(_content, "Scroller");
		switch (tab)
		{
		case Tab.Localized:
			PanelTabs.BuildLocalized(content);
			break;
		case Tab.Inactive:
			PanelTabs.BuildInactive(content);
			break;
		case Tab.Request:
			PanelTabs.BuildRequest(content);
			break;
		}
	}

	private void ReloadDicts()
	{
		LocEngine.Reload();
		ShowTab(_current);
		CmStaticLocalizer.ForceListRebuild();
		if (_title != null)
		{
			_title.text = $"已重载 {LocEngine.DictCount} 份词典 / {LocEngine.EntryCount} 条译文";
			_restoreTitleAt = Time.realtimeSinceStartup + 2.5f;
		}
		ValheimCNPlugin.Log($"手动重载词典：{LocEngine.DictCount} 份，条目 {LocEngine.EntryCount} 条。");
	}

	private void OpenPublishSite()
	{
		try
		{
			Application.OpenURL("https://thunderstore.io/c/valheim/p/Catnip_1/ValheimCN/");
			ValheimCNPlugin.Log("打开发布页：https://thunderstore.io/c/valheim/p/Catnip_1/ValheimCN/");
			if (_title != null)
			{
				_title.text = "已在浏览器打开发布页";
				_restoreTitleAt = Time.realtimeSinceStartup + 2.5f;
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Log("[ValheimCN] 打开发布页失败：" + ex.Message);
			if (_title != null)
			{
				_title.text = "打开发布页失败，请手动访问 thunderstore.io";
				_restoreTitleAt = Time.realtimeSinceStartup + 4f;
			}
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Close();
		}
		if ((_current == Tab.Localized || _current == Tab.Inactive) && LocEngine.ActiveCount != _shownActive)
		{
			ShowTab(_current);
		}
		if (_restoreTitleAt > 0f && Time.realtimeSinceStartup >= _restoreTitleAt)
		{
			_restoreTitleAt = 0f;
			if (_title != null)
			{
				_title.text = "英灵神殿汉化MOD合集";
			}
		}
	}

	private void OnDestroy()
	{
		Opened = false;
		if ((object)Instance == this)
		{
			Instance = null;
		}
	}

	internal static void OpenOn(GameObject context)
	{
		Open();
	}

	internal static void ToggleOn(GameObject context)
	{
		if (Opened)
		{
			Close();
		}
		else
		{
			Open();
		}
	}
}
