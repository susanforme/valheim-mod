using UnityEngine;
using UnityEngine.UI;

namespace VNEI.UI;

public class MainVneiHandler : VneiHandler
{
	private static MainVneiHandler instance;

	private BaseUI baseUI;

	private Button vneiTab;

	private readonly CraftingTabRow row = new();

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
		row.Clear();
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
			row.Clear();
			vneiTab.gameObject.SetActive(false);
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
				var crafting = (RectTransform)InventoryGui.instance.m_inventoryRoot.Find("Crafting");
				baseUI.AttachToPanel(crafting, PanelLayout.CraftingHeader);
				baseUI.SetVisibility(visible: false);
			}
			else
			{
				VneiTabActive = false;
			}
		}
		return baseUI;
	}

	public void UpdateTabPosition()
	{
		if (!Plugin.AttachToCrafting() || !InventoryGui.instance) return;
		row.Fit(InventoryGui.instance, GetTabButton());
	}

	internal void ReturnToCrafting(InventoryGui gui)
	{
		if (!VneiTabActive) return;
		SetTabInactive();
		// Show calls SetupCrafting next. Let vanilla populate recipes and handle
		// upgrade-only stations without invoking another click or changing focus.
		gui.m_tabCraft.interactable = false;
		gui.m_tabUpgrade.interactable = true;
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
		if (vneiTab) vneiTab.interactable = true;
		if (baseUI) baseUI.SetVisibility(visible: false);
		InventoryGui.instance.m_inventoryRoot.Find("Crafting/RecipeList").gameObject.SetActive(value: true);
		InventoryGui.instance.m_inventoryRoot.Find("Crafting/Decription").gameObject.SetActive(value: true);
	}
}
