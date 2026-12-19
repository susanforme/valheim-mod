using System.Reflection;
using AllInOne;
using AllInOne.Furniture;
using UnityEngine;

static class MoveChecks
{
    public static void Run()
    {
        static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
        LabelChecks.Run();
        var floor = Physics.Floor;
        foreach (var script in new MonoBehaviour[] { new Fireplace(), new Smelter(), new CraftingStation(), new Fermenter() })
        {
            var device = new GameObject { name = script is Fireplace ? "fire_pit" : "device" }.Piece;
            device.Scripts = [script];
            Check(!MovePreview.AppliesPenalty(device.gameObject), "Station forced encumbrance");
            device.m_clipGround = true;
            foreach (var inset in new[] { .15f, .30f })
            {
                device.Body = [new BoxCollider { center = new(0, .5f - inset, 0) }];
                StationGround.Moved(device);
                var footing = StationGround.For(device);
                Physics.Floor = null;
                device.position = default;
                Check(footing.CanPlace(device), "Embedded terrain pivot rejected");
                device.position = new(0,inset,0);
                Check(footing.CanPlace(device), "Raised pivot on flat terrain rejected");
                Physics.Floor = floor;
                Check(footing.CanPlace(device), "Raised pivot on wood rejected");
                Physics.FloorY = 6;
                Check(footing.CanMoveTo(device,new(2,6+inset,1),new Quaternion(1)), "Tall pivot over second storey rejected");
                Physics.FloorY = 0;
                Check(footing.StillStanding(device, 1) && footing.HadGround, "Wear disagrees with preview");
                device.position += Vector3.up * .15f;
                Check(!footing.CanPlace(device), "A suspended bottom passed");
            }
        }

        var source = new GameObject();
        var chest = source.Piece;
        chest.Scripts = [new Container()];
        chest.position = new(10,3,9);
        var target = new Vector3(8,0,9);
        var box = new BoxCollider { center = new(.5f,.5f,0), bounds = new(chest.position,Vector3.one) };
        chest.Body = [box];
        var move = StationGround.ForMove(chest);
        Check(StationGround.For(chest) == null && move != null, "Chest became a station");
        Physics.Samples.Clear();
        Check(move.CanMoveTo(chest, target, new Quaternion(1)) && Physics.Samples.Contains(new(8,.22f,8.5f)) &&
            Physics.LastBox == target && chest.position == new Vector3(10,3,9), "Rotation or target projection");
        Physics.Hole = p => p.x < 9;
        Check(!move.CanMoveTo(chest, target, default), "Destination lost its floor");
        Physics.Hole = null;
        Physics.Clipped = true;
        Check(!move.CanMoveTo(chest, target, default), "Destination occupied by wall");
        Physics.Depth = .03f;
        Check(move.CanMoveTo(chest, target, default), "Small trim contact");
        Physics.Depth = .05f;
        Physics.Clipped = false;
        StationGround.Moved(chest);
        Check(move != StationGround.ForMove(chest), "Old support cache after move");

        var preview = typeof(MovePreview);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var model = new Renderer();
        var invisible = new Renderer { forceRenderingOff = true };
        chest.Scripts = [new Container(), model, invisible];
        Check(!MovePreview.AppliesPenalty(source) && MovePreview.AppliesPenalty(new GameObject()), "Chest or furniture penalty");
        MovePreview.HideSource(source);
        MovePreview.HideSource(source);
        Check(model.forceRenderingOff && source.activeSelf && box.enabled && chest.position == new Vector3(10,3,9),
            "Preview must hide only the source model");
        var replacement = new GameObject();
        var other = new Renderer();
        replacement.Piece.Scripts = [other];
        MovePreview.HideSource(replacement);
        Check(!model.forceRenderingOff && invisible.forceRenderingOff && other.forceRenderingOff, "Reloaded model visibility");
        MovePreview.RestoreSource();
        Check(!other.forceRenderingOff, "Preview leaked after exit");

        var info = preview.GetMethod("AllInOne_MoveInfo", flags);
        var hud = new Hud();
        MoveModule.MovingInstance = source;
        Check(!(bool)info.Invoke(null, [hud]) && hud.m_requirementItems.All(row => !row.activeSelf) &&
            hud.m_buildIcon.sprite == chest.m_icon && hud.m_buildSelection.text == chest.m_name &&
            hud.m_pieceDescription.text == "", "Move still advertises the build recipe");
        MoveModule.PreviewName = "Mine";
        Check(!(bool)info.Invoke(null, [hud]) && hud.m_buildSelection.text == chest.m_name + "(Mine)", "Lost preview name");
        MoveModule.PreviewName = null;
        MoveModule.MovingInstance = null;
        Check((bool)info.Invoke(null, [hud]), "Normal construction recipe hidden");

        var exclude = preview.GetMethod("AllInOne_ExcludeSource", flags);
        var restore = preview.GetMethod("AllInOne_RestoreSource", flags);
        box.gameObject.layer = 6;
        MoveModule.MovingInstance = source;
        object[] before = [Player.m_localPlayer, null];
        AllInOnePlugin.ProductionGroundOnly.Value = false;
        exclude.Invoke(null,before);
        Check(!(bool)before[1] && box.gameObject.layer == 6, "Source mask changed while disabled");
        AllInOnePlugin.ProductionGroundOnly.Value = true;
        exclude.Invoke(null,before);
        try
        {
            Check(box.gameObject.layer == 15, "Source still blocks the pointer");
            object[] nested = [Player.m_localPlayer, null];
            exclude.Invoke(null,nested);
            restore.Invoke(null,[nested[1]]);
            Check(box.gameObject.layer == 15, "Nested update restored the outer mask");
        }
        finally { restore.Invoke(null,[before[1]]); MoveModule.MovingInstance = null; }
        Check(box.gameObject.layer == 6, "Source collision layer leaked");
        Console.WriteLine("Projected moves, destination rejection, source restoration, recipe hiding and encumbrance exemptions passed.");
    }
}

namespace UnityEngine { class Renderer : MonoBehaviour { public bool forceRenderingOff; } }
namespace AllInOne.CommunityPatch.Client { static class BuildingBatch { internal static void Suspend(WearNTear wear) {} } }
class Localization
{
    public static Localization instance = new();
    public string Localize(string key) => key;
}
class Hud
{
    public class Element { public string text = "old"; public object sprite; public bool enabled; }
    public Element m_buildSelection = new(), m_buildIcon = new(), m_pieceDescription = new(), m_snappingIcon = new();
    public GameObject[] m_requirementItems = [new(), new()];
}
