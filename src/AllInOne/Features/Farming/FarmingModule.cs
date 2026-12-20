// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using AllInOne.Flora;
using BepInEx.Configuration;
using System.Collections.Generic;
using SoftReferenceableAssets;

namespace AllInOne;

internal static class FarmingModule
{
	internal static bool ServerPatch(System.Type type) =>
		type.Namespace == "AllInOne.Flora" || type == typeof(Patch_Pickable_ShouldRespawn) ||
		type == typeof(Patch_Plant_UpdateHealth_AnyBiome) || type == typeof(Planting.HarvestOwner) || type == typeof(Planting.HarvestDelivery);

	internal static void Bind()
	{
		StaticMembers.config = new Flora.ModConfig();
		Planting.ModContext.config = new Planting.ModConfig();
	}

	internal static bool UsesToggleKey(KeyboardShortcut shortcut) =>
		Settings.Ready && Planting.ModUtils.HoldingCultivator && !ConfigActions.ManagerOpen &&
		shortcut.Equals(Planting.ModContext.config.EnableModKey) && shortcut.IsDown();

	internal static void Initialize()
	{
		StaticMembers.isDedicatedServer = Settings.Dedicated;
		Runtime.MakeAllAssetsLoadable();
		StaticMembers.assetBundle = PluginUtils.LoadAssetBundle("planteverything");
		FloraResources.Refresh();
	}

	internal static void Tick()
	{
		FloraResources.Poll();
		if (Settings.Ready && ZNetScene.instance && ObjectDB.instance)
		{
			ConfigEventHandlers.Apply(ZNetScene.instance);
			CropRecovery.Tick();
		}
	}

	internal static void Shutdown()
	{
		CropRecovery.Reset();
		PlantedPrefabs.Clear();
		PluginInitUtils.RestoreTreeDrops();
		if (StaticMembers.assetBundle) StaticMembers.assetBundle.Unload(false);
		StaticMembers.assetBundle = null;
	}

	private static readonly HashSet<int> PlantedPrefabs = new();

	internal static void UpdateRemovalTargets(IEnumerable<Flora.PieceDB> pieces)
	{
		PlantedPrefabs.Clear();
		foreach (var piece in pieces) PlantedPrefabs.Add(piece.key.GetStableHashCode());
	}

	internal static bool IsPlantedZdo(ZDO zdo) =>
		zdo != null && zdo.IsValid() && PlantedPrefabs.Contains(zdo.GetPrefab()) && zdo.GetLong(ZDOVars.s_creator, 0L) != 0;
}
