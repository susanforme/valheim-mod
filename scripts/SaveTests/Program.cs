using AllInOne;
using AdventureBackpacks.Components;
using System.Globalization;

GraveTests.Run();
StackTests.Run();
WeightTests.Run();
PickupTests.Run();
int checks = 0;
void Check(bool condition, string scenario)
{
	if (!condition) throw new InvalidOperationException(scenario);
	checks++;
}

var layout = new InventoryLayout(4, 8, 2, 3);
Check(layout.QuickRow == 1 && !layout.IsEquipment(1) && layout.IsEquipment(2), "quick and equipment rows cannot share a clamped slot");
Check(!layout.IsReserved(0) && !layout.IsReserved(4) && !layout.IsReserved(-1), "native hotbar and hidden slots remain outside the reservation");
Check(new InventoryLayout(1, 1, 1, 1).QuickRow == -1, "no hidden quick slot in one-row inventories");
Check(!new InventoryLayout(9, 0, 0, 3).IsReserved(8), "disabled features have no reservations");
Check(new InventoryLayout(6, 1, 1, 2).IsEquipment(4), "secondary gear row survives overlap");
Check(InventoryLayout.AfterResize(6, 4, 8) == 6 && InventoryLayout.AfterResize(6, 4, 3) == 1, "shrink protection observes extra rows and negative offsets");
// Fixture keys are literal names from the original plugins, independent of SaveKeys.
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
var skills = new Dictionary<string, string>
{
	["BES_SKILL_STATE_V1_241"] = "32.5|0.125",
	["BES_FLOOR_241"] = "25",
	["BES_CATCHUP_PEAK_V1_241"] = "71.75",
	["Hooked.FirstCatch"] = "1",
	["BalrondExtraSkills.Exploration.KnownLocationHashes"] = "00AABBCC|FFFF0001",
	["BES_SKILL_STATE_V2_99"] = "unknown",
	["AnotherMod"] = "unrelated"
};
var original = new Dictionary<string, string>(skills);
Check(SaveProgress.Import(skills), "valid skill import");
Check(skills["AllInOne.Skills.State.241"] == "32.5|0.125" && skills["AllInOne.Skills.Floor.241"] == "25"
	&& skills["AllInOne.Skills.Peak.241"] == "71.75", "skill values and invariant culture");
Check(skills["AllInOne.Fishing.FirstCatch"] == "1" && skills["AllInOne.Skills.KnownLocations"] == "00AABBCC|FFFF0001",
	"first catch and exploration");
Check(original.All(entry => skills[entry.Key] == entry.Value), "legacy and unknown values are unchanged");
skills.Remove("AllInOne.Skills.Peak.241");
Check(SaveProgress.Import(skills) && !skills.ContainsKey("AllInOne.Skills.Peak.241"), "reset after migration");

var mixed = new Dictionary<string, string>(original)
{
	["AllInOne.Skills.State.241"] = "3|0",
	["BES_SKILL_STATE_V1_242"] = "7|NaN"
};
Check(!SaveProgress.Import(mixed) && mixed["AllInOne.Skills.State.241"] == "3|0" &&
	!mixed.ContainsKey("AllInOne.Skills.State.242") && mixed["BES_SKILL_STATE_V1_242"] == "7|NaN", "partial failure and precedence");
mixed.Remove("AllInOne.Skills.Peak.241");
mixed = new(mixed); // reload after reset with another skill still corrupt
Check(!SaveProgress.Import(mixed) && !mixed.ContainsKey("AllInOne.Skills.Peak.241"), "partial import cannot undo a reset");
mixed["BES_SKILL_STATE_V1_242"] = "7|4";
Check(SaveProgress.Import(mixed) && mixed["AllInOne.Skills.State.242"] == "7|4" &&
	!mixed.ContainsKey("AllInOne.Skills.Peak.241"), "retry only the repaired record");
var negative = new Dictionary<string, string> { ["BES_SKILL_STATE_V1_5"] = "-2.5|0" };
Check(SaveProgress.Import(negative) && negative["AllInOne.Skills.State.5"] == "-2.5|0", "NegativeSkills compatible level");
var invalidLocation = new Dictionary<string, string> { ["BalrondExtraSkills.Exploration.KnownLocationHashes"] = "bad" };
Check(!SaveProgress.Import(invalidLocation) && !invalidLocation.ContainsKey("AllInOne.Skills.KnownLocations"),
	"invalid locations stay in the old format");
