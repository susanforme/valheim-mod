using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Compendium;

public class MagicPages : MonoBehaviour
{
	public ExplainTextInfo ExplainPage;

	public TreasureBountyTextInfo TreasureBountyPage;

	public MagicEffectTextInfo MagicEffectsPage;

	public SetInfo SetInfos;

	public ShardStoneTextInfo ShardStonePage;

	public const int HEADER_FONT_SIZE = 40;

	public const int LARGE_FONT_SIZE = 24;

	public const int MEDIUM_FONT_SIZE = 20;

	public const int FONT_SIZE = 18;

	public MagicSearchField Search;

	public MagicCollapseButton CollapseAll;

	public static bool Collapsed;

	private const float COLLAPSE_BUTTON_WIDTH = 150f;

	private const float COLLAPSE_BUTTON_SPACING = 10f;

	public MagicTextList MagicPagesTextArea;

	public GameObject compendiumTextArea;

	[CanBeNull]
	public MagicTextElement TitleElement;

	private bool wasGlowing;

	private const float AUGA_SEARCH_BAR_HEIGHT = 32f;

	private const float AUGA_SEARCH_BAR_MARGIN = 8f;

	public static MagicPages instance;

	public float MinWidth { get; private set; }

	public float MinHeight { get; private set; }

	public bool IsReady { get; private set; }

	public void Awake()
	{
		ExplainPage = new ExplainTextInfo(Localization.instance.Localize(EpicLoot.GetMagicEffectPip(hasBeenAugmented: false) + " $mod_epicloot_me_explaintitle"));
		TreasureBountyPage = new TreasureBountyTextInfo(Localization.instance.Localize(EpicLoot.GetMagicEffectPip(hasBeenAugmented: false) + " $mod_epicloot_adventure_title"));
		MagicEffectsPage = new MagicEffectTextInfo(Localization.instance.Localize(EpicLoot.GetMagicEffectPip(hasBeenAugmented: false) + " $mod_epicloot_active_magic_effects"));
		SetInfos = new SetInfo(Localization.instance.Localize(EpicLoot.GetMagicEffectPip(hasBeenAugmented: false) + " $mod_epicloot_unique_sets"));
		ShardStonePage = new ShardStoneTextInfo(Localization.instance.Localize(EpicLoot.GetMagicEffectPip(hasBeenAugmented: false) + " $mod_epicloot_shardstones_title"));
		bool flag = base.transform.Find("TextArea") != null;
		Transform transform = (flag ? base.transform : base.transform.Find("Texts_frame"));
		Transform transform2 = ((transform != null) ? transform.Find("TextArea") : null);
		if (transform2 == null || transform2.Find("ScrollArea/Content") == null)
		{
			EpicLoot.LogWarning("Compendium: " + name + " has no TextArea/ScrollArea/Content; Epic Loot's pages are left out of it.");
			return;
		}
		instance = this;
		compendiumTextArea = transform2.gameObject;
		RectTransform component = compendiumTextArea.GetComponent<RectTransform>();
		MinWidth = component.rect.width;
		MinHeight = component.rect.height;
		if (flag)
		{
			MinWidth = ((RectTransform)transform2.Find("ScrollArea")).rect.width;
			MagicPagesTextArea = new MagicTextList(compendiumTextArea, transform);
			MagicPagesTextArea.SetTopPadding(Mathf.RoundToInt(48f));
			float num = Mathf.Max(component.rect.width - 40f, 200f);
			float width = num - 150f - 10f;
			Search = new MagicSearchField(MagicPagesTextArea.Root);
			Search.DockTop(width, 32f, 8f, -80f);
			Search.SetBackgroundColor(new Color(0f, 0f, 0f, 0.5f));
			CollapseAll = new MagicCollapseButton(MagicPagesTextArea.Root, ToggleCollapsed);
			CollapseAll.Dock(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(num / 2f - 75f, -8f));
			CollapseAll.SetSize(150f, 32f);
			CollapseAll.SetBackgroundColor(new Color(0f, 0f, 0f, 0.5f));
			Search.SetFont(MagicFontManager.GetFont(MagicFontManager.FontOptions.AveriaSerifLibre));
			Search.Input.onValueChanged.AddListener(OnSearch);
			IsReady = true;
			Reset();
			return;
		}
		Image component2 = transform.Find("Closebutton").GetComponent<Image>();
		Button component3 = component2.GetComponent<Button>();
		RectTransform component4 = component2.GetComponent<RectTransform>();
		Search = new MagicSearchField(transform);
		float num2 = 16f;
		RectTransform rectTransform = (RectTransform)transform;
		Vector2 center = rectTransform.rect.center;
		Vector3 vector = rectTransform.InverseTransformPoint(component4.TransformPoint(component4.rect.center));
		float width2 = component4.rect.width;
		float height = component4.rect.height;
		float num3 = vector.x - width2 / 2f;
		float num4 = vector.x + width2 / 2f;
		float x = rectTransform.InverseTransformPoint(component.TransformPoint(new Vector3(component.rect.xMin, 0f, 0f))).x;
		float num5 = rectTransform.rect.xMin;
		RectTransform rectTransform2 = GetComponent<TextsDialog>()?.m_listRoot;
		if (rectTransform2 != null)
		{
			RectTransform rectTransform3 = (rectTransform2.parent as RectTransform) ?? rectTransform2;
			num5 = rectTransform.InverseTransformPoint(rectTransform3.TransformPoint(new Vector3(rectTransform3.rect.xMax, 0f, 0f))).x;
		}
		float num6 = Mathf.Min(width2 * 0.6f, num3 - num5 - 2f * num2);
		float num7 = num4 + num2;
		float num8;
		if (num6 >= 90f)
		{
			num8 = num3 - num2 - num6 / 2f;
		}
		else
		{
			num6 = width2 * 0.6f;
			num8 = num4 + num2 + num6 / 2f;
			num7 = num8 + num6 / 2f + num2;
		}
		CollapseAll = new MagicCollapseButton(transform, ToggleCollapsed);
		CollapseAll.SetBackground(component2);
		CollapseAll.SetSize(num6, height);
		CollapseAll.Dock(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(num8 - center.x, vector.y - center.y));
		float num9 = Mathf.Max(x - num2 - num7, 120f);
		Search.Dock(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(num7 + num9 / 2f - center.x, vector.y - center.y));
		Search.SetSize(num9, height);
		Search.SetBackground(component2);
		Search.SetBackground(component3.spriteState.disabledSprite);
		Search.SetFont(MagicFontManager.GetFont(MagicFontManager.FontOptions.AveriaSerifLibre));
		Search.Input.onValueChanged.AddListener(OnSearch);
		MagicPagesTextArea = new MagicTextList(compendiumTextArea, transform);
		IsReady = true;
		Reset();
	}

