using System;
using System.IO;
using System.Linq;
using AllInOne.InventoryFeatures.Recipes;
using AllInOne.InventoryFeatures.Storage;

static void Require(bool condition, string reason)
{
	if (!condition) throw new Exception(reason);
}

Player.m_localPlayer = new();
var old = CraftingContext.Enter();
using (CraftingContext.Enter())
	Require(CraftFromBackpack.Resolutions == 1, "Nested recipes must share the backpack lookup.");
CraftingContext.Reset();
Require(!CraftingContext.IsActive && CraftingContext.ActiveBackpackInventory == null, "Old bag retained on reset.");
Player.m_localPlayer = new();
using (CraftingContext.Enter())
{
	old.Dispose();
	Require(CraftingContext.IsActive && CraftingContext.ActiveBackpackInventory == Player.m_localPlayer.Bag,
		"Delayed completion from the previous session invalidated the new recipe.");
}
Require(!CraftingContext.IsActive, "Recipe scope leaked.");
Console.WriteLine("Backpack recipe nesting and world switch passed.");

var owner = Player.m_localPlayer;
Require(!BackpackAccess.TryInventory(owner, true, out _), "Pre-sync backpack access.");
AllInOne.Settings.Ready = true;
AllInOne.Settings.Dedicated = true;
Require(!BackpackAccess.TryInventory(owner, true, out _), "Headless server opened the local backpack.");
AllInOne.Settings.Dedicated = false;
Require(!BackpackAccess.TryInventory(new Player(), true, out _), "Remote player inventory used.");
Require(!BackpackAccess.TryInventory(owner, false, out _) && owner.Lookups == 0, "Disabled action resolved a backpack.");
Require(BackpackAccess.TryInventory(owner, true, out var bag) && bag == owner.Bag && owner.Lookups == 1,
	"Enabled action must resolve the equipped bag exactly once.");
owner.Bag = null;
Require(!BackpackAccess.TryInventory(owner, true, out _), "An unreadable backpack was accepted.");
Console.WriteLine("Shared crafting, quick transfer and auto-storage access checks passed.");

owner.Bag = new();
var box = new Container();
var offered = new ItemDrop.ItemData();
Require(!BackpackAccess.CanTransfer(owner, box, owner.Main, box.Inventory, offered), "Quick transfer bypassed private chest access.");
box.Allowed = true;
Require(BackpackAccess.CanTransfer(owner, box, owner.Main, box.Inventory, offered), "Allowed transfer blocked.");
offered.Locked = true;
Require(!BackpackAccess.CanTransfer(owner, box, owner.Main, box.Inventory, offered), "Quick transfer moved a locked item.");
offered.Locked = false;
var previous = box.Inventory;
box.Inventory = new();
Require(!BackpackAccess.CanTransfer(owner, box, owner.Main, previous, offered), "Transfer reused a stale chest.");
box.Proxy = true;
Require(!BackpackAccess.CanTransfer(owner, box, box.Inventory, owner.Main, offered), "Foreign backpack accepted as a proxy.");
box.Inventory = owner.Bag;
Require(BackpackAccess.CanTransfer(owner, box, owner.Bag, owner.Main, offered), "Own backpack proxy blocked.");
Console.WriteLine("Quick transfer respects current container, slot locks and ownership.");

var carried = new ItemDrop.ItemData();
Require(AllInOne.BackpackRuntime.WithContents(carried, 2) == 2, "Changed base weight of a normal item.");
carried.Definition = new();
carried.Contents = new() { Weight = 20 };
AllInOne.Settings.Ready = false;
Require(AllInOne.BackpackRuntime.WithContents(carried, 2) == 2 && carried.Loads == 0, "Accessed storage before synchronization.");
AllInOne.Settings.Ready = true;
Require(AllInOne.BackpackRuntime.WithContents(carried, 2) == 7 && carried.Loads == 1, "Contents must scale once independently of base weight.");
carried.Contents = null;
Require(AllInOne.BackpackRuntime.WithContents(carried, 2) == 2, "Unreadable contents affected weight.");
Console.WriteLine("Backpack base and contents weight passed.");
EquipmentChecks.Run();
BoneChecks.Run();
QualityChecks.Run();

var inventory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/AllInOne/Features/Inventory"));
string Read(string path) => File.ReadAllText(Path.Combine(inventory, path));
Require(!Directory.Exists(Path.Combine(inventory, "AdventureBackpacks")), "Standalone backpack module still exists.");
Require(!Directory.EnumerateDirectories(inventory, "Backpacks", SearchOption.AllDirectories).Any(), "Backpack submodule duplicated by domain.");
foreach (var file in Directory.EnumerateFiles(inventory, "*.cs", SearchOption.AllDirectories))
{
	var code = File.ReadAllText(file);
	Require(!code.Contains("namespace AdventureBackpacks.Patches;") && !code.Contains("namespace AdventureBackpacks.Features;"),
		"Legacy gameplay namespace left in " + file);
	if (!code.Contains("namespace AdventureBackpacks") && !code.Contains("namespace Vapok.")) continue;
	Require(!code.Contains("new Harmony(") && !code.Contains("CreateLogSource("), "Independent patch or logging owner in " + file);
}
Require(Read("API/ABAPI.cs").Contains("namespace AdventureBackpacks.API;"), "Public API identity changed.");
Require(Read("Storage/BackpackComponent.cs").Contains("namespace AdventureBackpacks.Components;"), "Save type changed.");
Require(Read("BackpackRuntime.cs").Contains("CraftingContext.Reset()"), "World exit left an active recipe.");
var assets = Directory.GetFiles(Path.Combine(inventory, "Assets"), "AdventureBackpacks.Assets.Bundles.*");
Require(assets.Length == 16 && assets.All(path => new FileInfo(path).Length > 0), "Bundle names or content lost.");
Console.WriteLine("Shared patch owner, API identity and 16 legacy bundle names passed.");

public sealed partial class Inventory
{
	public float Weight;
	public float GetTotalWeight() => Weight;
}
public sealed partial class Player
{
	public static Player m_localPlayer;
	public Inventory Bag = new();
	public int Lookups;
	public Inventory Main = new();
	public Inventory GetInventory() => Main;
}
namespace AllInOne { internal static class Settings { internal static bool Ready, Dedicated; } }
namespace AdventureBackpacks.Extensions
{
	internal static class PlayerExtensions
	{
		internal static Container GetEquippedBackpack(this Player player) { player.Lookups++; return new() { Inventory = player.Bag }; }
	}
}
public static class CraftFromBackpack
{
	public static int Resolutions;
	public static bool CanCraftFromBackpack(Player player, out Inventory bag)
	{
		Resolutions++;
		bag = player.Bag;
		return true;
	}
}
