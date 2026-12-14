using BepInEx.Configuration;

namespace AllInOne.CommunityPatch;

// Keep legacy storage names for the options that still have an effect in this pack.
internal static class Performance
{
	internal static ConfigEntry<bool> Distance, Links, Static, Slide, Breed, Floating, Animation, Preserve,
		Gamepad, Sector, Clock, Hearth, Bundles, Translations, Sections, WorldSave, MapSave, Vegetation, Dig, Fish, Sea, Players, Circles, ItemData;
	internal static ConfigEntry<float> Interval, Step, Refresh;

	internal static void Initialize()
	{
		ConfigEntry<bool> Fix(string key, bool local = false) => ExtensionSettings.Bind("CommunityPatch", "Fixes", key, true, local: local);
		Client.Snow.Initialize();
		Fish = Fix("Base game: hide fish stuck in the air", true);
		Sea = Fix("Base game: hide sea creatures stuck above the water", true);
		Players = Fix("Map: other players on top", true);
		Circles = Fix("Creature Level & Loot Control: copy the map only when its level circles are shown", true);
		ItemData = Fix("Creature Level & Loot Control: item data added once after a relog");
		Distance = Fix("Base game: distance check without garbage");
		Links = Fix("Base game: free unused path-finding tiles sooner near the link limit");
		Static = Fix("Base game: throttle static object ground checks");
		Interval = ExtensionSettings.Bind("CommunityPatch", "Base game", "Static object ground check interval", 2f, new AcceptableValueRange<float>(0, 10));
		Slide = Fix("Base game: no log flood when standing still on ice");
		Breed = Fix("Base game: no breeding error for creatures that cannot be tamed");
		Floating = Fix("Base game: floating objects sent less often");
		Step = ExtensionSettings.Bind("CommunityPatch", "Base game", "Floating object sync step cm", 5f, new AcceptableValueRange<float>(0, 50));
		Animation = Fix("Base game: creature walk and turn speeds sent less often");
		WorldSave = Fix("Base game: world save without the full copy");
		MapSave = Fix("Base game: character save without the map freeze", true);
		Vegetation = Fix("Vegetation: no stacked copies in new areas");
		Dig = Fix("HearthBelow: reuse dig preview fit", true);
		Preserve = Fix("World: keep data of missing mods");
		Sections = Fix("Server Devcommands: reuse permission section name");
		Gamepad = Fix("Jotunn: reuse gamepad button names", true);
		Sector = Fix("Creature Level & Loot Control: minimap level text a few times per second", true);
		Refresh = ExtensionSettings.Bind("CommunityPatch", "Creature Level & Loot Control", "Minimap level refresh seconds",
			0.25f, new AcceptableValueRange<float>(0, 2), local: true);
		Clock = Fix("Creature Level & Loot Control: ask the server for the time less often");
		Hearth = Fix("HearthBelow: skip idle zone sorting");
		Bundles = Fix("Mod asset bundles: keep a fast-loading copy", true);
		Translations = Fix("Base game: read the translation table once", true);
	}
}
