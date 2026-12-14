using System;

namespace Vapok.Common.Managers;

public abstract class CustomItemData
{
	private string key;

	internal WeakReference<ItemInfo> info;

	public string CustomDataKey { get; private set; }

	protected virtual bool AllowStackingIdenticalValues { get; set; }

	public string Value
	{
		get
		{
			if (!Item.m_customData.TryGetValue(CustomDataKey, out var value))
			{
				return "";
			}
			return value;
		}
		set
		{
			Item.m_customData[CustomDataKey] = value;
		}
	}

	public string Key
	{
		get
		{
			return key;
		}
		internal set
		{
			key = value;
			CustomDataKey = ItemInfo.dataKey(ItemInfo.classKey(GetType(), Key));
		}
	}

	public bool IsCloned => Info.isCloned.Contains(CustomDataKey);

	public bool IsAlive
	{
		get
		{
			ItemInfo target;
			return info.TryGetTarget(out target);
		}
	}

	public ItemDrop.ItemData Item => Info.ItemData;

	public ItemInfo Info
	{
		get
		{
			if (!info.TryGetTarget(out ItemInfo target))
			{
				return new ItemInfo(new ItemDrop.ItemData());
			}
			return target;
		}
	}

	public virtual void FirstLoad()
	{
	}

	public virtual void Load()
	{
	}

	public virtual void Save()
	{
	}

	public virtual void Unload()
	{
	}

	public virtual void Upgraded()
	{
	}

	public virtual string? TryStack(CustomItemData? data)
	{
		if (!AllowStackingIdenticalValues || !(data?.Value == Value))
		{
			return null;
		}
		return Value;
	}
}
