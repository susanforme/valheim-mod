using System;
using System.Runtime.Serialization;
using EpicLoot.ShardStones;

namespace EpicLoot;

[Serializable]
public class SocketedEffect
{
	public int Version = 2;

	public MagicItemEffect Effect;

	public string SourcePrefab;

	public ItemRarity SourceRarity;

	public ShardType ShardType = ShardType.None;

	public float StackMultiplier = 1f;

	private const int LegacyNone = 97;

	public SocketedEffect()
	{
	}

	public SocketedEffect(MagicItemEffect effect, string sourcePrefab, ItemRarity sourceRarity)
	{
		Effect = effect;
		SourcePrefab = sourcePrefab;
		SourceRarity = sourceRarity;
	}

	public bool IsActive()
	{
		if (Effect != null)
		{
			if (ShardType == ShardType.None)
			{
				return ShardSocketManager.RuneSocketingEnabled;
			}
			return true;
		}
		return false;
	}

	[OnDeserialized]
	private void OnDeserialized(StreamingContext context)
	{
		if (ShardType == (ShardType)97)
		{
			ShardType = ShardType.None;
		}
	}
}
