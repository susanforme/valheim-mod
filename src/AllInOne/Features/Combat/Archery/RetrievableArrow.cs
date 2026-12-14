using UnityEngine;

namespace AllInOne.Combat;

public class RetrievableArrow : MonoBehaviour, Hoverable, Interactable
{
	public GameObject itemPrefab;

	public bool dropAsItem;
	internal bool Hit;
	internal bool Collected;

	internal bool CanCollect()
	{
		if (!AllInOne.Settings.Ready || !ArcheryModule.ConfigRetrievableArrowsEnabled.Value || Collected) return false;
		var view = GetComponent<ZNetView>();
		return !view || (view.IsValid() && view.IsOwner());
	}

	public string GetHoverName()
	{
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		return (itemDrop != null) ? itemDrop.m_itemData.m_shared.m_name : "";
	}

	public string GetHoverText()
	{
		return Localization.instance.Localize(GetHoverName() + "\n[<color=yellow><b>$KEY_Use</b></color>] $inventory_pickup");
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || itemPrefab == null || user != Player.m_localPlayer || !Hit || !CanCollect())
		{
			return false;
		}
		Player player = (Player)user;
		Collected = true;
		if (!player.GetInventory().AddItem(itemPrefab, 1))
		{
			Collected = false;
			player.Message(MessageHud.MessageType.Center, "$inventory_full");
		}
		else
		{
			player.Message(MessageHud.MessageType.TopLeft, "$msg_added " + GetHoverName());
			if (ZNetScene.instance != null)
			{
				ZNetScene.instance.Destroy(base.gameObject);
			}
			else
			{
				Object.Destroy(base.gameObject);
			}
		}
		return true;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}
}
