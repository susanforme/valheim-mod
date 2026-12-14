using System;
using AdventureBackpacks.Extensions;
using HarmonyLib;

namespace AdventureBackpacks.Patches;

public static class ContainerPatches
{
	[HarmonyPatch(typeof(Container), "TakeAll")]
	private static class ContainerTakeAllPatch
	{
		private static bool Prefix(Container __instance, Humanoid character, ref bool __result)
		{
			AdventureBackpacks.PushBypassMoveProtection();
			if (__instance.IsBackpackProxy())
			{
				Player player = character as Player;
				if (player == null)
				{
					player = Player.m_localPlayer;
				}
				if (player != null && __instance.GetInventory() != null)
				{
					player.GetInventory().MoveAll(__instance.GetInventory());
				}
				__result = true;
				return false;
			}
			return true;
		}

		private static void Finalizer()
		{
			AdventureBackpacks.PopBypassMoveProtection();
		}
	}

	[HarmonyPatch(typeof(Container), "RPC_TakeAllResponse")]
	private static class ContainerRpcTakeAllResponsePatch
	{
		private static void Prefix(bool granted)
		{
			if (granted)
			{
				AdventureBackpacks.PushBypassMoveProtection();
			}
		}

		private static void Finalizer(bool granted)
		{
			if (granted)
			{
				AdventureBackpacks.PopBypassMoveProtection();
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Interact")]
	private static class ContainerInteractPatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (__instance.IsBackpackProxy())
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "Save")]
	private static class ContainerSavePatch
	{
		private static bool Prefix(Container __instance)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "Load")]
	private static class ContainerLoadPatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZNetView), "Awake")]
	private static class ZNetViewAwakePatch
	{
		private static bool Prefix(ZNetView __instance)
		{
			if (__instance != null && __instance.gameObject != null && __instance.gameObject.name.StartsWith("AB_BackpackProxy"))
			{
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZNetView), "IsOwner")]
	private static class ZNetViewIsOwnerPatch
	{
		private static bool Prefix(ZNetView __instance, ref bool __result)
		{
			if (__instance == null || __instance.GetZDO() != null)
			{
				return true;
			}
			if (__instance.gameObject != null && __instance.gameObject.name.StartsWith("AB_BackpackProxy"))
			{
				__result = true;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZNetView), "InvokeRPC", new Type[]
	{
		typeof(string),
		typeof(object[])
	})]
	private static class ZNetViewInvokeRpcPatch
	{
		private static bool Prefix(ZNetView __instance)
		{
			if (__instance == null || __instance.GetZDO() != null)
			{
				return true;
			}
			if (__instance.gameObject != null && __instance.gameObject.name.StartsWith("AB_BackpackProxy"))
			{
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZNetView), "InvokeRPC", new Type[]
	{
		typeof(long),
		typeof(string),
		typeof(object[])
	})]
	private static class ZNetViewInvokeRpcWithTargetPatch
	{
		private static bool Prefix(ZNetView __instance)
		{
			if (__instance == null || __instance.GetZDO() != null)
			{
				return true;
			}
			if (__instance.gameObject != null && __instance.gameObject.name.StartsWith("AB_BackpackProxy"))
			{
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	private static class ContainerAwakePatch
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Container __instance)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				if (__instance.m_nview == null)
				{
					__instance.m_nview = __instance.GetComponent<ZNetView>();
				}
				if (__instance.m_inventory == null)
				{
					__instance.m_inventory = new Inventory("$vapok_mod_backpack", null, 1, 1);
				}
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "IsOwner")]
	private static class ContainerIsOwnerPatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				__result = true;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "IsInUse")]
	private static class ContainerIsInUsePatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "SetInUse")]
	private static class ContainerSetInUsePatch
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Container __instance)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "CheckAccess")]
	private static class ContainerCheckAccessPatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				__result = true;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Container), "StackAll")]
	private static class ContainerStackAllPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(Container __instance)
		{
			if (__instance != null && __instance.IsBackpackProxy())
			{
				if (Player.m_localPlayer != null && Player.m_localPlayer.GetInventory() != null && __instance.GetInventory() != null)
				{
					__instance.GetInventory().StackAll(Player.m_localPlayer.GetInventory());
				}
				return false;
			}
			return true;
		}
	}

	public static bool IsBackpackProxy(this Container container)
	{
		if (container == null || !container)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && container.transform.parent != null && container.transform.parent == localPlayer.transform)
		{
			return true;
		}
		if (container.gameObject == null)
		{
			return false;
		}
		if (!container.gameObject.name.StartsWith("AB_BackpackProxy") && !container.gameObject.name.Equals("Player(Clone)"))
		{
			return container.GetComponentInParent<Player>() != null;
		}
		return true;
	}
}