foreach (var (key, raw) in new[] {
	("BES_FLOOR_7", "12.5"), ("BES_CATCHUP_PEAK_V1_7", "101"),
	("BES_SKILL_STATE_V1_xyz", "7|4"), ("BES_SKILL_STATE_V1_7", "2|-1"),
	("BES_SKILL_STATE_V1_7", "7|Infinity"), ("BES_SKILL_STATE_V1_7", "5|6|7") })
{
	var bad = new Dictionary<string, string> { [key] = raw };
	Check(!SaveProgress.Import(bad) && bad[key] == raw &&
		!bad.Keys.Any(k => k.StartsWith("AllInOne.Skills.State.") || k.StartsWith("AllInOne.Skills.Floor.") ||
			k.StartsWith("AllInOne.Skills.Peak.")), "invalid skill data: " + key + " " + raw);
}

// Unbound 41 used m_customData and a separate player unique-key store.
var old = new Dictionary<string, string>
{
	["vt_locked_slots"] = "1,0;3,2", ["vt_cd_home"] = "4000.125",
	["vt_cd_player"] = "987.5", ["vt_cd_map"] = "1E+03",
	["AllInOne.Skills.Imported"] = "1", ["vt_unknown"] = "leave alone"
};
var custom = new Dictionary<string, string>(old);
var unique = new Dictionary<string, string> { ["vt_powers"] = "GP_Eikthyr,GP_Bonemass,CustomPower" };
void Unbound() => SaveProgress.ImportUnbound(custom, key => unique.GetValueOrDefault(key), (k, v) => unique.Add(k, v));
Unbound();
Check(custom["AllInOne.Inventory.LockedSlots"] == "1,0;3,2", "Unbound locked slots");
Check(custom["AllInOne.Teleport.Cooldown.Home"] == "4000.125" && custom["AllInOne.Teleport.Cooldown.Player"] == "987.5" &&
	custom["AllInOne.Teleport.Cooldown.Map"] == "1E+03", "Unbound timestamps use invariant doubles");
Check(unique["AllInOne.GuardianPowers"] == "GP_Eikthyr,GP_Bonemass,CustomPower" &&
	!custom.ContainsKey("AllInOne.GuardianPowers"), "unique keys are separate");
Check(old.All(kv => custom[kv.Key] == kv.Value) && unique["vt_powers"] == unique["AllInOne.GuardianPowers"], "Unbound originals preserved");
custom.Remove("AllInOne.Inventory.LockedSlots");
custom.Remove("AllInOne.Teleport.Cooldown.Home");
unique.Remove("AllInOne.GuardianPowers");
custom = new(custom);
Unbound();
Check(!custom.ContainsKey("AllInOne.Inventory.LockedSlots") && !custom.ContainsKey("AllInOne.Teleport.Cooldown.Home") &&
	!unique.ContainsKey("AllInOne.GuardianPowers"), "do not restore cleared Unbound values");
custom = new(old) { ["AllInOne.Inventory.LockedSlots"] = "", ["AllInOne.Teleport.Cooldown.Home"] = "12",
	["vt_cd_map"] = "NaN", ["vt_cd_player"] = "Infinity" };
unique["AllInOne.GuardianPowers"] = "GP_Moder";
Unbound();
Check(custom["AllInOne.Inventory.LockedSlots"] == "" && custom["AllInOne.Teleport.Cooldown.Home"] == "12" &&
	unique["AllInOne.GuardianPowers"] == "GP_Moder", "existing new keys take precedence");
Check(!custom.ContainsKey("AllInOne.Teleport.Cooldown.Map") && !custom.ContainsKey("AllInOne.Teleport.Cooldown.Player") &&
	custom["vt_cd_map"] == "NaN" && custom["vt_cd_player"] == "Infinity", "invalid timestamps preserved only as originals");
