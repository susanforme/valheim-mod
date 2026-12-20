using BepInEx.Configuration;

namespace Common;

public class ItemStatConfig
{
	public bool Configurable { get; set; } = true;

	public bool IsInt { get; set; }

	public float Default_value { get; set; }

	public float Min { get; set; }

	public float Max { get; set; } = 400f;

	public ConfigEntry<float> Cfg { get; set; }

	public ConfigEntry<int> CfgInt { get; set; }
}
