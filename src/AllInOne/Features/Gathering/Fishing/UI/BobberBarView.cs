using AllInOne.Angling;
using AllInOne.Angling.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Angling.UI;

public class BobberBarView : MonoBehaviour
{
	public static string[] TreasureIconItems = new string[4] { "Coins", "Amber", "Ruby", "AmberPearl" };

	public static string[] PanelSprites = new string[4] { "woodpanel_512x512", "panel_bkg_128_transparent", "panel_bkg_128", "panel_bkg" };

	public static string[] BorderSprites = new string[2] { "panel_border_128", "panel_border_bw_128" };

	public static string[] SunkenSprites = new string[3] { "InputFieldBackground", "item_background_sunken", "item_background" };

	private const float FrameWidth = 108f;

	private const float FramePadding = 12f;

	private const float TrackX = 14f;

	private const float TrackWidth = 48f;

	private const float BarWidth = 36f;

	private const float MeterX = 74f;

	private const float MeterWidth = 20f;

	private const float MarkerSize = 40f;

	private const float MarkerCenterOffset = 24f;

	private const float ChestMeterWidth = 40f;

	private const float ChestMeterHeight = 8f;

	private const float ScreenOffsetX = 0.104f;

	private const float ScreenOffsetY = -0.139f;

	private const float ResultShakeSeconds = 0.5f;

	private const float FadeSeconds = 0.25f;

	private const float PerfectFadeSeconds = 0.7f;

	private const float BorderThickness = 2f;

	private const float SliceShrink = 2f;

	private static readonly Color BorderColor = new Color(0.55f, 0.45f, 0.3f, 0.55f);

	private static readonly Color FrameBackColor = new Color(0f, 0f, 0f, 0.85f);

	private static readonly Color ChannelColor = new Color(0.04f, 0.05f, 0.07f, 0.85f);

	private static readonly Color BarColor = new Color(0.33f, 0.85f, 0.36f, 0.85f);

	private static readonly Color MeterBackColor = new Color(0.03f, 0.04f, 0.05f, 0.9f);

	private static readonly Color ChestMeterBackColor = new Color(0.41f, 0.41f, 0.41f, 0.5f);

	private static readonly Color ChestMeterColor = new Color(1f, 0.65f, 0f, 1f);

	private static readonly Color TreasureColor = new Color(0.93f, 0.78f, 0.31f, 1f);

	private static readonly Color LunkerColor = new Color(1f, 0.85f, 0.45f, 1f);

	private static readonly Color EmptyColor = new Color(0.92f, 0.24f, 0.2f, 1f);

	private static readonly Color FullColor = new Color(0.34f, 0.92f, 0.36f, 1f);

	private static BobberBarView? instance;

	private static Sprite? treasureIcon;

	private RectTransform frame;

	private RectTransform track;

	private RectTransform bar;

	private RectTransform fish;

	private RectTransform treasure;

	private RectTransform chestMeter;

	private RectTransform chestFill;

	private RectTransform catchMeter;

	private RectTransform catchFill;

	private Image catchFillImage;

	private Image fishImage;

	private Image treasureImage;

	private CanvasGroup perfectBadge;

	private GameObject lunkerBadge;

	private GameObject tutorial;

	private Text tutorialText;

	private CanvasGroup group;

	private BobberBarAudio audio;

	private float scale;

	private float trackPixels;

	private Vector2 anchor;

	private float outroTimer;

	private float perfectAlpha;

	private bool chestShown;

	private bool chestMeterShown;

	public static void Show(FishingSession session)
	{
		if (!UIRoot.IsReady)
		{
			FishingModule.Log.LogWarning("GUI root isn't up yet, running this catch without a bar.");
			return;
		}
		if ((object)instance == null)
		{
			instance = Build();
		}
		instance.gameObject.SetActive(value: true);
		instance.fishImage.sprite = session.Icon;
		instance.fishImage.color = ((session.Icon == null) ? TreasureColor : (session.Lunker ? LunkerColor : Color.white));
		instance.lunkerBadge.SetActive(session.Lunker);
		instance.DressTreasure();
		instance.chestShown = false;
		instance.chestMeterShown = false;
		instance.treasure.gameObject.SetActive(value: false);
		instance.chestMeter.gameObject.SetActive(value: false);
		instance.perfectBadge.gameObject.SetActive(value: true);
		instance.perfectAlpha = 1f;
		instance.perfectBadge.alpha = 1f;
		instance.outroTimer = 0f;
		instance.group.alpha = 1f;
		instance.DressTutorial(session);
		instance.Layout(session.Bar);
		instance.audio.Begin();
	}

