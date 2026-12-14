using System;
using System.Linq;
using UnityEngine;
using VNEI.Logic;

namespace VNEI.UI;

public class SelectUI : MonoBehaviour
{
	private Action<string> onSelectCallback;

	public static SelectUI CreateSelection(Transform parent, Action<string> onSelect, Vector2 anchoredPosition, ItemType[] activeTypes = null, int itemsX = 6, int itemsY = 4)
	{
		BaseUI baseUI = BaseUI.CreateBaseUI();
		SelectUI selectUI = baseUI.gameObject.AddComponent<SelectUI>();
		selectUI.transform.SetParent(parent, false);
		((RectTransform)selectUI.transform).anchoredPosition = anchoredPosition;
		baseUI.SetSize(usePluginSize: false, itemsX, itemsY);
		if (activeTypes != null)
		{
			foreach (ItemTypeToggle typeToggle in baseUI.typeToggles)
			{
				typeToggle.IsOn = Enumerable.Contains(activeTypes, typeToggle.itemType);
			}
		}
		baseUI.searchUi.UpdateSearch(recalculateActive: true);
		if (!Indexing.HasIndexed())
		{
			Log.LogWarning("Items not ready, returning empty");
			selectUI.SelectItem(null);
		}
		selectUI.onSelectCallback = onSelect;
		SelectUI selectUI2 = selectUI;
		selectUI2.onSelectCallback = (Action<string>)Delegate.Combine(selectUI2.onSelectCallback, (Action<string>)delegate
		{
			UnityEngine.Object.Destroy(selectUI.gameObject);
		});
		return selectUI;
	}

	public void SelectItem(Item item)
	{
		onSelectCallback?.Invoke(item?.internalName ?? string.Empty);
	}
}
