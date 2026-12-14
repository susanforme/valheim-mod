using System;
using UnityEngine;
using UnityEngine.UI;

namespace VNEI.UI;

public class MainVneiHandlerAuga : VneiHandler
{
	private static readonly Type Api = Type.GetType("Auga.API, Auga") ?? Type.GetType("Auga.API, EpicLoot");
	private const string Tab = "VNEI tab";
	internal static bool Available => Api?.GetMethod("PlayerPanel_AddTab") != null;
	public static MainVneiHandlerAuga Instance { get; } = new();
	private BaseUI baseUI;
	private object panel;

	private static object Call(string name, params object[] args) => Api.GetMethod(name).Invoke(null, args);
	private T Field<T>(string name) => (T)panel.GetType().GetField(name).GetValue(panel);

	internal void Close()
	{
		Plugin.tabName.SettingChanged -= Rename;
		if (panel != null && Field<GameObject>("TabButtonGO") is { } tab && tab)
		{
			if (Call("PlayerPanel_IsTabActive", tab) is true)
				((Button)Call("PlayerPanel_GetTabButton", 0))?.onClick.Invoke();
			tab.SetActive(false);
		}
		if (baseUI) UnityEngine.Object.Destroy(baseUI.gameObject);
		baseUI = null;
	}

	private void Rename(object sender, EventArgs args)
	{
		if (panel != null && Field<Text>("TabTitle") is { } title && title) title.text = Plugin.tabName.Value;
	}

	public BaseUI GetBaseUI() => baseUI ? baseUI : CreateBaseUI();

	public void SetTabActive()
	{
		if (panel != null && Call("PlayerPanel_IsTabActive", Field<GameObject>("TabButtonGO")) is false)
			((Button)Call("PlayerPanel_GetTabButton", Field<int>("Index"))).onClick.Invoke();
	}

	public BaseUI CreateBaseUI(bool forceRecreate = false)
	{
		if (!InventoryGui.instance) return null;
		if (baseUI && !forceRecreate) return baseUI;
		if (baseUI) Close();
		bool attach = Plugin.AttachToCrafting();
		baseUI = BaseUI.CreateBaseUI(true, !attach, !attach);
		if (!attach) return baseUI;
		if (Call("PlayerPanel_HasTab", Tab) is false)
			panel = Call("PlayerPanel_AddTab", Tab, null, Plugin.tabName.Value, new Action<int>(_ => {}));
		Field<GameObject>("TabButtonGO").SetActive(true);
		Plugin.tabName.SettingChanged += Rename;
		Rename(null, EventArgs.Empty);
		var rect = (RectTransform)Field<GameObject>("ContentGO").transform;
		var ui = (RectTransform)baseUI.transform;
		ui.SetParent(rect);
		ui.anchoredPosition = new Vector2(0, -10);
		baseUI.SetSize(false, (int)((rect.sizeDelta.x - 10) / 50), (int)((rect.sizeDelta.y - 100) / 50));
		baseUI.dragHandler.GetComponent<Image>().enabled = false;
		baseUI.SetVisibility(true);
		return baseUI;
	}
}
