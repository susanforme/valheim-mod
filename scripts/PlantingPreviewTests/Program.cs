using AllInOne.Flora;
using AllInOne.Planting;
using UnityEngine;
using static Status;

static void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

var ghosts = Enumerable.Range(0, 4).Select(_ => new GameObject()).ToArray();
foreach (bool previous in new[] { false, true })
{
    ZNetView.m_forceDisableInit = previous;
    Check(PlantPreview.Clone(ghosts[0]) != ghosts[0] && ZNetView.m_forceDisableInit == previous,
        "Successful clone changed the network initialization flag");
    try { PlantPreview.Clone(null); throw new InvalidOperationException("Expected clone failure"); }
    catch (ArgumentNullException) { }
    Check(ZNetView.m_forceDisableInit == previous, "Failed clone leaked the network initialization flag");
}
ZNetView.m_forceDisableInit = false;
void Preview(int stock, Status[] cells, Color[] colors)
{
    int spent = 0;
    for (int i = 0; i < cells.Length; ++i)
    {
        var status = PlantPreview.WithBudget(cells[i], stock, ref spent);
        PlantPreview.Apply(ghosts[i], status, cells.Length > 1);
        Check(ghosts[i].Tint == colors[i] && ghosts[i].Emission == colors[i] * .7f, $"Wrong tint in cell {i}");
    }
}

Color green = ModContext.config.RootGhostHighlightColor, red = new(1, 0, 0), amber = new(1, .55f, 0);
Preview(4, [Healthy, Healthy, Healthy, Healthy], [green, green, green, green]);
Preview(2, [Healthy, Invalid, Healthy, Healthy], [green, red, green, amber]);
Preview(1, [Invalid, Healthy, Healthy, Invalid], [red, green, amber, red]);
Preview(0, [Healthy, Healthy, Invalid, Healthy], [amber, amber, red, amber]);
Preview(4, [Healthy, Healthy, Healthy, Healthy], [green, green, green, green]);
Preview(1, [Healthy], [default]);
ModContext.config.HighlightRootPlacementGhost = false;
Preview(1, [Healthy, Healthy, Invalid, Healthy], [default, amber, red, amber]);

ModContext.config.HighlightRootPlacementGhost = true;
var pool = new PlantPreview.Pool();
var field = Enumerable.Range(0, 500).Select(_ => new GameObject()).ToArray();
void PaintField()
{
    pool.Begin();
    for (int i = 0; i < field.Length; ++i) pool.Paint(i, field[i], Healthy, true);
}
PaintField();
Check(!pool.Begin(), "Stationary grid requires a full repaint");
PaintField();
Check(field.Sum(g => g.Writes) == 1002, "A stationary 500-cell grid repainted unchanged clones.");
pool.Paint(4, field[4], LackResources, true);
Check(field[4].Tint == amber && field[4].Writes == 4, "Shortage tint was cached incorrectly.");
ModContext.config.RootGhostHighlightColor = new(.1f, .9f, .2f);
Check(pool.Begin(), "Tint change did not invalidate preview");
PaintField();
Check(field.All(g => g.Tint == ModContext.config.RootGhostHighlightColor), "Updated tint was ignored.");
ModContext.config.PreventInvalidPlanting = false;
Check(pool.Begin(), "Changed placement rules did not invalidate seed allocation");
pool.Reset();
PaintField();
Check(field[1].Writes == 6, "Pool reuse did not repaint temporary placement colors.");

static void Place(Piece piece, long creator = 1, bool runOriginal = true)
{
    PieceCreationPatches.AllInOne_BeforePlanting(piece, out bool first);
    if (first && runOriginal && piece.m_nview.Owner) piece.Creator = creator;
    PieceCreationPatches.AllInOne_AfterPlanting(piece, first, runOriginal);
}

var berry = new Piece();
Place(berry);
Check(berry.m_nview.Messages == 1 && berry.Crop.m_pickedTime == ZNetView.Now,
    "First regrowth must start at placement, including the owner's local respawn clock");
Place(berry);
Check(berry.m_nview.Messages == 1, "Duplicate creator assignment restarted regrowth");
foreach (var piece in new Piece[] {
    new() { Creator = 2 }, new() { Crop = { m_respawnTimeMinutes = 0 } },
    new() { m_name = "Pickable_Stone" }, new() { Seedling = new Plant() },
    new() { m_nview = { Owner = false } }, new() { m_nview = { Record = { Registered = false } } }
})
{
    Place(piece);
    Check(piece.m_nview.Messages == 0 && piece.Crop.m_pickedTime == 0, "Altered unrelated plant or saved resource");
}
var wild = new Piece();
Place(wild, 0);
Place(wild, runOriginal: false);
StaticMembers.config.ResourcesSpawnEmpty = false;
Place(wild);
Check(wild.m_nview.Messages == 0, "Unexpected reset when wild, skipped or disabled");
Console.WriteLine("Plant preview and first regrowth checks passed.");
