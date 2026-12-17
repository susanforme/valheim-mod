using BepInEx.Configuration;

namespace AllInOne.CommunityPatch;

// Keep legacy storage names for the options that still have an effect in this pack.
internal static class Performance
{
	internal static ConfigEntry<bool> Distance, Links, Static, Slide, Breed, Floating, Animation, Preserve,
		Gamepad, Sector, Clock, Bundles, Translations, Sections, WorldSave, MapSave, Vegetation, Fish, Sea, Players, Circles, ItemData;
	internal const float Interval = 2f, Step = 5f, Refresh = .25f;

	internal static void Initialize()
	{
		ConfigEntry<bool> Fix(string key, bool local = false) => ExtensionSettings.Bind("CommunityPatch", "Fixes", key, true, local: local);
		Client.Snow.Initialize();
		Distance = Links = Static = Floating = Animation = Sections = Clock = Rules.Simulation;
		WorldSave = Rules.Persistence;
		Gamepad = Sector = Circles = Translations = Rules.Visuals;
		Fish = Fix("Base game: hide fish stuck in the air", true);
		Sea = Fix("Base game: hide sea creatures stuck above the water", true);
		Players = Fix("Map: other players on top", true);
		ItemData = Fix("Creature Level & Loot Control: item data added once after a relog");
		Slide = Fix("Base game: no log flood when standing still on ice");
		Breed = Fix("Base game: no breeding error for creatures that cannot be tamed");
		MapSave = Fix("Base game: character save without the map freeze", true);
		Vegetation = Fix("Vegetation: no stacked copies in new areas");
		Preserve = Fix("World: keep data of missing mods");
		Bundles = Fix("Mod asset bundles: keep a fast-loading copy", true);
	}
}
