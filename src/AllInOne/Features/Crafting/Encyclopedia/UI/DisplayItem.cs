using System;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

public class DisplayItem : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
	private BaseUI baseUI;

	public Image image;

	public Image background;

	public Image favorite;

	public UITooltip uiTooltip;

	public Text countText;

	public Text qualityText;

	private Item item;

	private int quality;

	public static Color unknownColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);

	private void Awake()
	{
		uiTooltip.m_gamepadFocusObject = PrefabManager.Instance.GetPrefab("selected");
		background.sprite = GUIManager.Instance.GetSprite("item_background");
		Styling.ApplyText(countText, GUIManager.Instance.AveriaSerif, Color.white, 12);
		qualityText.font = GUIManager.Instance.AveriaSerifBold;
		favorite.color = GUIManager.Instance.ValheimOrange;
	}

	public void Update()
	{
		uiTooltip.m_showTimer = 1f;
	}

	public void Init(BaseUI baseUI)
	{
		this.baseUI = baseUI;
	}

	private void OnDestroy() => Unsubscribe();

	private void Unsubscribe()
	{
		if (item != null)
		{
			item.onFavoriteChanged.RemoveListener(this);
			item.onKnownChanged.RemoveListener(this);
		}
	}

	public void SetItem(Item target, int quality)
	{
		Unsubscribe();
		item = target;
		this.quality = quality;
		image.gameObject.SetActive(item != null);
		UpdateFavorite();
		UpdateIconAndTooltip();
		if (item != null)
		{
			item.onFavoriteChanged.AddListener(this, UpdateFavorite);
			item.onKnownChanged.AddListener(this, UpdateIconAndTooltip);
		}
	}

	private void UpdateIconAndTooltip(object sender, EventArgs e)
	{
		UpdateIconAndTooltip();
	}

	private void UpdateIconAndTooltip()
	{
		if (item != null)
		{
			if (item.IsKnown)
			{
				image.color = Color.white;
				image.sprite = item.GetIcon();
				uiTooltip.Set(item.preLocalizeName, item.GetTooltip(quality));
				qualityText.text = ((item.maxQuality > 1 || quality > 1) ? $"{quality}" : "");
			}
			else
			{
				image.color = unknownColor;
				image.sprite = Plugin.Instance.noIconSprite;
				uiTooltip.Set("$vnei_unknown_item", "");
				qualityText.text = "";
			}
		}
		else
		{
			image.sprite = null;
			uiTooltip.Set("", "");
			qualityText.text = "";
		}
	}

	private void UpdateFavorite()
	{
		favorite.gameObject.SetActive(item != null && item.isFavorite);
	}

	public static bool PlayerAllowsCheating()
	{
		return (bool)Player.m_localPlayer && (ZNet.instance.IsServer() || ZNet.instance.LocalPlayerIsAdminOrHost() || SynchronizationManager.Instance.PlayerIsAdmin);
	}

	public static bool WorldAllowsCheating()
	{
		return AllInOne.Encyclopedia.EncyclopediaGrant.FreeWorld;
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (!Plugin.Active || item == null || !item.IsKnown)
		{
			return;
		}
		if (baseUI.TryGetComponent<SelectUI>(out var component))
		{
			component.SelectItem(item);
		}
		else if (Plugin.cheating.Value && (PlayerAllowsCheating() || WorldAllowsCheating()) && Plugin.itemCheatHotkey.Value == (Plugin.InputButtonWrapper)eventData.button)
		{
			if ((bool)item.prefab)
			{
				CheatItem();
			}
		}
		else if (Plugin.removeRecentHotkey.Value == (Plugin.InputButtonWrapper)eventData.button)
		{
			baseUI.RemoveItemFromLastViewedQueue(item);
		}
		else
		{
			baseUI.ShowRecipe(item, trackHistory: true);
		}
	}

	private void CheatItem()
	{
		bool fullStack = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
		bool materials = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
		AllInOne.Encyclopedia.EncyclopediaGrant.Request(item.prefab, quality, fullStack, materials);
	}

	public void SetCount(string count)
	{
		countText.text = count;
		countText.gameObject.SetActive(value: true);
	}
}
