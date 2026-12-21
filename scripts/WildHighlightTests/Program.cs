using AllInOne;
using UnityEngine;
using UnityEngine.InputSystem;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

static void Tick()
{
    Graphics.Calls.Clear();
    WildHighlight.Tick();
}

static void Press(KeyCode key = KeyCode.LeftAlt)
{
    ZInput.Key = key;
    ZInput.Down = true;
    Tick();
    ZInput.Down = false;
    Time.unscaledTime += .2f;
    Tick();
}

WildHighlight.Bind();
var drop = new ItemDrop { position = new(15) };
var plant = new Pickable { position = new(3) };
var loot = new PickableItem();
var chest = new Container();
var owned = new Container { m_nview = { Creator = 5 } };
var yard = new ItemDrop { position = new(-5) };
var farm = new Pickable { position = new(-6) };
var denied = new Container { Access = false };
var open = new Container { Open = true };
var grave = new Container { Parent = new TombStone() };
var picked = new Pickable { m_picked = true };
var far = new ItemDrop { position = new(15.01f) };
Behaviour[] excluded = [owned, yard, farm, denied, open, grave, picked, far];
Physics.Targets = [..Enumerable.Repeat(drop, 256), plant, loot, chest, ..excluded];
Tick();
Check(Physics.Scans == 0, "Idle scan");
Settings.Ready = false;
Press(KeyCode.RightAlt);
Check(Physics.Scans == 0, "Scan before server sync");
Settings.Ready = true;
Press(KeyCode.RightAlt);
Check(drop.Lit && plant.Lit && loot.Lit && chest.Lit && excluded.All(x => !x.Lit), "Wild target selection");
Check(Graphics.Calls.Count(c => c.Mesh == drop.Part.Filter.sharedMesh) == 3 && Physics.Scans == 2, "Duplicate hit or truncated buffer");
Check(drop.Glow != plant.Glow && plant.Glow != chest.Glow && chest.Glow != drop.Glow, "Indistinguishable categories");
Tick();
Check(Physics.Scans == 2, "Unthrottled scan");
Settings.Range.Value = 10;
Tick();
Check(!drop.Lit, "Server range");
plant.m_pickedLocal = true;
chest.Access = false;
Time.unscaledTime++;
Tick();
Check(!plant.Lit && !chest.Lit && loot.Lit, "Stale harvest or access state");
Player.m_localPlayer.position = new(-5);
Time.unscaledTime++;
Tick();
Check(!loot.Lit && Physics.Scans == 4, "Player in base");
Player.m_localPlayer.position = default;
Time.unscaledTime++;
Tick();
Check(loot.Lit, "Leaving base");
ZInput.Key = KeyCode.None;
Tick();
Check(!loot.Lit, "Release must clear immediately");
Press();
Check(loot.Lit, "Rapid re-press");
Settings.Enabled.Value = false;
Tick();
Check(!loot.Lit, "Server disable");
Settings.Enabled.Value = true;
Press();
GameplayWindows.AnyOpen = true;
Tick();
Check(!loot.Lit, "UI input conflict");
GameplayWindows.AnyOpen = false;
Time.unscaledTime++;
Tick();
Check(!loot.Lit, "Closing the dialog while still holding Alt started a search");
ZCursor.IsRequested = true;
Press();
Check(!loot.Lit, "Window owns cursor");
ZCursor.IsRequested = false;
Player.m_localPlayer.InputAllowed = false;
Press();
Check(!loot.Lit, "Vanilla menu or text field");
Player.m_localPlayer.InputAllowed = true;
ExtraSlots.HotBars.HotbarRows.HoldingRow = true;
Press();
Check(!loot.Lit, "Alt already switches hotbar rows");
ExtraSlots.HotBars.HotbarRows.HoldingRow = false;
ZInput.MouseHeld = true;
Press();
Check(!loot.Lit, "Alt + mouse click");
ZInput.MouseHeld = false;
foreach (Key combo in new[] { Key.U, Key.F9, Key.Digit1, Key.LeftControl })
{
    var scans = Physics.Scans;
    ZInput.Down = true;
    Tick();
    ZInput.Down = false;
    Time.unscaledTime += .1f;
    Keyboard.current.allKeys = [new(Key.LeftAlt), new(combo)];
    Tick();
    Keyboard.current.allKeys.Clear();
    Time.unscaledTime++;
    Tick();
    Check(scans == Physics.Scans, $"Alt+{combo} triggered a search");
}
Keyboard.current.allKeys = [new(Key.LeftAlt), new(Key.W)];
Press();
Check(loot.Lit, "Cannot search while walking");
Keyboard.current.allKeys.Add(new(Key.U, false, true));
Tick();
Check(!loot.Lit, "Quick chord did not cancel a running scan");
Keyboard.current.allKeys.Clear();
Press();
Mouse.current.Wheel = 1;
Tick();
Check(!loot.Lit, "Hotbar scroll");
Mouse.current.Wheel = 0;
Press();
Check(loot.Lit, "Expected outline after re-press");
var material = Graphics.Calls[0].Material;
WildHighlight.Reset();
Tick();
Check(!loot.Lit && material.Destroyed, "Session kept outline resources");

