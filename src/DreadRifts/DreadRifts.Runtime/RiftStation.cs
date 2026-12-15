using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftStation : MonoBehaviour, Hoverable, Interactable
{
	public string RunId;
	public string Action;
	public string Label;
	public string GetHoverName()
	{
		return RiftLocalization.Text(Label);
	}

	public float GetHoverOffset()
	{
		return 1f;
	}

	public string GetHoverText()
	{
		return Localization.instance.Localize(Label + "⟦dr_text_214⟧");
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || user != Player.m_localPlayer || Plugin.Instance.Client.Run?.Id != RunId)
		{
			return false;
		}
		Plugin.Instance.Client.Station(Action);
		return true;
	}
}
