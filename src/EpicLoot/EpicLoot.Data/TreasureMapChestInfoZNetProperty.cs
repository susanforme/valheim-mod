using EpicLoot.Adventure;

namespace EpicLoot.Data;

internal class TreasureMapChestInfoZNetProperty : CustomZNet.ZNetProperty<TreasureMapChestInfo>
{
	public TreasureMapChestInfoZNetProperty(string key, ZNetView zNetView, TreasureMapChestInfo defaultValue)
		: base(key, zNetView, defaultValue)
	{
	}

	public override TreasureMapChestInfo Get()
	{
		if (!ZdoPackedData.TryDecode(zNetView.GetZDO().GetByteArray(Key), TreasureMapChestInfo.FromPackage, out var value))
		{
			return new TreasureMapChestInfo();
		}
		return value;
	}

	protected override void SetValue(TreasureMapChestInfo value)
	{
		zNetView.GetZDO().Set(Key, ZdoPackedData.Encode(value.ToPackage));
	}
}
