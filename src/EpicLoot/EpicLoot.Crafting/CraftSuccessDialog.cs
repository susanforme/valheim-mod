using Auga;
using Common;
using EpicLoot.CraftingV2;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Crafting;

public class CraftSuccessDialog : MonoBehaviour
{
	public RectTransform Frame;

	public TMP_Text NameText;

	public TMP_Text Description;

	public Image Icon;

	public Image MagicBG;

	private AudioSource _audioSource;

	private bool _isAugaPanel;

	private static int _inputCloseFrame = -1;

	public static bool ClosedByInputJustNow
	{
		get
		{
			if (_inputCloseFrame >= 0)
			{
				return Time.frameCount - _inputCloseFrame <= 1;
			}
			return false;
		}
	}

	[UsedImplicitly]
	public void Awake()
	{
		_audioSource = gameObject.GetComponent<AudioSource>();
		if (_audioSource == null)
		{
			_audioSource = gameObject.AddComponent<AudioSource>();
			_audioSource.playOnAwake = false;
		}
		EnchantingUIController.SetupUIAudioSource(_audioSource);
	}

	[UsedImplicitly]
	public void Update()
	{
		if (ZInput.IsGamepadActive())
		{
			GamepadScroll.ApplyRightStickY(GetComponentInChildren<Scrollbar>());
		}
		if (ZInput.GetButtonDown("Inventory") || ZInput.GetButtonDown("JoyButtonB") || ZInput.GetButtonDown("JoyButtonY") || ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonA"))
		{
			ZInput.ResetButtonStatus("JoyButtonA");
			ZInput.ResetButtonStatus("JoyButtonB");
			_inputCloseFrame = Time.frameCount;
			Close();
		}
	}

	public void Show(ItemDrop.ItemData item)
	{
		gameObject.SetActive(value: true);
		Color color = (item.IsMagic() ? item.GetRarityColor() : Color.white);
		if (MagicBG != null)
		{
			MagicBG.enabled = item.IsMagic();
			MagicBG.color = color;
		}
		if (EpicLoot.HasAuga && _isAugaPanel)
		{
			Auga.API.ComplexTooltip_SetItem(gameObject, item);
		}
		if (NameText != null)
		{
			NameText.enabled = true;
			NameText.text = Localization.instance.Localize(item.GetDecoratedName());
		}
		if (Description != null)
		{
			Description.enabled = true;
			Description.text = Localization.instance.Localize(item.GetTooltip());
			MagicTextShimmer.Ensure(Description);
		}
		if (Icon != null)
		{
			Icon.enabled = true;
			Icon.sprite = item.GetIcon();
		}
		if (item.IsMagic())
		{
			_audioSource.PlayOneShot(EpicLoot.GetMagicItemDropSFX(item.GetRarity()));
		}
		RarityRevealFlare.Play(Frame, MagicEffectRarity.GetBestTier(item.GetMagicItem()));
	}

	public void Close()
	{
		gameObject.SetActive(value: false);
	}

	public static ScrollRect ConvertToScrollingDescription(TMP_Text recipeDesc, Transform parent)
	{
		recipeDesc.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		recipeDesc.fontSize = 18f;
		recipeDesc.rectTransform.anchorMin = new Vector2(0f, 1f);
		recipeDesc.rectTransform.anchorMax = new Vector2(1f, 1f);
		recipeDesc.rectTransform.pivot = new Vector2(0f, 1f);
		recipeDesc.textWrappingMode = TextWrappingModes.Normal;
		recipeDesc.overflowMode = TextOverflowModes.Overflow;
		recipeDesc.rectTransform.anchoredPosition = new Vector2(4f, 4f);
		recipeDesc.raycastTarget = false;
		GameObject gameObject = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.SetSiblingIndex(0);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(11f, -74f);
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 330f);
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 300f);
		gameObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.2f);
		GameObject gameObject2 = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform rectTransform2 = (RectTransform)gameObject2.transform;
		rectTransform2.anchorMin = new Vector2(0f, 0f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.sizeDelta = new Vector2(0f, 0f);
		recipeDesc.transform.SetParent(rectTransform2, worldPositionStays: false);
		ScrollRect component = gameObject.GetComponent<ScrollRect>();
		component.viewport = rectTransform2;
		component.content = recipeDesc.rectTransform;
		component.horizontal = false;
		component.vertical = true;
		component.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		component.scrollSensitivity = 100f;
		component.inertia = false;
		component.movementType = ScrollRect.MovementType.Clamped;
		component.onValueChanged.RemoveAllListeners();
		Scrollbar newScrollbar = Object.Instantiate(InventoryGui.instance.m_recipeListScroll, gameObject.transform);
		newScrollbar.size = 0.4f;
		component.onValueChanged.AddListener((Vector2 _) =>
		{
			newScrollbar.size = 0.4f;
		});
		component.verticalScrollbar = newScrollbar;
		return component;
	}

	public static CraftSuccessDialog CreateAuga(Transform parent)
	{
		GameObject gameObject = Auga.API.Workbench_CreateNewResultsPanel();
		if (gameObject == null)
		{
			return null;
		}
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.name = "CraftingSuccessDialog";
		CraftSuccessDialog craftSuccessDialog = gameObject.AddComponent<CraftSuccessDialog>();
		craftSuccessDialog._isAugaPanel = true;
		craftSuccessDialog.NameText = gameObject.transform.Find("Topic")?.GetComponent<TMP_Text>();
		craftSuccessDialog.Frame = (RectTransform)gameObject.transform;
		RectTransform frame = craftSuccessDialog.Frame;
		RectTransform frame2 = craftSuccessDialog.Frame;
		Vector2 vector = (craftSuccessDialog.Frame.anchorMax = new Vector2(0.5f, 0.5f));
		Vector2 pivot = (frame2.anchorMin = vector);
		frame.pivot = pivot;
		craftSuccessDialog.Frame.anchoredPosition = Vector2.zero;
		Button button = gameObject.transform.Find("CloseButton")?.GetComponent<Button>();
		if (button != null)
		{
			button.onClick.AddListener(craftSuccessDialog.Close);
		}
		return craftSuccessDialog;
	}

	public static CraftSuccessDialog CreateForCurrentUI(Transform parent)
	{
		return (EpicLoot.HasAuga ? CreateAuga(parent) : null) ?? Create(parent);
	}

	public static CraftSuccessDialog Create(Transform parent)
	{
		InventoryGui instance = InventoryGui.instance;
		CraftSuccessDialog craftSuccessDialog = Object.Instantiate(instance.m_variantDialog, parent).gameObject.AddComponent<CraftSuccessDialog>();
		craftSuccessDialog.gameObject.name = "CraftingSuccessDialog";
		craftSuccessDialog.Frame = craftSuccessDialog.gameObject.transform.Find("VariantFrame").gameObject.RectTransform();
		craftSuccessDialog.Frame.gameObject.name = "Frame";
		craftSuccessDialog.Frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 380f);
		craftSuccessDialog.Frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 550f);
		craftSuccessDialog.Frame.anchoredPosition += new Vector2(20f, -270f);
		craftSuccessDialog.MagicBG = Object.Instantiate(instance.m_recipeIcon, craftSuccessDialog.Frame);
		craftSuccessDialog.MagicBG.name = "MagicItemBG";
		craftSuccessDialog.MagicBG.sprite = EpicLoot.GetMagicItemBgSprite();
		craftSuccessDialog.MagicBG.color = Color.white;
		craftSuccessDialog.NameText = Object.Instantiate(instance.m_recipeName, craftSuccessDialog.Frame);
		craftSuccessDialog.Description = Object.Instantiate(instance.m_recipeDecription, craftSuccessDialog.Frame);
		craftSuccessDialog.Description.rectTransform.anchoredPosition += new Vector2(0f, -110f);
		craftSuccessDialog.Description.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 460f);
		craftSuccessDialog.Icon = Object.Instantiate(instance.m_recipeIcon, craftSuccessDialog.Frame);
		craftSuccessDialog.NameText.enabled = true;
		craftSuccessDialog.Description.enabled = true;
		craftSuccessDialog.Icon.enabled = true;
		RectTransform rectTransform = (RectTransform)ConvertToScrollingDescription(craftSuccessDialog.Description, craftSuccessDialog.Frame).transform;
		rectTransform.SetSiblingIndex(1);
		rectTransform.anchorMin = new Vector2(0f, 0f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.offsetMin = new Vector2(10f, 20f);
		rectTransform.offsetMax = new Vector2(-10f, -80f);
		Button componentInChildren = craftSuccessDialog.gameObject.GetComponentInChildren<Button>();
		componentInChildren.onClick = new Button.ButtonClickedEvent();
		componentInChildren.onClick.AddListener(craftSuccessDialog.Close);
		Transform transform = componentInChildren.transform;
		transform.SetAsLastSibling();
		((RectTransform)transform).anchoredPosition += new Vector2(0f, -110f);
		componentInChildren.gameObject.SetActive(value: true);
		return craftSuccessDialog;
	}
}
