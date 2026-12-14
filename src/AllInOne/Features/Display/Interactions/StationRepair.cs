// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Display;

internal static class StationRepair
{
	[HarmonyPatch(typeof(CraftingStation), "Interact")]
	public static class CraftingStation_Interact_RepairOnHold
	{
		public static void Postfix(CraftingStation __instance, Humanoid user, bool repeat, bool __result)
		{
			if (__result || repeat || !IsEnabled || worker != null || !__instance || !__instance.m_canRepair || !DisplayModule.instance || !DisplayModule.instance.isActiveAndEnabled || !Player.m_localPlayer || user != Player.m_localPlayer || Player.m_localPlayer.GetCurrentCraftingStation() != __instance)
			{
				return;
			}
			InventoryGui instance = InventoryGui.instance;
			string useButton = GetUseButton();
			if (!instance || !instance.m_animator || !instance.m_animator.GetBool("visible") || useButton == null)
			{
				return;
			}
			int num = ++workerId;
			worker = RepairOnHold(instance, Player.m_localPlayer, __instance, useButton, num);
			try
			{
				DisplayModule.instance.StartCoroutine(worker);
			}
			catch
			{
				if (num == workerId)
				{
					worker = null;
				}
				throw;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	private static class InventoryGui_Hide_StopWorker
	{
		private static void Prefix()
		{
			StopWorker();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_StopWorker
	{
		private static void Prefix()
		{
			StopWorker();
		}
	}

	private const float delay = 0.4f;

	private const float repairInterval = 0.1f;

	private static IEnumerator worker;

	private static int workerId;

	private static bool IsEnabled => DisplayModule.Enabled && DisplayModule.inventoryEnableRepairOnHold.Value && DisplayModule.hoverHoldToMassRepair.Value;

	private static string GetUseButton()
	{
		if (ZInput.GetButtonDown("Use"))
		{
			return "Use";
		}
		if (ZInput.GetButtonDown("JoyUse"))
		{
			return "JoyUse";
		}
		if (ZInput.GetButton("Use"))
		{
			return "Use";
		}
		return ZInput.GetButton("JoyUse") ? "JoyUse" : null;
	}

	private static IEnumerator RepairOnHold(InventoryGui gui, Player player, CraftingStation station, string inputButton, int sessionId)
	{
		try
		{
			float nextRepairTime = Time.time + 0.4f;
			bool allowed = false;
			yield return Network.InteractionAuthority.Authorize(station, Network.InteractionAuthority.Operation.Repair, ok => allowed = ok);
			if (!allowed) yield break;
			int itemsRepaired = 0;
			while (CanContinue())
			{
				if (Time.time < nextRepairTime)
				{
					yield return null;
					continue;
				}
				if (!gui.HaveRepairableItems())
				{
					break;
				}
				gui.RepairOneItem();
				itemsRepaired++;
				nextRepairTime = Time.time + 0.1f;
				yield return null;
			}
			if (CanContinue())
			{
				if (itemsRepaired == 0)
				{
					player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$settings_inventory $msg_doesnotneedrepair", itemsRepaired.ToString()));
				}
				else
				{
					player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_repaired", itemsRepaired.ToString()));
				}
				worker = null;
				gui.Hide();
			}
		}
		finally
		{
			if (sessionId == workerId)
			{
				worker = null;
			}
		}

		bool CanContinue()
		{
			return sessionId == workerId && IsEnabled && ZInput.GetButton(inputButton) && (bool)DisplayModule.instance && DisplayModule.instance.isActiveAndEnabled && (bool)gui && gui == InventoryGui.instance && (bool)gui.m_animator && gui.m_animator.GetBool("visible") && (bool)player && player == Player.m_localPlayer && !player.IsDead() && !player.InCutscene() && !player.IsTeleporting() && (bool)station && station.m_canRepair && player.GetCurrentCraftingStation() == station;
		}
	}

	internal static void StopWorker()
	{
		IEnumerator enumerator = worker;
		if (enumerator != null)
		{
			worker = null;
			workerId++;
			if ((bool)DisplayModule.instance)
			{
				DisplayModule.instance.StopCoroutine(enumerator);
			}
		}
	}
}
