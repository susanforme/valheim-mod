using System;
using System.Text;

namespace AllInOne;

// Module registration IDs are also used to identify imports and translation groups.
// Only this mapping determines the stable names sent on the wire and written to disk.
internal static class ConfigSchema
{
	internal const string Containers = "Crafting.Containers";
	internal const string Compass = "Map.Compass";
	internal const string Signs = "Storage.Signs";
	internal const string Stack = "Storage.Stack";
	internal const string Slots = "Inventory.Slots";
	internal const string Interface = "Display.Interface";

	internal static bool InGroup(string section, string group) =>
		section == group || section.Length > group.Length && section[group.Length] == '.' &&
		section.StartsWith(group, StringComparison.Ordinal);

	internal static (string Section, string Key) Resolve(string section, string key)
	{
		// New callers can provide a canonical dotted section directly.
		if (section.IndexOf('.') > 0 && char.IsLetter(section[0]) && !section.Contains(" - "))
			return (section, Identifier(key));
		if (section == "19. Building" && key == "AreaRepairRadius") return ("Building.Repair", "RangeMeters");
		if (section == "Containers - General" && key == "LeaveOne") return (Containers, "LeaveOne");
		if (section == "SpawnThat - World") return ("World.Spawning", Identifier(key));
		if (section == "4. Craft from Containers") return (Containers, key switch
		{
			"CraftRange" => "RangeMeters",
			"CraftFromContainers" => "Enabled",
			_ => Identifier(key)
		});

		var parts = section.Split(new[] { " - " }, StringSplitOptions.None);
		var root = parts[0];
		// Old config and localization IDs identify the source only. Both skill
		// imports write to the same feature sections with distinct option keys.
		if (parts.Length > 1 && root is "BalrondExtraSkills" or "ImpactfulSkills")
		{
			string feature = Identifier(parts[parts.Length - 1]) switch
			{
				"Voyager" => "Sailing",
				"AnimalHandling" => "Taming",
				"Pickaxes" => "Mining",
				"WoodCutting" => "Woodcutting",
				"FarmingForaging" => "Farming",
				"SkillRates" => "Progression.Rates",
				"XPMultipliers" => "Progression.Multipliers",
				var other => other
			};
			return ("Skills." + feature, Identifier(key));
		}
		parts[0] = root switch
		{
			"0. Menu" => "Display.Menu",
			"2. Portals" => "Teleport.Portals",
			"5. Quick Stack" => "Storage.QuickStack",
			"6. Durability" => "Equipment.Durability",
			"8. Archery" => "Combat.Archery",
			"10. Teleport Home" => "Teleport.Home",
			"11. Teleport to Player" => "Teleport.Player",
			"12. Quick Slots" => "Inventory.QuickSlots",
			"13. Equipment Area" => "Inventory.Equipment",
			"15. Nameplates" => "Display.Nameplates",
			"16. Slot Colors" => "Inventory.SlotColors",
			"18. Blueprint" => "Building.Blueprint",
			"20. Station Range" => "Building.Stations",
			"21. Feed Stations" => "Production.Manual",
			"22. Melee" => "Combat.Melee",
			"24. Reforging" => "Crafting.Reforging",
			"25. Shelter" => "Building.Shelter",
			"26. Recycle" => "Crafting.Recycle",
			"28. Map Teleport" => "Teleport.Map",
			"30. Always Run" => "Movement.Running",
			"31. Weapon Swap" => "Equipment.Swap",
			"32. Pets" => "Taming.Pets",
			"37. Planting" => "Farming",
			"38. Map Sharing" => "Map.Sharing",
			"40. Fishing" => "Gathering.Fishing",
			"42. Mining" => "Gathering.Mining",
			"AdventureBackpacks" => "Inventory.Backpacks",
			"Automation" => "Production",
			"DryPits" or "HearthBelow" => "World." + root,
			"BatchCraft" => "Crafting.Batch",
			"BetterArchery" => "Combat.Bows",
			"BuildMenu" => "Building.Menu",
			"Camera" => "Building.Camera",
			"CommunityPatch" => "World.Patches",
			"Compass" => Compass,
			"Containers" => Containers,
			"DirtyHoe" => "Building.Hoe",
			"Diving" => "Movement.Diving",
			"Encyclopedia" => "Crafting.Encyclopedia",
			"ExtraSlots" => Slots,
			"FastSwap" => "Equipment.FastSwap",
			"Flora" => "Farming.Flora",
			"Hooked" => "Gathering.Angling",
			"LittleUI" => Interface,
			"Logistics" => "Storage.Logistics",
			"LongshipUpgrades" => "Sailing.Upgrades",
			"MorePrefabs" => "Building.Prefabs",
			"MultiUserChest" => "Storage.ConcurrentAccess",
			"Pantry" => "Taming.Pantry",
			"Paths" => "Movement.Surfaces",
			"Planning" => "Building.Plans",
			"Planting" => "Farming.Planting",
			"PortalList" => "Teleport.Destinations",
			"Reclaim" => "Crafting.Reclaim",
			"Redecorate" => "Building.Furniture",
			"Signs" => Signs,
			"Snaps" => "Building.Snapping",
			"SpawnThat" => "World.Spawning",
			"Stack" => Stack,
			"Swimming" => "Movement.Swimming",
			"Tame" => "Taming",
			"Terrain" => "Building.Terrain",
			"Transit" => "Teleport.Transit",
			"Transport" => "Teleport.Transport",
			"UseItem" => "Inventory.Use",
			_ => Identifier(root)
		};

		// Strip menu ordering prefixes, including groups such as "Automation - 10- Kiln".
		int count = 1;
		for (int i = 1; i < parts.Length; i++)
		{
			if (i + 1 < parts.Length && int.TryParse(parts[i], out _)) continue;
			if (root == "ExtraSlots" && i == 1 && parts[i] == "Extra slots") continue;
			parts[count++] = Identifier(parts[i]);
		}
		string name = (root, key) switch
		{
			("Automation", "Radius") or ("Pantry", "ContainerRange") => "RangeMeters",
			("Automation", "Enable") => "Enabled",
			("Reclaim", "DiscardHotkey(s)") => "DiscardHotkey",
			_ => Identifier(key)
		};
		return (string.Join(".", parts, 0, count), name);
	}

	private static string Identifier(string text)
	{
		int offset = 0;
		while (offset < text.Length && char.IsDigit(text[offset])) offset++;
		if (offset == 0 || offset == text.Length || text[offset] is not ('.' or '-' or ' ')) offset = 0;
		var name = new StringBuilder(text.Length);
		bool start = true;
		for (int i = offset; i < text.Length; i++)
		{
			char c = text[i];
			if (!char.IsLetterOrDigit(c))
			{
				if (c == '+') name.Append("Plus");
				if (c == '%') name.Append("Percent");
				start = true;
				continue;
			}
			name.Append(start ? char.ToUpperInvariant(c) : c);
			start = false;
		}
		return name.Length == 0 ? text : name.ToString();
	}
}
