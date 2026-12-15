using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class FortressPylon : MonoBehaviour, Hoverable, Interactable
{
	internal FortressRuntime Root;
	public string GetHoverName()
	{
		return RiftLocalization.Text("⟦dr_fortress_pylon⟧");
	}

	public string GetHoverText()
	{
		return GetHoverName() + "\n" + RiftLocalization.Text("⟦dr_fortress_manage⟧");
	}

	public float GetHoverOffset()
	{
		return 0.5f;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || user != Player.m_localPlayer || !Root.View.IsValid())
		{
			return false;
		}
		Plugin.Instance.Client.OpenFortress(Root.Snapshot());
		return true;
	}
}
