using System;
using System.Collections.Generic;
using EpicLoot.Compatibility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot;

public class ItemElement : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	public static readonly List<ItemElement> elements = new List<ItemElement>();

	public Button button;

	public Image background;

	public Image selected;

	public Image MagicBG;

	public Image icon;

	public TextMeshProUGUI label;

	public UITooltip uiTooltip;

	[NonSerialized]
	public ItemDrop.ItemData _item;

	[NonSerialized]
	public MagicItem _magicItem;

	[NonSerialized]
	public string _rarityColor;

	[NonSerialized]
	public int index;

	public static implicit operator bool(ItemElement e)
	{
		return e != null;
	}

	public void Awake()
	{
		elements.Add(this);
	}

	public void OnDestroy()
	{
		elements.Remove(this);
	}

	public void SetItem(ItemDrop.ItemData item)
	{
		_item = item;
		_magicItem = item.GetMagicItem();
		_rarityColor = EpicLoot.GetRarityColor(_magicItem.Rarity);
		MagicBG.color = EpicLoot.GetRarityColorARGB(_magicItem.Rarity);
		icon.sprite = item.GetIcon();
		string text = Localization.instance.Localize(_item.GetDisplayName());
		label.text = "<color=" + _rarityColor + ">" + text + "</color>";
		uiTooltip.Set(label.text, _item.GetTooltip(), TemperPanel.Instance.tooltipAnchor);
		ItemFavorites.UpdateStar(icon, _item);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		background.color = new Color(0.625f, 0.625f, 0.625f, 1f);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		background.color = new Color(0.35f, 0.35f, 0.35f, 1f);
	}
}