	public static void Finish(BarResult result, bool perfect)
	{
		if (!(instance == null))
		{
			if (result == BarResult.Running)
			{
				Hide();
				return;
			}
			instance.outroTimer = 0.75f;
			instance.perfectBadge.alpha = ((result == BarResult.Caught && perfect) ? 1f : 0f);
			instance.tutorial.SetActive(value: false);
			instance.audio.Finish(result, perfect);
		}
	}

	public static void Hide()
	{
		if (instance != null)
		{
			instance.audio.Stop();
			instance.outroTimer = 0f;
			instance.gameObject.SetActive(value: false);
		}
	}

	private void Update()
	{
		if (outroTimer > 0f)
		{
			Outro();
			return;
		}
		FishingSession active = FishingSession.Active;
		if (active == null)
		{
			Hide();
			return;
		}
		BobberBar bobberBar = active.Bar;
		float value = FishingModule.shakeStrength.Value;
		bar.anchoredPosition = new Vector2(0f, (0f - bobberBar.BarPosition) * scale) + (bobberBar.FishInBar ? Vector2.zero : Jitter(value));
		fish.anchoredPosition = new Vector2(0f, (0f - (bobberBar.FishPosition + 24f)) * scale) + (bobberBar.FishInBar ? Jitter(value) : Vector2.zero);
		catchFill.sizeDelta = new Vector2(0f, trackPixels * bobberBar.Progress);
		catchFillImage.color = Color.Lerp(EmptyColor, FullColor, bobberBar.Progress);
		float num = (bobberBar.Perfect ? 1f : Mathf.Max(0f, perfectAlpha - Time.deltaTime / 0.7f));
		if (!Mathf.Approximately(num, perfectAlpha))
		{
			perfectAlpha = num;
			perfectBadge.alpha = num;
		}
		audio.Track(bobberBar);
		if (bobberBar.HasTreasure)
		{
			bool treasureVisible = bobberBar.TreasureVisible;
			bool flag = bobberBar.TreasureInBar && !bobberBar.TreasureCaught;
			if (treasureVisible != chestShown)
			{
				chestShown = treasureVisible;
				treasure.gameObject.SetActive(treasureVisible);
			}
			treasure.anchoredPosition = new Vector2(0f, (0f - (bobberBar.TreasurePosition + 24f)) * scale) + (flag ? Jitter(value * 2f) : Vector2.zero);
			treasure.localScale = Vector3.one * Mathf.Max(0.01f, bobberBar.TreasureScale);
			bool flag2 = treasureVisible && bobberBar.TreasureProgress > 0f && !bobberBar.TreasureCaught;
			if (flag2 != chestMeterShown)
			{
				chestMeterShown = flag2;
				chestMeter.gameObject.SetActive(flag2);
			}
			chestMeter.anchoredPosition = new Vector2(0f, (0f - bobberBar.TreasurePosition) * scale);
			chestFill.offsetMax = new Vector2(-40f * scale * (1f - bobberBar.TreasureProgress), 0f);
		}
	}

	private void Outro()
	{
		outroTimer -= Time.deltaTime;
		if (outroTimer <= 0f)
		{
			Hide();
			return;
		}
		RectTransform obj = (RectTransform)base.transform;
		bool flag = outroTimer > 0.25f;
		obj.anchoredPosition = anchor + (flag ? Jitter(FishingModule.shakeStrength.Value) : Vector2.zero);
		group.alpha = (flag ? 1f : (outroTimer / 0.25f));
	}

	private void DressTreasure()
	{
		if ((object)treasureIcon == null)
		{
			treasureIcon = FindTreasureIcon();
		}
		treasureImage.sprite = treasureIcon;
		treasureImage.color = ((treasureIcon == null) ? TreasureColor : Color.white);
	}

	private void DressTutorial(FishingSession session)
	{
		bool flag = FishingModule.tutorial.Value switch
		{
			FishingModule.TutorialMode.Always => true,
			FishingModule.TutorialMode.Beginner => session.SkillLevel < FishingModule.beginnerSkillLevel.Value,
			_ => false,
		};
		tutorial.SetActive(flag);
		if (flag)
		{
			tutorialText.text = Localization.instance.Localize("[<color=yellow><b>$KEY_Block</b></color>] $hooked_tut_raise\n$hooked_tut_lower\n\n<color=#7ACC5E>$hooked_tut_keep</color>\n<color=#FFA13C>$hooked_tut_perfect</color>");
		}
	}

