using System;
using System.Collections.Generic;
using System.Linq;

namespace AllInOne;

internal static class PatchOrder
{
	// Patches for a shared target must register in the same order after files move.
	// Leave Harmony priorities relative to other plugins untouched.
	private static readonly Dictionary<Type, int> RegisterLater = new Dictionary<Type, int>
	{
		[typeof(Patch_Container_Awake_Register)] = 1,
		[typeof(Patch_CookingStation_UpdateCooking_Auto)] = 1,
		[typeof(Patch_Fireplace_Interact)] = 1,
		[typeof(Patch_Fireplace_UpdateFireplace_AutoFuel)] = 1,
		[typeof(Patch_GameCamera_UpdateCamera_Display)] = 1,
		[typeof(Patch_Humanoid_EquipItem_AutoShield)] = 1,
		[typeof(Patch_InventoryGrid_UpdateGui_Lock)] = 1,
		[typeof(Patch_InventoryGrid_UpdateGui_Styles)] = 2,
		[typeof(Patch_ObjectDB_Awake_TerrainRadius)] = 1,
		[typeof(Patch_ObjectDB_CopyOtherDB_TerrainRadius)] = 1,
		[typeof(Patch_Pickable_Interact_Replant)] = 1,
		[typeof(Patch_Player_ConsumeItem_MeadDuration)] = 1,
		[typeof(Patch_Player_SetControls)] = 1,
		[typeof(Patch_Player_SetupPlacementGhost_Plants)] = 1,
		[typeof(Patch_Player_UpdateTeleport_Diagnostics)] = 1,
		[typeof(Patch_SapCollector_UpdateTick_Deposit)] = 1
	};

	internal static IEnumerable<Type> ForRegistration(IEnumerable<Type> types) =>
		types.OrderBy(type => RegisterLater.TryGetValue(type, out int order) ? order : 0);
}
