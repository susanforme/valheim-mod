using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;
using VNEI.Logic;

namespace VNEI.UI;

public class ItemTypeToggle : TypeToggle, IPointerDownHandler, IEventSystemHandler
{
	public ItemType itemType;

	public int order;

	protected override void Awake()
	{
		base.Awake();
		baseUI.typeToggles.Add(this);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		baseUI.typeToggles.Remove(this);
	}

	public bool IsDisabled(ItemType type)
	{
		return !base.IsOn && type == itemType;
	}

	protected override void UpdateItemCount()
	{
		int num = Indexing.GetActiveItems().Count((KeyValuePair<string, Item> i) => i.Value.itemType == itemType);
		tooltip.m_text = Localization.instance.Localize("$vnei_items_in_category", num.ToString());
		base.IsEnabled = num > 0;
		baseUI.searchUi.UpdateFilters();
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Right)
		{
			bool flag = base.IsOn && baseUI.typeToggles.TrueForAll((ItemTypeToggle i) => !i.IsOn || i == this);
			base.IsOn = true;
			foreach (ItemTypeToggle typeToggle in baseUI.typeToggles)
			{
				if (!(typeToggle == this))
				{
					typeToggle.IsOn = flag;
				}
			}
		}
		else
		{
			base.IsOn = !base.IsOn;
		}
		baseUI.typeToggleChange?.Invoke();
	}
}