var magic = new ItemDrop { m_itemData = { Rarity = 2 }, Beam = new EpicLoot.LootBeams.LootBeam() };
var beamOnly = new ItemDrop { Beam = new EpicLoot.LootBeams.LootBeam() };
var hidden = new ItemDrop();
hidden.Part.isVisible = false;
var transparent = new ItemDrop();
transparent.Part.Shared.renderQueue = 3000;
var fruit = new GameObject();
plant.m_hideWhenPicked = fruit;
plant.m_pickedLocal = false;
Physics.Targets = [magic, beamOnly, plant, hidden, transparent, loot];
AllInOne.InventoryFeatures.EpicLootCompat.isEnabled = true;
Press();
Check(Graphics.Calls.Count == 7 && !beamOnly.Lit && !hidden.Lit && !transparent.Lit, "Unexpected effects or invisible draws");
Check(fruit.transform.Lit && !plant.Lit, "Tinted a whole bush");
Check(magic.Glow == new Color(.8f, .4f, .9f, .48f) && Graphics.Calls.Count(x => x.Mesh == magic.Part.Filter.sharedMesh) == 1,
    "Epic Loot lost rarity color or got a second glow");
var glow = Graphics.Calls.Where(x => x.Mesh == loot.Part.Filter.sharedMesh).ToArray();
Check(glow.Length == 3 && glow[0].Width < glow[1].Width && glow[1].Width < glow[2].Width &&
    glow[0].Color.a > glow[1].Color.a && glow[1].Color.a > glow[2].Color.a, "Rim and halo widths or falloff");
Time.unscaledTime += .08f;
Tick();
var later = Graphics.Calls.Where(x => x.Mesh == loot.Part.Filter.sharedMesh).ToArray();
Check(glow[0].Color == later[0].Color && glow[1].Color.a != later[1].Color.a, "Pulse should affect only halo opacity");
AllInOne.InventoryFeatures.EpicLootCompat.SocketsOpen = true;
Tick();
Check(Graphics.Calls.Count == 0, "Epic Loot socket window");
AllInOne.InventoryFeatures.EpicLootCompat.SocketsOpen = false;
Physics.Targets = Enumerable.Range(0, 100).Select(i => new ItemDrop { position = new((99-i) * .04f) }).ToArray();
Press();
Check(Graphics.Calls.Count == 96 && Physics.Targets[^1].Lit && !Physics.Targets[0].Lit, "Draw budget or distance ordering");
for (int i = 0; i < 10; i++) Tick();
long before = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++) Tick();
long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
Check(allocated == 0, $"Steady-state draw loop allocated {allocated} bytes");
foreach (var item in Physics.Targets) item.Part.Filter.sharedMesh.Indices = 60000;
Time.unscaledTime++;
Tick();
Check(Graphics.Calls.Count > 0 && Graphics.Calls.Sum(c => (long)c.Mesh.Indices / 3) <= 120000, "Triangle budget");
WildHighlight.Reset();
Console.WriteLine("Wild selection, input gates, rarity, depth, pulse, render budgets and cleanup passed.");
