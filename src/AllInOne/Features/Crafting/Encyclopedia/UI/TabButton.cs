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
		Loc.Changed += UpdateTabName;
		UpdateTabName();
	}

	private void LateUpdate()
	{
		// Reclaim and third-party tabs can be created or hidden after SetupCrafting.
		if (Plugin.Active && InventoryGui.instance.m_animator.GetBool("visible"))
			MainVneiHandler.Instance.UpdateTabPosition();
	}

	private void OnDestroy()
	{
		Loc.Changed -= UpdateTabName;
	}

	private void UpdateTabName()
	{
		nameText.text = Loc.T("Plugin.VNEI");
	}
}
