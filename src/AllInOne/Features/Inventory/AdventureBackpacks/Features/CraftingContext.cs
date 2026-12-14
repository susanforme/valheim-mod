using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace AdventureBackpacks.Features;

public static class CraftingContext
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public readonly struct Scope : IDisposable
	{
		public void Dispose()
		{
			Exit();
		}
	}

	private static int _activeDepth = 0;

	private static readonly HashSet<string> _suppressionSources = new HashSet<string>();

	private static readonly object _suppressionLock = new object();

	public static bool IsSuppressed
	{
		get
		{
			lock (_suppressionLock)
			{
				return _suppressionSources.Count > 0;
			}
		}
	}

	public static bool IsActive
	{
		get
		{
			if (_activeDepth > 0)
			{
				return !IsSuppressed;
			}
			return false;
		}
	}

	public static Inventory ActiveBackpackInventory { get; private set; }

	public static bool CanCraftFromBackpack { get; private set; }

	public static Scope Enter()
	{
		if (Interlocked.Increment(ref _activeDepth) == 1)
		{
			ResolveActiveBackpack();
		}
		return default(Scope);
	}

	public static void Exit()
	{
		if (Interlocked.Decrement(ref _activeDepth) <= 0)
		{
			Interlocked.Exchange(ref _activeDepth, 0);
			ActiveBackpackInventory = null;
			CanCraftFromBackpack = false;
		}
	}

	public static void Reset()
	{
		Interlocked.Exchange(ref _activeDepth, 0);
		ActiveBackpackInventory = null;
		CanCraftFromBackpack = false;
	}

	public static void ResolveActiveBackpack()
	{
		if (Player.m_localPlayer != null && CraftFromBackpack.CanCraftFromBackpack(Player.m_localPlayer, out var backpackInventory))
		{
			ActiveBackpackInventory = backpackInventory;
			CanCraftFromBackpack = true;
		}
		else
		{
			ActiveBackpackInventory = null;
			CanCraftFromBackpack = false;
		}
	}

	public static void Suppress(string modIdentifier)
	{
		if (string.IsNullOrEmpty(modIdentifier))
		{
			return;
		}
		lock (_suppressionLock)
		{
			_suppressionSources.Add(modIdentifier);
		}
	}

	public static void Unsuppress(string modIdentifier)
	{
		if (string.IsNullOrEmpty(modIdentifier))
		{
			return;
		}
		lock (_suppressionLock)
		{
			_suppressionSources.Remove(modIdentifier);
		}
	}
}
