using UnityEngine;

namespace PlanBuild.Plans;

internal class OdinLevel : MonoBehaviour, Interactable, Hoverable
{
	public string GetHoverName()
	{
		return Loc.T("OdinLevel.Level");
	}

	public string GetHoverText()
	{
		return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $valheimcn_planbuild_toggle_grid");
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		return true;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}
}
