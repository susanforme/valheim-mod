using TMPro;
using UnityEngine;

namespace VNEI.UI;

public class TabButton : MonoBehaviour
{
	private TextMeshProUGUI nameText;
	private TMP_Text craftText;

	public void Awake()
	{
		nameText = base.transform.Find("Text").GetComponent<TextMeshProUGUI>();
		craftText = InventoryGui.instance.m_tabCraft.GetComponentInChildren<TMP_Text>(true);
		nameText.enableAutoSizing = false;
		var rect = nameText.rectTransform;
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = new Vector2(4, 0);
		rect.offsetMax = new Vector2(-4, 0);
		nameText.textWrappingMode = TextWrappingModes.NoWrap;
		nameText.overflowMode = TextOverflowModes.Ellipsis;
		Loc.Changed += UpdateTabName;
		UpdateTabName();
	}

	private void LateUpdate()
	{
		// Reclaim and third-party tabs can be created or hidden after SetupCrafting.
		if (Plugin.Active && InventoryGui.instance.m_animator.GetBool("visible"))
		{
			MatchCraftSize();
			MainVneiHandler.Instance.UpdateTabPosition();
		}
	}

	private void OnDestroy()
	{
		Loc.Changed -= UpdateTabName;
	}

	private void UpdateTabName()
	{
		nameText.text = Loc.T("Plugin.VNEI");
		MatchCraftSize();
	}

	private void MatchCraftSize()
	{
		if (craftText && !Mathf.Approximately(nameText.fontSize, craftText.fontSize))
			nameText.fontSize = craftText.fontSize;
	}
}
