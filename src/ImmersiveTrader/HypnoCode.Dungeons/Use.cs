using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Use : MonoBehaviour, Hoverable, Interactable
{
	public string Title = "";

	internal Func<string> Text;

	internal Func<Humanoid, bool> OnUse;

	internal Func<Humanoid, ItemDrop.ItemData, bool> OnItem;

	public string GetHoverName()
	{
		return Title;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public string GetHoverText()
	{
		string text = ((Text != null) ? Text() : "");
		if (text.Length != 0)
		{
			return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] " + text);
		}
		return "";
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || OnUse == null)
		{
			return false;
		}
		return OnUse(user);
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		if (OnItem != null)
		{
			return OnItem(user, item);
		}
		return false;
	}

	internal static Use Make(Transform parent, string title, Vector3 localPosition, Vector3 size, Func<string> text, Func<Humanoid, bool> onUse, Func<Humanoid, ItemDrop.ItemData, bool> onItem = null)
	{
		return On(Scenery.Body("Use_" + title, parent, localPosition, size, "piece_nonsolid"), title, text, onUse, onItem);
	}

	internal static Use On(GameObject go, string title, Func<string> text, Func<Humanoid, bool> onUse, Func<Humanoid, ItemDrop.ItemData, bool> onItem = null)
	{
		Use use = go.AddComponent<Use>();
		use.Title = title;
		use.Text = text;
		use.OnUse = onUse;
		use.OnItem = onItem;
		return use;
	}

	internal static ItemDrop.ItemData Carried(Humanoid user, string prefab)
	{
		if (user == null || string.IsNullOrEmpty(prefab))
		{
			return null;
		}
		foreach (ItemDrop.ItemData allItem in user.GetInventory().GetAllItems())
		{
			if (allItem != null && allItem.m_dropPrefab != null && allItem.m_dropPrefab.name == prefab)
			{
				return allItem;
			}
		}
		return null;
	}
}
