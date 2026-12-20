namespace EpicLoot.Data;

internal class BoolZNetProperty : CustomZNet.ZNetProperty<bool>
{
	public BoolZNetProperty(string key, ZNetView zNetView, bool defaultValue)
		: base(key, zNetView, defaultValue)
	{
	}

	public override bool Get()
	{
		return zNetView.GetZDO().GetBool(Key, DefaultValue);
	}

	protected override void SetValue(bool value)
	{
		zNetView.GetZDO().Set(Key, value);
	}
}
