using System;
using System.Collections.Generic;
using System.Threading;

namespace AllInOne.InventoryFeatures.Recipes;

public static class CraftingContext
{
	public readonly struct Scope : IDisposable
	{
		private readonly int generation;

		internal Scope(int generation) => this.generation = generation;

		public void Dispose()
		{
			if (generation == _generation) Exit();
		}
	}

	private static int _activeDepth, _generation;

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
		return new Scope(_generation);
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
		Interlocked.Increment(ref _generation);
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