	public void Update()
	{
		if (IsReady)
		{
			UpdateGamepadScroll();
			UpdateCollapseButton();
			if (wasGlowing && !InSearchField())
			{
				Search.EnableGlow(enable: false);
				wasGlowing = false;
			}
			else if (!wasGlowing && InSearchField())
			{
				Search.EnableGlow(enable: true);
				wasGlowing = true;
			}
		}
	}

	private void UpdateCollapseButton()
	{
		if (CollapseAll != null && CollapseAll.IsEnabled)
		{
			bool flag = ZInput.IsGamepadActive();
			CollapseAll.ShowHint(flag);
			if (flag && MagicPagesTextArea.IsEnabled && ZInput.GetButtonDown("JoyRStick"))
			{
				ToggleCollapsed();
			}
		}
	}

	public void ToggleCollapsed()
	{
		Collapsed = !Collapsed;
		CollapseAll?.SetCollapsed(Collapsed);
		MagicPagesTextArea.SetAllExpanded(!Collapsed);
	}

	private void UpdateGamepadScroll()
	{
		if (MagicPagesTextArea.IsEnabled && ZInput.IsGamepadActive())
		{
			MagicPagesTextArea.ApplyGamepadScroll();
		}
	}

	public static bool InSearchField()
	{
		if (instance == null || !instance.IsReady || instance.Search == null)
		{
			return false;
		}
		return instance.Search.Input.isFocused;
	}

	public void OnSearch(string query)
	{
		foreach (MagicTextGroup element in MagicPagesTextArea.Elements)
		{
			element.Filter(query.Trim());
		}
	}

	public void Reset()
	{
		if (IsReady)
		{
			MagicFontManager.RetryFailedLookups();
			compendiumTextArea.SetActive(value: true);
			Search.Enable(enable: false);
			CollapseAll?.Enable(enable: false);
			MagicPagesTextArea.Enable(enable: false);
			MagicPagesTextArea.Clear();
			TitleElement?.Destroy();
		}
	}

	public void OnSelectText(MagicTextInfo text)
	{
		if (IsReady)
		{
			instance = this;
			compendiumTextArea.SetActive(value: false);
			MagicPagesTextArea.Enable(enable: true);
			Search.Enable(text.ShowSearchBar);
			Search.Input.SetTextWithoutNotify(string.Empty);
			TitleElement = MagicPagesTextArea.Create(text.m_topic);
			TitleElement.SetSize(MinWidth, 100f);
			TitleElement.SetFontSize(40);
			TitleElement.SetColor(new Color(1f, 0.65f, 0.15f));
			TitleElement.SetAlignment(TextAnchor.MiddleCenter);
			text.Build(this);
			MagicPagesTextArea.ResizeOverlay();
			if (CollapseAll != null)
			{
				CollapseAll.SetCollapsed(Collapsed);
				CollapseAll.Enable(MagicPagesTextArea.HasTables);
			}
		}
	}
}
