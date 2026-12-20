using EpicLoot.Adventure;

namespace EpicLoot.Data;

internal class BountyInfoZNetProperty : CustomZNet.ZNetProperty<BountyInfo>
{
	public BountyInfoZNetProperty(string key, ZNetView zNetView, BountyInfo defaultValue)
		: base(key, zNetView, defaultValue)
	{
	}

	public override BountyInfo Get()
	{
		if (!ZdoPackedData.TryDecode(zNetView.GetZDO().GetByteArray(Key), BountyInfo.FromPackage, out var value))
		{
			return new BountyInfo();
		}
		return value;
	}

	protected override void SetValue(BountyInfo value)
	{
		zNetView.GetZDO().Set(Key, ZdoPackedData.Encode(value.ToPackage));
	}
}
