// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Reflection;
using HarmonyLib;

namespace AllInOne;

internal static class OpenChestOwner
{
	private static AccessTools.FieldRef<InventoryGui, Container> _currentRef;

	private static AccessTools.FieldRef<InventoryGui, Inventory> _dragInvRef;

	private static AccessTools.FieldRef<Container, bool> _inUseRef;

	private static MethodInfo _useVisual;

	private static Container _held;

	internal static void OnShow()
	{
		_held = null;
	}

	internal static void Keep(InventoryGui gui)
	{
		if (gui == null || !InventoryGui.IsVisible())
		{
			_held = null;
			return;
		}
		if (_currentRef == null)
		{
			_currentRef = AccessTools.FieldRefAccess<InventoryGui, Container>("m_currentContainer");
			_dragInvRef = AccessTools.FieldRefAccess<InventoryGui, Inventory>("m_dragInventory");
			_inUseRef = AccessTools.FieldRefAccess<Container, bool>("m_inUse");
			_useVisual = AccessTools.Method(typeof(Container), "UpdateUseVisual");
		}
		Container container = _currentRef(gui);
		if (container == null)
		{
			_held = null;
		}
		else if (container.IsOwner())
		{
			if ((object)_held != container)
			{
				ForceLoad(gui, container);
				_held = container;
			}
		}
		else if (MultiUser.ChestModule.Enabled && MultiUser.ChestModule.Shareable(container))
		{
			// A shared window stays open while another player owns the container.
			_held = null;
		}
		else
		{
			if ((object)_held != container)
			{
				return;
			}
			ZNetView nView = ContainerScanner.GetNView(container);
			// Recovery may claim a genuinely orphaned box. A different owner
			// or an exclusive operation wins even if this window is still open.
			var player = Player.m_localPlayer;
			if (!player || !nView || !nView.IsValid() ||
				!MultiUser.ChestRequests.CanClaim(nView.GetZDO()) ||
				!ContainerScanner.CanAccess(container, player.GetPlayerID())) return;
			nView.ClaimOwnership();
			if (!nView.IsOwner()) return;
			ForceLoad(gui, container);
			if (_useVisual != null)
			{
				try
				{
					_useVisual.Invoke(container, null);
				}
				catch
				{
				}
			}
		}
	}

	private static void ForceLoad(InventoryGui gui, Container c)
	{
		if (_dragInvRef != null && _dragInvRef(gui) == c.GetInventory())
		{
			return;
		}
		bool flag = _inUseRef != null && _inUseRef(c);
		if (flag)
		{
			_inUseRef(c) = false;
		}
		try
		{
			ContainerScanner.Refresh(c);
		}
		finally
		{
			if (flag)
			{
				_inUseRef(c) = true;
			}
		}
	}
}

[HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
internal static class Patch_InventoryGui_UpdateContainer_Keep
{
	private static void Prefix(InventoryGui __instance)
	{
		OpenChestOwner.Keep(__instance);
	}
}

[HarmonyPatch(typeof(InventoryGui), "Show")]
internal static class Patch_InventoryGui_Show_Keep
{
	private static void Prefix()
	{
		OpenChestOwner.OnShow();
	}
}
