using AllInOne;

foreach (var (width, height) in new[] { (768, 288), (768, 588), (520, 414), (584, 560), (460, 332), (510, 452) })
foreach (var (screenW, screenH) in new[] { (1920, 1080), (1280, 720), (800, 600), (640, 360), (320, 180) })
{
    var (x, y, scale) = WindowLayout.Fit(screenW, screenH, -50, 2000, width, height);
    if (scale <= 0 || scale > 1 || x < 0 || y < 0 || (x + width) * scale > screenW + .01 ||
        (y + height) * scale > screenH + .01)
        throw new Exception("Gameplay dialog outside the scaled viewport");
}
foreach (float screen in new[] { 288, 360, 720, 1080 })
foreach (float y in new[] { 0, (screen - 288) / 2, screen - 288 })
foreach (int count in new[] { 1, 3, 11, 8193 })
{
    var (top, height) = WindowLayout.Dropdown(screen, y + 116, y + 152, 36, count);
    if (top < 0 || top + height > screen || height % 36 != 0 || height < 36 ||
        height > Math.Min(11, count) * 36 || top < y + 152 && top + height > y + 116)
        throw new Exception("Portal dropdown clipped or overlapping the target field");
}
if (WindowLayout.Visible(0, 288, 36, 0) != (0, 0) ||
    WindowLayout.Visible(0, 288, 36, 8193) != (0, 8) ||
    WindowLayout.Visible(18, 288, 36, 8193) != (0, 9) ||
    WindowLayout.Visible(8185 * 36, 288, 36, 8193) != (8185, 8193) ||
    WindowLayout.Visible(320, 160, 32, 2) != (2, 2))
    throw new Exception("List bounds after scrolling or removing entries");
Console.WriteLine("Gameplay dialog scaling and visible list rows passed.");

// Invoke the actual capture path, including the common live-container policy.
// Even a rejected serialized record would disclose the original contents.
var piece = new Piece();
Piece.All.Add(piece);
var box = new Container { m_nview = piece.View, m_privacy = Container.PrivacySetting.Private };
void Captures(bool allowed, string name)
{
    piece.View.Record.Serializations = piece.ContainerWalks = 0;
    var bp = Blueprint.Capture(name, default, 0, 10, 10, 10, out int stateful, out _);
    if (piece.ContainerWalks > 1) throw new Exception("Traversed same piece twice");
    int expected = allowed ? 1 : 0;
    if (bp.Count != expected || piece.View.Record.Serializations != 0 ||
        stateful != (piece.Child != null ? expected : 0))
        throw new Exception(name + ": unauthorized or missing blueprint data");
}
Captures(true, "ordinary empty blueprint");
piece.Child = box;
Captures(false, "another player's nested chest");
piece.View.Record.Creator = 1;
Captures(true, "owner");
box.Permitted = false;
Captures(false, "live access veto");
box.Permitted = true;
box.Open = true;
Captures(false, "another player is using it");
box.Open = false;
AllInOne.MultiUser.ChestRequests.Busy = true;
Captures(false, "cargo reservation");
AllInOne.MultiUser.ChestRequests.Busy = false;
piece.Child = null;
PrivateArea.Allowed = false;
Captures(false, "ward");
PrivateArea.Allowed = true;
Captures(true, "ordinary structure");
Console.WriteLine("Blueprint capture tests passed");

var actor = Player.m_localPlayer;
bool Place(ItemDrop.ItemData tool = null) => AllInOne.Planting.PlacementController.Place(actor, piece, default, default, tool);
if (Place() || actor.Log != "") throw new Exception("Rejected payment must not spawn a plant");
CraftFromContainers.Allowed = true;
var cultivator = new ItemDrop.ItemData();
if (Place(cultivator) || actor.Log != "") throw new Exception("Exhausted farmer spent resources");
Stamina.CostRate = 0.5f;
actor.Energy = 5;
if (!Place(cultivator) || actor.Log != "payplant" || actor.Energy != 0)
    throw new Exception("Pay exactly once before planting with reduced stamina cost");
actor.m_noPlacementCost = true;
actor.Log = "";
if (!Place() || actor.Log != "plant") throw new Exception("Free build debited materials");
Console.WriteLine("Placement payment tests passed");

void Grid(int count, Action whileWaiting, string expected)
{
    actor.Log = "";
    actor.Energy = 500;
    actor.m_noPlacementCost = false;
    actor.Selected = piece;
    actor.m_eye.position = actor.transform.position = default;
    PrivateArea.Allowed = true;
    GhostGrid.ExtraGhosts.Clear();
    for (int i = 0; i < count; i++) GhostGrid.ExtraGhosts.Add(new());
    GhostGrid.ValidExtraGhosts.AddRange(GhostGrid.ExtraGhosts);
    CraftFromContainers.Requests.Clear();
    CraftFromContainers.WhileWaiting = whileWaiting;
    AllInOne.Planting.PlacementController.Start(actor, piece);
    if (actor.Log != expected || CraftFromContainers.PlantingBusy || CraftFromContainers.Batch)
        throw new Exception("Invalid asynchronous grid commit: " + actor.Log);
}
Grid(1, () => PrivateArea.Allowed = false, "");
Grid(1, () => actor.Tool = new(), "");
Grid(1, () => actor.Energy = 0, "");
Grid(1, () => actor.m_eye.position = actor.transform.position = new(100,0,0), "");
Grid(1, () => GhostGrid.ExtraGhosts[0].transform.position = new(2,0,0), "");
Grid(3, () => PlacementState.PlacementGhost = new(), "payplantpayplantpayplant");
Grid(3, () => actor.Selected = new(), "");
GhostStatus.Check = ghost => ghost == GhostGrid.ExtraGhosts[1] ? Status.NoSpace : Status.Healthy;
Grid(3, null, "payplantpayplant");
ModContext.config.PreventPartialPlanting = true;
Grid(3, null, "payplant");
ModContext.config.PreventPartialPlanting = false;
GhostStatus.Check = _ => Status.Healthy;
Grid(33, null, string.Concat(Enumerable.Repeat("payplant", 33)));
if (!CraftFromContainers.Requests.SequenceEqual(new[] {32,1})) throw new Exception("Unbounded batch");
Console.WriteLine("Delayed planting permission tests passed");

