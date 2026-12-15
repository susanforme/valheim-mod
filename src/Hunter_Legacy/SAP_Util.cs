using System.Reflection;
using UnityEngine;
internal static class SAP_Util
{
	private static readonly BindingFlags InstAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
	private static readonly FieldInfo FI_weapon = typeof(Attack).GetField("m_weapon", InstAll);
	private static readonly FieldInfo FI_character = typeof(Attack).GetField("m_character", InstAll);
	private static readonly FieldInfo FI_ammoItem = typeof(Attack).GetField("m_ammoItem", InstAll);
	private static readonly FieldInfo FI_lastUsedAmmo = typeof(Attack).GetField("m_lastUsedAmmo", InstAll);
	public static ItemDrop.ItemData GetWeapon(Attack atk)
	{
		if (atk == null || FI_weapon == null)
		{
			return null;
		}
		try
		{
			return FI_weapon.GetValue(atk) as ItemDrop.ItemData;
		}
		catch
		{
			return null;
		}
	}

	public static Humanoid GetCharacter(Attack atk)
	{
		if (atk == null || FI_character == null)
		{
			return null;
		}
		try
		{
			return FI_character.GetValue(atk) as Humanoid;
		}
		catch
		{
			return null;
		}
	}

	public static ItemDrop.ItemData GetAmmoItem(Attack atk)
	{
		if (atk == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = null;
		if (FI_ammoItem != null)
		{
			try
			{
				itemData = FI_ammoItem.GetValue(atk) as ItemDrop.ItemData;
			}
			catch
			{
			}
		}
		if (itemData == null && FI_lastUsedAmmo != null)
		{
			try
			{
				itemData = FI_lastUsedAmmo.GetValue(atk) as ItemDrop.ItemData;
			}
			catch
			{
			}
		}
		return itemData;
	}

	public static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return null;
		}
		if (item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name;
		}
		try
		{
			ObjectDB instance = ObjectDB.instance;
			if (instance != null)
			{
				foreach (GameObject item2 in instance.m_items)
				{
					if ((bool)item2 && item2.GetComponent<ItemDrop>()?.m_itemData?.m_shared == item.m_shared)
					{
						return item2.name;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}
}
