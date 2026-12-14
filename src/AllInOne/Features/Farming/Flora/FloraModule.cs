// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using AllInOne.Flora;
using SoftReferenceableAssets;

namespace AllInOne;

internal static class FloraModule
{
	internal static void Bind() => StaticMembers.config = new ModConfig();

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
			ConfigEventHandlers.Apply(ZNetScene.instance);
	}

	internal static void Shutdown()
	{
		PluginInitUtils.RestoreTreeDrops();
		if (StaticMembers.assetBundle) StaticMembers.assetBundle.Unload(false);
		StaticMembers.assetBundle = null;
	}
}
