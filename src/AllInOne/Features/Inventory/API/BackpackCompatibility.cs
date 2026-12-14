using System;
using System.Threading;
using BepInEx;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks;

// Public metadata and members retained for existing backpack integrations.
// InventoryModule owns startup, patch installation and world state.
public class AdventureBackpacks : IPluginInfo
{
	public class Waiting
	{
		public event EventHandler StatusChanged;

		public void ValheimIsAwake(bool awakeFlag)
		{
			if (awakeFlag)
			{
				this.StatusChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public static bool ValheimAwake;

	public static bool QuickDropping;

	private static bool _bypassMoveProtection;

	private static int _bypassMoveProtectionDepth;

	public static Waiting Waiter;

	public string PluginId => "vapok.mods.adventurebackpacks";

	public string DisplayName => "Adventure Backpacks";

	public string Version => "2.4.11";

	public BaseUnityPlugin Instance => AllInOne.ExtensionSettings.Host;

	public static ILogIt Log => LogManager.Log;

	public static bool BypassMoveProtection
	{
		get
		{
			if (!_bypassMoveProtection)
			{
				return _bypassMoveProtectionDepth > 0;
			}
			return true;
		}
		set
		{
			_bypassMoveProtection = value;
		}
	}

	public static ConfigSyncBase ActiveConfig { get; internal set; }

	public static void PushBypassMoveProtection()
	{
		Interlocked.Increment(ref _bypassMoveProtectionDepth);
	}

	public static void PopBypassMoveProtection()
	{
		if (_bypassMoveProtectionDepth > 0)
		{
			Interlocked.Decrement(ref _bypassMoveProtectionDepth);
		}
	}

	public void InitializeBackpacks(object send, EventArgs args) => AllInOne.BackpackRuntime.RegisterAssets();

	internal static void ResetMovement()
	{
		QuickDropping = false;
		_bypassMoveProtection = false;
		Interlocked.Exchange(ref _bypassMoveProtectionDepth, 0);
	}
}
