// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;

namespace AllInOne.Flora;

// One server packet can change dozens of related fields. Apply together on the Unity thread.
internal static class ConfigEventHandlers
{
	[Flags]
	private enum Change
	{
		None = 0, Pieces = 1, Saplings = 2, Seeds = 4, Crops = 8, Vines = 16,
		All = Pieces | Saplings | Seeds | Crops | Vines
	}

	private static Change pending;
	private static ZNetScene initialized;

	internal static void Reset()
	{
		CropRecovery.Reset();
		PluginInitUtils.RestoreTreeDrops();
		initialized = null;
		pending = Change.None;
	}

	internal static void CoreSettingChanged(object sender, EventArgs e) => pending |= Change.All;
	internal static void PieceSettingChanged(object sender, EventArgs e) => pending |= Change.Pieces;
	internal static void SaplingSettingChanged(object sender, EventArgs e) => pending |= Change.Saplings;
	internal static void SeedSettingChanged(object sender, EventArgs e) => pending |= Change.Seeds;
	internal static void CropSettingChanged(object sender, EventArgs e) => pending |= Change.Crops | Change.Vines;
	internal static void VineSettingChanged(object sender, EventArgs e) => pending |= Change.Vines;
	internal static void ExtraResourcesFileOrSettingChanged(object sender, EventArgs e)
	{
		FloraResources.Invalidate();
		pending |= Change.Pieces;
	}

	internal static void ExtraResourcesChanged()
	{
		StaticMembers.deserializedExtraResources = FloraResources.Parse(StaticMembers.config.SyncedExtraResources.Value);
		pending |= Change.Pieces;
	}

	internal static void Apply(ZNetScene scene)
	{
		if (!Settings.Ready || !ObjectDB.instance) return;
		// The live item can own a different table from the soft-reference asset.
		// Wait until ObjectDB has registered the tool before initializing recipes.
		if (initialized != scene)
		{
			if (!PluginUtils.CultivatorTable()) return;
			PluginInitUtils.InitPrefabRefs();
			PluginInitUtils.FullInit(scene);
			initialized = scene;
			pending = Change.None;
			return;
		}
		Change changes = pending;
		if (changes == Change.None) return;
		pending = Change.None;
		if ((changes & Change.Pieces) != 0)
		{
			PluginInitUtils.InitExtraResourceRefs(scene);
			PluginInitUtils.InitPieceRefs();
			PluginInitUtils.InitPieces();
		}
		if ((changes & Change.Saplings) != 0)
		{
			PluginInitUtils.InitSaplingRefs();
			PluginInitUtils.InitSaplings();
		}
		else if ((changes & Change.Seeds) != 0) PluginInitUtils.ModifyTreeDrops();
		if ((changes & (Change.Pieces | Change.Saplings)) != 0) PluginInitUtils.InitCultivator();
		if ((changes & Change.Crops) != 0) PluginInitUtils.InitCrops();
		if ((changes & Change.Vines) != 0) PluginInitUtils.InitVines();
	}
}
