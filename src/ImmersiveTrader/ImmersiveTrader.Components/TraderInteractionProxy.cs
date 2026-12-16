using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderInteractionProxy : MonoBehaviour, Hoverable, Interactable
{
	public TraderNpc? Owner;

	public string GetHoverName()
	{
		return Owner?.GetHoverName() ?? string.Empty;
	}

	public string GetHoverText()
	{
		return Owner?.GetHoverText() ?? string.Empty;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (Owner != null)
		{
			return Owner.Interact(user, hold, alt);
		}
		return false;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		if (Owner != null)
		{
			return Owner.UseItem(user, item);
		}
		return false;
	}
}
