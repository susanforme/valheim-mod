using System;
using TMPro;
using UnityEngine;

namespace VNEI.UI;

public class TabButton : MonoBehaviour
{
	private TextMeshProUGUI nameText;

	public void Awake()
	{
		nameText = base.transform.Find("Text").GetComponent<TextMeshProUGUI>();
		nameText.fontSizeMax = nameText.fontSize;
		nameText.fontSizeMin = Mathf.Min(10, nameText.fontSizeMax);
		nameText.enableAutoSizing = true;
		nameText.textWrappingMode = TextWrappingModes.NoWrap;
		nameText.overflowMode = TextOverflowModes.Ellipsis;
		Plugin.tabName.SettingChanged += UpdateTabName;
		UpdateTabName(null, EventArgs.Empty);
	}

	private void LateUpdate()
	{
		// Reclaim and third-party tabs can be created or hidden after SetupCrafting.
		if (Plugin.Active && InventoryGui.instance.m_animator.GetBool("visible"))
			MainVneiHandler.Instance.UpdateTabPosition();
	}

	private void OnDestroy()
	{
		Plugin.tabName.SettingChanged -= UpdateTabName;
	}

	private void UpdateTabName(object sender, EventArgs e)
	{
		nameText.text = Plugin.tabName.Value;
	}
}