	private static Sprite? FindTreasureIcon()
	{
		if (ObjectDB.instance == null)
		{
			return null;
		}
		string[] treasureIconItems = TreasureIconItems;
		foreach (string text in treasureIconItems)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(text);
			if ((object)itemPrefab != null)
			{
				ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
				if ((object)component != null)
				{
					return component.m_itemData.GetIcon();
				}
			}
		}
		return null;
	}

	private static Vector2 Jitter(float strength)
	{
		if (!(strength <= 0f))
		{
			return new Vector2(Random.Range(0f - strength, strength), Random.Range(0f - strength, strength));
		}
		return Vector2.zero;
	}

	private void Layout(BobberBar model)
	{
		float b = (float)Screen.height / 616f;
		scale = Mathf.Min(FishingModule.uiScale.Value, b);
		trackPixels = 568f * scale;
		RectTransform obj = (RectTransform)base.transform;
		bool flag = FishingModule.uiAnchor.Value == FishingModule.BarAnchor.Left;
		Vector2 anchorMin = (obj.anchorMax = new Vector2(0.5f, 0.5f));
		obj.anchorMin = anchorMin;
		obj.pivot = new Vector2(0.5f, 0.5f);
		obj.sizeDelta = new Vector2(108f * scale, trackPixels + 24f * scale);
		anchor = new Vector2((flag ? (-1f) : 1f) * 0.104f * (float)Screen.width + FishingModule.uiOffsetX.Value, -0.139f * (float)Screen.height + FishingModule.uiOffsetY.Value);
		obj.anchoredPosition = anchor;
		Column(frame, 0f, 108f * scale, 0f);
		Column(track, 14f * scale, 48f * scale, 12f * scale);
		Column(catchMeter, 74f * scale, 20f * scale, 12f * scale);
		bar.sizeDelta = new Vector2(36f * scale, model.BarHeight * scale);
		treasure.sizeDelta = new Vector2(40f * scale, 40f * scale);
		chestMeter.sizeDelta = new Vector2(40f * scale, 8f * scale);
		float num = 40f * FishingModule.fishIconScale.Value * scale;
		fish.sizeDelta = new Vector2(num, num);
		RectTransform obj2 = (RectTransform)perfectBadge.transform;
		obj2.anchoredPosition = new Vector2(54f * scale, 0.6f);
		obj2.sizeDelta = new Vector2(108f * scale, 28f);
		RectTransform obj3 = (RectTransform)lunkerBadge.transform;
		obj3.anchoredPosition = new Vector2(54f * scale, -0.6f);
		obj3.sizeDelta = new Vector2(108f * scale, 28f);
		RectTransform obj4 = (RectTransform)tutorial.transform;
		anchorMin = (obj4.anchorMin = (obj4.anchorMax = new Vector2(flag ? 1f : 0f, 0.5f)));
		obj4.pivot = new Vector2(flag ? 0f : 1f, 0.5f);
		obj4.anchoredPosition = new Vector2(flag ? 16f : (-16f), 0f);
		UILayout.ClampToCanvas(obj4);
	}

	private static BobberBarView Build()
	{
		GameObject gameObject = new GameObject("Hooked_BobberBar", typeof(RectTransform));
		gameObject.transform.SetParent(UIRoot.Front, worldPositionStays: false);
		BobberBarView bobberBarView = gameObject.AddComponent<BobberBarView>();
		bobberBarView.group = gameObject.AddComponent<CanvasGroup>();
		bobberBarView.group.interactable = false;
		bobberBarView.group.blocksRaycasts = false;
		bobberBarView.audio = new BobberBarAudio(gameObject);
		bobberBarView.frame = Plate("Frame", gameObject.transform);
		Styler.Lit(bobberBarView.frame.gameObject);
		bobberBarView.track = Sunken("Track", bobberBarView.frame).rectTransform;
		bobberBarView.bar = Marker("Bar", bobberBarView.track, BarColor, centered: false);
		bobberBarView.chestMeter = Marker("ChestMeter", bobberBarView.track, ChestMeterBackColor, centered: false);
		bobberBarView.chestFill = Rect("Fill", bobberBarView.chestMeter, ChestMeterColor).rectTransform;
		Stretch(bobberBarView.chestFill);
		bobberBarView.treasure = Marker("Treasure", bobberBarView.track, TreasureColor, centered: true);
		bobberBarView.treasureImage = bobberBarView.treasure.GetComponent<Image>();
		bobberBarView.treasureImage.preserveAspect = true;
		bobberBarView.fish = Marker("Fish", bobberBarView.track, Color.white, centered: true);
		bobberBarView.fishImage = bobberBarView.fish.GetComponent<Image>();
		bobberBarView.fishImage.preserveAspect = true;
		bobberBarView.catchMeter = Sunken("CatchMeter", bobberBarView.frame).rectTransform;
		bobberBarView.catchFill = Rect("Fill", bobberBarView.catchMeter, Color.white).rectTransform;
		bobberBarView.catchFill.anchorMin = new Vector2(0f, 0f);
		bobberBarView.catchFill.anchorMax = new Vector2(1f, 0f);
		bobberBarView.catchFill.pivot = new Vector2(0.5f, 0f);
		bobberBarView.catchFill.anchoredPosition = Vector2.zero;
		bobberBarView.catchFill.sizeDelta = Vector2.zero;
		bobberBarView.catchFillImage = bobberBarView.catchFill.GetComponent<Image>();
		RectTransform rectTransform = Badge("PerfectBadge", gameObject.transform, "$hooked_perfect", GameColors.Orange, new Vector2(0f, 1f), new Vector2(0.5f, 0f));
		bobberBarView.perfectBadge = rectTransform.gameObject.AddComponent<CanvasGroup>();
		bobberBarView.lunkerBadge = Badge("LunkerBadge", gameObject.transform, "$hooked_lunker", LunkerColor, new Vector2(0f, 0f), new Vector2(0.5f, 1f)).gameObject;
		RectTransform rectTransform2 = Plate("Tutorial", gameObject.transform);
		Styler.Lit(rectTransform2.gameObject);
		rectTransform2.sizeDelta = new Vector2(270f, 170f);
		bobberBarView.tutorial = rectTransform2.gameObject;
		bobberBarView.tutorialText = UIFactory.Text("Text", rectTransform2, "", TextRole.Label, 16, TextAnchor.MiddleLeft);
		bobberBarView.tutorialText.raycastTarget = false;
		Skin.Outline(bobberBarView.tutorialText.gameObject);
		Stretch(bobberBarView.tutorialText.rectTransform, 18f);
		return bobberBarView;
	}

	private static RectTransform Badge(string name, Transform parent, string key, Color color, Vector2 anchor, Vector2 pivot)
	{
		RectTransform rectTransform = Plate(name, parent);
		Vector2 anchorMin = (rectTransform.anchorMax = anchor);
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = pivot;
		Text text = UIFactory.Text("Text", rectTransform, Localization.instance.Localize(key), TextRole.Title, 20, TextAnchor.MiddleCenter);
		text.color = color;
		text.raycastTarget = false;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		Skin.Outline(text.gameObject);
		Stretch(text.rectTransform);
		return rectTransform;
	}

	internal static RectTransform Plate(string name, Transform parent)
	{
		Image image = Rect(name, parent, FrameBackColor);
		if (name == "Frame")
		{
			Skinned(image, PanelSprites, Color.white);
			return image.rectTransform;
		}
		Image image2 = Rect("Border", image.transform, BorderColor);
		Skinned(image2, BorderSprites, Color.white);
		Stretch(image2.rectTransform);
		return image.rectTransform;
	}

	private static Image Sunken(string name, Transform parent)
	{
		Image image = Rect(name, parent, ChannelColor);
		Skinned(image, SunkenSprites);
		return image;
	}

	private static void Skinned(Image image, string[] candidates, Color? tint = null)
	{
		Sprite sprite = GameAssets.FirstSprite(candidates);
		if ((object)sprite != null)
		{
			image.sprite = sprite;
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = 2f;
			if (tint.HasValue)
			{
				Color valueOrDefault = tint.GetValueOrDefault();
				image.color = valueOrDefault;
			}
		}
	}

	private static Image Rect(string name, Transform parent, Color color)
	{
		GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		obj.transform.SetParent(parent, worldPositionStays: false);
		Image component = obj.GetComponent<Image>();
		component.color = color;
		component.material = null;
		component.raycastTarget = false;
		return component;
	}

	private static RectTransform Marker(string name, Transform parent, Color color, bool centered)
	{
		RectTransform rectTransform = Rect(name, parent, color).rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 1f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, centered ? 0.5f : 1f);
		return rectTransform;
	}

	internal static void Stretch(RectTransform rect, float inset = 0f)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = new Vector2(inset, inset);
		rect.offsetMax = new Vector2(0f - inset, 0f - inset);
	}

	private static void Column(RectTransform rect, float offsetX, float width, float inset)
	{
		rect.anchorMin = new Vector2(0f, 0f);
		rect.anchorMax = new Vector2(0f, 1f);
		rect.pivot = new Vector2(0f, 0.5f);
		rect.sizeDelta = new Vector2(width, (0f - inset) * 2f);
		rect.anchoredPosition = new Vector2(offsetX, 0f);
	}
}
