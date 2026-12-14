using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VNEI.UI;

public class MainVneiHandler : VneiHandler
{
	private static MainVneiHandler instance;

	private BaseUI baseUI;

	private Button vneiTab;

	private readonly List<Button> otherButtons = new List<Button>();

	public static MainVneiHandler Instance => instance ?? (instance = new MainVneiHandler());

	public bool VneiTabActive { get; private set; }

	internal void Close()
	{
		if (VneiTabActive && InventoryGui.instance && vneiTab)
		{
			SetTabInactive();
			InventoryGui.instance.m_tabCraft.onClick.Invoke();
		}
		VneiTabActive = false;
		foreach (var button in otherButtons)
			if (button) button.onClick.RemoveListener(SetTabInactive);
		otherButtons.Clear();
		if (vneiTab)
		{
			vneiTab.gameObject.SetActive(false);
			Object.Destroy(vneiTab.gameObject);
		}
		if (baseUI)
		{
			baseUI.gameObject.SetActive(false);
			Object.Destroy(baseUI.gameObject);
		}
		baseUI = null;
		vneiTab = null;
	}

	public BaseUI GetBaseUI()
	{
		return CreateBaseUI();
	}

	public Button GetTabButton(bool forceRecreate = false)
	{
		if (!InventoryGui.instance)
		{
			return null;
		}
		if ((bool)vneiTab)
		{
			if (!forceRecreate)
			{
				return vneiTab;
			}
			Object.Destroy(vneiTab.gameObject);
			vneiTab = null;
		}
		if (!vneiTab)
		{
			Button tabUpgrade = InventoryGui.instance.m_tabUpgrade;
			vneiTab = Object.Instantiate(tabUpgrade, tabUpgrade.transform.parent);
			vneiTab.gameObject.SetActive(value: true);
			vneiTab.gameObject.AddComponent<TabButton>();
			vneiTab.transform.SetSiblingIndex(vneiTab.transform.parent.childCount - 2);
			vneiTab.name = "VNEI";
			vneiTab.onClick = new Button.ButtonClickedEvent();
			vneiTab.onClick.AddListener(SetTabActive);
			vneiTab.interactable = true;
		}
		if (!Plugin.AttachToCrafting()) vneiTab.gameObject.SetActive(false);
		return vneiTab;
	}

	public BaseUI CreateBaseUI(bool forceRecreate = false)
	{
		if (!InventoryGui.instance)
		{
			return null;
		}
		if ((bool)baseUI)
		{
			if (!forceRecreate)
			{
				return baseUI;
			}
			Object.Destroy(baseUI.gameObject);
			baseUI = null;
		}
		if (!baseUI)
		{
			baseUI = BaseUI.CreateBaseUI(canBeHidden: true, !Plugin.AttachToCrafting(), !Plugin.AttachToCrafting());
			if (Plugin.AttachToCrafting())
			{
				RectTransform rectTransform = (RectTransform)InventoryGui.instance.m_inventoryRoot.Find("Crafting");
				RectTransform rectTransform2 = (RectTransform)baseUI.transform;
				Vector2 sizeDelta = rectTransform.sizeDelta;
				rectTransform2.SetParent(rectTransform);
				rectTransform2.anchoredPosition = new Vector2(0f, -50f);
				baseUI.SetSize(usePluginSize: false, (int)((sizeDelta.x - 10f) / 50f), (int)((sizeDelta.y - 160f) / 50f));
				baseUI.dragHandler.GetComponent<Image>().enabled = false;
				baseUI.SetVisibility(visible: false);
			}
			else
			{
				VneiTabActive = false;
			}
		}
		return baseUI;
	}

	public void UpdateOtherTabs()
	{
		otherButtons.RemoveAll((Button i) => !i);
		Button[] componentsInChildren = InventoryGui.instance.m_tabCraft.transform.parent.GetComponentsInChildren<Button>(true);
		foreach (Button button in componentsInChildren)
		{
			if (!(button == GetTabButton()) && !otherButtons.Contains(button))
			{
				button.onClick.AddListener(SetTabInactive);
				otherButtons.Add(button);
			}
		}
	}

	public void UpdateTabPosition()
	{
		if (!Plugin.AttachToCrafting()) return;
		var tab = GetTabButton().transform;
		var previous = InventoryGui.instance.m_tabCraft.transform;
		// Reclaim can be created after the encyclopedia and may be after it in sibling order.
		foreach (Transform sibling in tab.parent)
			if (sibling != tab && sibling.gameObject.activeSelf && sibling.GetComponent<Button>() &&
				sibling.localPosition.x > previous.localPosition.x) previous = sibling;
		tab.localPosition = previous.localPosition + new Vector3(107f, 0f, 0f);
	}

	public void SetTabActive()
	{
		if (!Plugin.Active || !Plugin.AttachToCrafting()) return;
		if (AllInOne.ReclaimModule.InRecycleTab)
			AllInOne.ReclaimModule.RecyclingTabButtonHolder.SetInteractable(true);
		VneiTabActive = true;
		GetTabButton().interactable = false;
		InventoryGui.instance.m_inventoryRoot.Find("Crafting/RecipeList").gameObject.SetActive(value: false);
		InventoryGui.instance.m_inventoryRoot.Find("Crafting/Decription").gameObject.SetActive(value: false);
		GetBaseUI().SetVisibility(visible: true);
		InventoryGui.instance.m_tabCraft.interactable = true;
		InventoryGui.instance.m_tabUpgrade.interactable = true;
		UpdateTabPosition();
	}

	public void SetTabInactive()
	{
		if (!VneiTabActive) return;
		VneiTabActive = false;
		GetTabButton().interactable = true;
		if (Plugin.AttachToCrafting())
		{
			GetBaseUI().SetVisibility(visible: false);
		}
		InventoryGui.instance.m_inventoryRoot.Find("Crafting/RecipeList").gameObject.SetActive(value: true);
		InventoryGui.instance.m_inventoryRoot.Find("Crafting/Decription").gameObject.SetActive(value: true);
	}
}
