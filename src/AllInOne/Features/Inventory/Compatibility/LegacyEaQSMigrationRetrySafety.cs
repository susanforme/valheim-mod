using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class LegacyEaQSMigrationRetrySafety
{
	private sealed class LegacyMigrationState
	{
		internal Player Player;

		internal bool HadDeferredPayload;

		internal string DeferredPayload;

		internal bool RolledBack;
	}

	[HarmonyPatch]
	private static class EquipmentAndQuickSlotsCompat_MigrateLegacyInventory_RollbackPartialAdoption
	{
		private static MethodBase TargetMethod()
		{
			return AccessTools.Method(typeof(EquipmentAndQuickSlotsCompat), "MigrateLegacyInventory");
		}

		private static void Prefix(out LegacyMigrationState __state)
		{
			__state = null;
			Player playerToLoad = EquipmentAndQuickSlotsCompat.playerToLoad;
			if (!(playerToLoad == null) && !(Player.m_localPlayer == null))
			{
				string value;
				bool hadDeferredPayload = playerToLoad.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out value);
				__state = new LegacyMigrationState
				{
					Player = playerToLoad,
					HadDeferredPayload = hadDeferredPayload,
					DeferredPayload = value
				};
			}
		}

		private static void Postfix(bool __result, LegacyMigrationState __state)
		{
			if (!__result)
			{
				Rollback(__state);
			}
		}

		private static void Finalizer(Exception __exception, LegacyMigrationState __state)
		{
			if (__exception != null)
			{
				Rollback(__state);
			}
		}

		private static void Rollback(LegacyMigrationState state)
		{
			if (!(state?.Player == null) && !state.RolledBack)
			{
				state.RolledBack = true;
				if (state.HadDeferredPayload)
				{
					state.Player.m_customData[AllInOne.SaveKeys.ExtraSlotsDeferredInventory] = state.DeferredPayload;
				}
				else
				{
					state.Player.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsDeferredInventory);
				}
				DeferredInventory.EnsureLoaded(state.Player);
				SlotSettings.LogWarning("Rolled back partial legacy EaQS side-inventory adoption; source data remains intact for a later retry.");
			}
		}
	}
}