custom = new() { ["vt_locked_slots"] = "bad" };
Unbound();
Check(!custom.ContainsKey("AllInOne.Inventory.LockedSlots") && custom["vt_locked_slots"] == "bad", "bad lock data left intact");

// Real inventory headers (v107 int count, v108 ushort count). The game decoder
// owns the record body. Its failure must not publish, replace or merge any data.
const string current = "AllInOne.Bag#AdventureBackpacks.Components.BackpackComponent";
const string vapok = "vapok.mods.adventurebackpacks#AdventureBackpacks.Components.BackpackComponent";
const string assembly = "AdventureBackpacks#AdventureBackpacks.Components.BackpackComponent";
const string jotunn = "JotunnBackpacks#JotunnBackpacks.BackpackComponent";
const string oldEmpty = "awAAAAAAAAA=", newEmpty = "bAAAAAAA";
foreach (string source in new[] { vapok, assembly, jotunn })
{
	var data = new Dictionary<string, string> { [source] = oldEmpty, ["Other.Mod"] = "keep" };
	Check(BackpackSave.HasData(data), "recognize " + source);
	Check(BackpackSave.Read(data, current, Convert.FromBase64String).Length == 8 && data[current] == oldEmpty &&
		data[source] == oldEmpty && data["Other.Mod"] == "keep", "preserve source after " + source);
	data[current] = newEmpty;
	Check(BackpackSave.Read(data, current, Convert.FromBase64String).Length == 6 && data[current] == newEmpty,
		"current payload wins after re-entry");
}
var bag = new Dictionary<string, string> { [vapok] = "", [assembly] = oldEmpty };
Check(BackpackSave.Read(bag, current, x => x) == oldEmpty, "empty alias does not hide legacy inventory");
bag[current] = "!";
try { BackpackSave.Read(bag, current, Convert.FromBase64String); throw new Exception("bad current payload accepted"); }
catch (FormatException) { Check(bag[current] == "!" && bag[assembly] == oldEmpty, "no stale fallback"); }
try { BackpackSave.Read(bag, current, Convert.FromBase64String, ""); throw new Exception("empty override erased data"); }
catch (FormatException) { Check(bag[current] == "!", "empty caller input cannot bypass a corrupt inventory"); }
bag.Remove(current);
try { BackpackSave.Read<byte[]>(bag, current, _ => throw new InvalidDataException()); throw new Exception("partial load accepted"); }
catch (InvalidDataException) { Check(!bag.ContainsKey(current) && bag[assembly] == oldEmpty, "partial decode leaves bytes intact"); }
Check(!BackpackSave.HasData(new() { ["Other#AdventureBackpacks.Components.BackpackComponent"] = oldEmpty }),
	"unsupported namespace is not a backpack");
Check(BackpackSave.Read(bag, current + "#secondary", x => x ?? "") == "" && !bag.ContainsKey(current + "#secondary"),
	"a named component must not inherit a copy of the primary inventory");
try
{
	BackpackSave.Read(bag, current, x => { bag[current] = newEmpty; return x; });
	throw new Exception("overwrote a newer bag during load");
}
catch (InvalidDataException) { Check(bag[current] == newEmpty, "reentrant update preserved"); }
try { BackpackSave.Read<byte[]>(bag, current, _ => null); throw new Exception("null inventory accepted"); }
catch (InvalidDataException) { Check(bag[current] == newEmpty, "missing inventory preserved"); }
foreach (string header in new[] { oldEmpty, newEmpty })
{
	using var reader = new BinaryReader(new MemoryStream(Convert.FromBase64String(header)));
	int version = reader.ReadInt32();
	int count = version >= 108 ? reader.ReadUInt16() : reader.ReadInt32();
	Check(BackpackSave.Fits(version, 110, count, 1, 1), "recognized inventory header");
}
Check(!BackpackSave.Fits(111, 110, 0, 1, 1) && !BackpackSave.Fits(-1, 110, 0, 1, 1),
	"unknown inventory version must not be rewritten");
Check(!BackpackSave.Fits(108, 108, 9, 4, 2) && !BackpackSave.Fits(108, 108, -1, 4, 2) &&
	BackpackSave.Fits(108, 108, 8, 4, 2), "capacity and negative count");
Console.WriteLine($"{checks} save migration checks passed.");
