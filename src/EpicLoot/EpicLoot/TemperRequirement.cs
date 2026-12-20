using UnityEngine;

namespace EpicLoot;

public class TemperRequirement(string prefab, int amount)
{
	private ItemDrop _item;

	public readonly string prefab = prefab;

	public readonly int amount = amount;

	public bool isValid => item != null;

	public ItemDrop item
	{
		get
		{
			if (_item != null)
			{
				return _item;
			}
			if ((bool)ObjectDB.instance)
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefab);
				if (itemPrefab == null)
				{
					return null;
				}
				if (!itemPrefab.TryGetComponent<ItemDrop>(out var component))
				{
					return null;
				}
				_item = component;
				return _item;
			}
			return null;
		}
	}

	public Piece.Requirement ToPieceRequirement()
	{
		return new Piece.Requirement
		{
			m_resItem = item,
			m_amount = amount
		};
	}
}
