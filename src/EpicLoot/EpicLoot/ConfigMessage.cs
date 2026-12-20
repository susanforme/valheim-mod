using EpicLoot.Config;

namespace EpicLoot;

public sealed class ConfigMessage : MessagePanelBase
{
	public override void OnAcceptClick()
	{
		ConfigVersionManager.BackupAndResetOutdatedConfigs();
		Close();
	}

	public override void OnDenyClick()
	{
		ConfigVersionManager.DeclineOutdatedConfigs();
		Close();
	}
}
