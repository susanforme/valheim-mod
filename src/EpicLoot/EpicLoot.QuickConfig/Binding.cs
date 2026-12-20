using System;
using System.Collections.Generic;

namespace EpicLoot.QuickConfig;

internal sealed class Binding
{
	internal string Key;

	internal string DisplayName;

	internal BindingKind Kind;

	internal BindingScope Scope;

	internal float Min;

	internal float Max;

	internal float Step = 1f;

	internal Func<IList<string>> Options;

	internal Func<StagedConfig, IList<string>> KeyOptions;

	internal Func<string> Tooltip;

	internal Func<StagedConfig, bool> VisibleWhen;

	internal Func<StagedConfig, bool> EnabledWhen;

	internal Func<StagedConfig, object> Get;

	internal Action<StagedConfig, object> Set;

	internal Func<StagedConfig, string> Validate;

	internal Func<StagedConfig, string> Act;

	internal Func<StagedConfig, string> Readout;

	internal string IconKey;

	internal bool EditsFiles;

	internal string TooltipText()
	{
		try
		{
			return Tooltip?.Invoke() ?? "";
		}
		catch (Exception)
		{
			return "";
		}
	}

	internal bool IsVisible(StagedConfig staged)
	{
		try
		{
			return VisibleWhen == null || VisibleWhen(staged);
		}
		catch (Exception)
		{
			return true;
		}
	}

	internal bool IsEnabled(StagedConfig staged)
	{
		try
		{
			return EnabledWhen == null || EnabledWhen(staged);
		}
		catch (Exception)
		{
			return true;
		}
	}
}
