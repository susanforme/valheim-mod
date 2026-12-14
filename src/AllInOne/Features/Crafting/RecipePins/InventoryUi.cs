namespace AllInOne.RecipePins;

internal static class InventoryUi
{
	internal static bool IsInventoryShown()
	{
		var gui = InventoryGui.instance;
		return gui && (gui.m_animator ? gui.m_animator.GetBool("visible") : InventoryGui.IsVisible());
	}

	internal static bool IsBlockingInventoryPanelOpen(InventoryGui gui) =>
		(gui.m_trophiesPanel && gui.m_trophiesPanel.activeInHierarchy) ||
		(gui.m_skillsDialog && gui.m_skillsDialog.gameObject.activeInHierarchy) ||
		(gui.m_textsDialog && gui.m_textsDialog.gameObject.activeInHierarchy);
}
