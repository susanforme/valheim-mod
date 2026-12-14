using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;
using VNEI.Logic;

namespace VNEI.UI;

public class FavoriteTypeToggle : TypeToggle, IPointerDownHandler, IEventSystemHandler
{
	protected override void Awake()
	{
		base.Awake();
		baseUI.favoriteToggle = this;
		image.sprite = Plugin.Instance.starSprite;
		base.IsOn = false;
		Item.OnAnyFavoriteChanged += UpdateItemCount;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		Item.OnAnyFavoriteChanged -= UpdateItemCount;
	}

	protected override void UpdateItemCount()
	{
		int num = Indexing.GetActiveItems().Count((KeyValuePair<string, Item> i) => i.Value.isFavorite);
		tooltip.m_text = Localization.instance.Localize("$vnei_items_in_category", num.ToString());
		baseUI.searchUi.UpdateFilters();
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		base.IsOn = !base.IsOn;
		baseUI.typeToggleChange?.Invoke();
	}
}
