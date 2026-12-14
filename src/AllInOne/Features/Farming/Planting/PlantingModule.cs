// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using AllInOne.Planting;
using BepInEx.Configuration;

namespace AllInOne;

internal static class PlantingModule
{
	internal static void Bind() => ModContext.config = new ModConfig();

	internal static bool UsesToggleKey(KeyboardShortcut shortcut) =>
		Settings.Ready && ModUtils.HoldingCultivator && !ConfigActions.ManagerOpen &&
		shortcut.Equals(ModContext.config.EnableModKey) && shortcut.IsDown();
}