// The old copy tool is another direct-build path and must follow the same server restrictions.
PlanBuild.Config.AllowDirectBuildConfig.Value = false;
if (Blueprint.CanPaste(false, false)) throw new Exception("PlanBuild denies direct construction");
PlanBuild.Config.AllowDirectBuildConfig.Value = true;
PlanBuild.Config.AllowTerrainmodConfig.Value = false;
if (!Blueprint.CanPaste(false, false) || Blueprint.CanPaste(false, true))
    throw new Exception("Permission to build must not grant terrain edits");
AllInOnePlugin.BlueprintCopyTerrain.Value = false;
if (Blueprint.CanPaste(true, true)) throw new Exception("Server disabled terrain copy");
AllInOnePlugin.BlueprintCopyTerrain.Value = true;
if (!Blueprint.CanPaste(true, true)) throw new Exception("PlanBuild admin override ignored");
PlanBuild.Config.AllowBlueprintRune.Value = false;
if (Blueprint.CanPaste(false, false)) throw new Exception("Blueprint rune disabled");
AllInOnePlugin.BlueprintEnabled.Value = false;
if (Blueprint.CanPaste(true, false)) throw new Exception("Module master switch ignored");
Console.WriteLine("Blueprint and PlanBuild policy tests passed");

var crop = new Pickable();
ReplantDB.Registry["crop"] = new();
var remember = typeof(AllInOne.Planting.Harvest).GetMethod("Prefix",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
void ConfirmHarvest(Action duringPayment, string expected)
{
    actor.Log = "";
    actor.transform.position = default;
    PrivateArea.Allowed = true;
    CraftFromContainers.WhileWaiting = duringPayment;
    remember.Invoke(null, [crop, actor]);
    var reply = new ZPackage { Id = crop.View.Record.m_uid };
    ZRoutedRpc.instance.Ack(99, reply);
    if (actor.Log != "") throw new Exception("Third party confirmed a harvest");
    ZRoutedRpc.instance.Ack(11, reply);
    ZRoutedRpc.instance.Ack(11, reply);
    if (actor.Log != expected || CraftFromContainers.PlantingBusy || CraftFromContainers.Batch)
        throw new Exception("Unexpected harvest transaction: " + actor.Log);
}
ConfirmHarvest(() => PrivateArea.Allowed = false, "");
ConfirmHarvest(() => actor.transform.position = new(100,0,0), "");
ConfirmHarvest(null, "payplant");
Console.WriteLine("Delayed replant and duplicate confirmation tests passed");

var area = typeof(AllInOne.Planting.AreaHarvest).GetMethod("AllInOne_AreaHarvest",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var target = new UnityEngine.GameObject { Parent = crop };
var ripe = Enumerable.Range(0, 17).Select(_ => new Pickable()).ToArray();
var immature = new Pickable { Ready = false };
var distant = new Pickable();
distant.transform.position = new(11, 0, 0);
ModUtils.Nearby.UnionWith(ripe);
ModUtils.Nearby.UnionWith([ripe[0], immature, distant]);
PrivateArea.Allowed = false;
area.Invoke(null, [actor, target, false, true, true]);
PrivateArea.Allowed = true;
area.Invoke(null, [actor, target, false, true, false]);
area.Invoke(null, [actor, target, false, true, true]);
if (ripe.Any(p => p.Picks != 1) || immature.Picks != 0 || distant.Picks != 0 ||
    AllInOne.Planting.AreaHarvest.Sweeping) throw new Exception("Unexpected area harvest");
Console.WriteLine("Multi-frame area harvest, permissions, range, readiness and nested harvest guard passed");

piece.transform.position = new(9,0,9);
Captures(false, "square corner outside circular footprint");
piece.transform.position = new(float.NaN,0,0);
Captures(false, "non-finite coordinate must never bypass range");
piece.transform.position = new(6,0,8);
Captures(true, "piece on circular boundary");
Console.WriteLine("Circular blueprint footprint tests passed");

remember.Invoke(null, [crop, actor]);
Player.m_localPlayer = new();
ZRoutedRpc.instance.Ack(11, new ZPackage { Id = crop.View.Record.m_uid });
if (Player.m_localPlayer.Log != "") throw new Exception("Confirmation billed a different character");
Console.WriteLine("Harvest actor identity test passed");

BuildingTests.Run();
RepairTests.Run();

BlueprintFileTests.Run();
