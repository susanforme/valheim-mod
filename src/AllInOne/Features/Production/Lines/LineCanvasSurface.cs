using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllInOne;

// Grid, connectors and ports share a clipped mesh and one gesture handler.
internal sealed class LineCanvasSurface : MaskableGraphic, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    internal LineCanvas Graph;
    internal readonly List<Path> Paths = new();
    internal readonly List<Vector2> Ports = new();
    internal Vector2 Origin;
    internal float Radius, Step;
    private bool resized;

    internal readonly struct Path
    {
        internal readonly Vector2 Start, Bend, Join, End;
        internal readonly Color32 Tint;
        internal readonly float? Lane;
        internal Vector2 Center => new((Bend.x + Join.x) * .5f, Lane ?? (Bend.y + Join.y) * .5f);

        internal Path(Vector2 from, Vector2 to, float radius, Color32 color, float? lane)
        {
            // Even a return route leaves on the right and enters on the left.
            Start = from + Vector2.right * radius;
            End = to - Vector2.right * (radius + 8);
            Tint = color;
            Lane = lane;
            var stem = Vector2.right * Mathf.Max(20, radius * .6f);
            Bend = Start + stem;
            Join = End - stem;
        }
    }

    private Vector2 Point(Vector2 screen, Camera camera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, camera, out var p);
        return new Vector2(p.x, -p.y);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left)
            Graph?.BeginWire(Point(e.pressPosition, e.pressEventCamera));
    }

    public void OnDrag(PointerEventData e)
    {
        if (Graph == null) return;
        var cursor = Point(e.position, e.pressEventCamera);
        if (Graph.Wiring) Graph.DragWire(cursor);
        else Graph.Move(cursor - Point(e.position - e.delta, e.pressEventCamera), Vector2.zero, 0);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (Graph?.Wiring == true) Graph.EndWire(Point(e.position, e.pressEventCamera));
    }

    public void OnScroll(PointerEventData e)
    {
        if (Graph?.Wiring == false)
            Graph.Move(Vector2.zero, Point(e.position, e.enterEventCamera), e.scrollDelta.y);
    }

    protected override void OnDisable()
    {
        Graph?.CancelWire();
        base.OnDisable();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        resized = true;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        resized = true;
    }

    private void LateUpdate()
    {
        // Wait until all ancestors are active before attaching pooled tiles.
        if (!resized) return;
        resized = false;
        Graph?.Refresh();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var size = rectTransform.rect.size;
        Quad(mesh, Vector2.zero, size, new Color32(20, 14, 9, 90));
        // Bound the dot count on ultrawide canvases. No GameObjects per dot.
        if (Step > 0)
        {
            float step = Step;
            while (size.x > 56 * step || size.y > 40 * step) step *= 2;
            var dot = new Color32(240, 207, 150, 67);
            for (float x = Mathf.Repeat(Origin.x, step); x < size.x; x += step)
            for (float y = Mathf.Repeat(Origin.y, step); y < size.y; y += step)
                Quad(mesh, new Vector2(x - 1, y - 1), new Vector2(x + 1, y + 1), dot);
        }
        foreach (var path in Paths)
        {
            Segment(mesh, path.Start, path.Bend, path.Tint);
            if (path.Lane is float lane)
            {
                var a = new Vector2(path.Bend.x, lane);
                var b = new Vector2(path.Join.x, lane);
                Segment(mesh, path.Bend, a, path.Tint);
                Segment(mesh, a, b, path.Tint);
                Segment(mesh, b, path.Join, path.Tint);
            }
            else Segment(mesh, path.Bend, path.Join, path.Tint);
            Arrow(mesh, path.Join, path.End, path.Tint);
        }
        foreach (var p in Ports)
        {
            Port(mesh, p - Vector2.right * Radius, new Color32(113, 225, 225, 255));
            Port(mesh, p + Vector2.right * Radius, new Color32(255, 178, 57, 255));
        }
    }

    private static void Port(VertexHelper mesh, Vector2 p, Color32 tint)
    {
        int first = mesh.currentVertCount;
        Vertex(mesh, p + Vector2.up * 8, tint);
        Vertex(mesh, p + Vector2.right * 8, tint);
        Vertex(mesh, p + Vector2.down * 8, tint);
        Vertex(mesh, p + Vector2.left * 8, tint);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
        Quad(mesh, p - Vector2.one * 2, p + Vector2.one * 2, new Color32(50, 32, 19, 255));
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Color32 tint)
    {
        int first = mesh.currentVertCount;
        Vertex(mesh, a, tint);
        Vertex(mesh, new Vector2(b.x, a.y), tint);
        Vertex(mesh, b, tint);
        Vertex(mesh, new Vector2(a.x, b.y), tint);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    private static void Vertex(VertexHelper mesh, Vector2 point, Color32 color) =>
        mesh.AddVert(new Vector3(point.x, -point.y), color, Vector2.zero);

    private static void Segment(VertexHelper mesh, Vector2 a, Vector2 b, Color32 color)
    {
        var dir = (b - a).normalized;
        var side = new Vector2(-dir.y, dir.x) * 1.9f;
        int first = mesh.currentVertCount;
        Vertex(mesh, a + side, color);
        Vertex(mesh, a - side, color);
        Vertex(mesh, b - side, color);
        Vertex(mesh, b + side, color);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }

    private static void Arrow(VertexHelper mesh, Vector2 from, Vector2 to, Color32 color)
    {
        var dir = (to - from).normalized;
        var tail = to - dir * Mathf.Min(14f, Vector2.Distance(from, to));
        Segment(mesh, from, tail, color);
        var side = new Vector2(-dir.y, dir.x) * 8;
        int first = mesh.currentVertCount;
        Vertex(mesh, tail + side, color);
        Vertex(mesh, tail - side, color);
        Vertex(mesh, to, color);
        mesh.AddTriangle(first, first + 1, first + 2);
    }

    // Keep pointer movement off the main mesh and the station layout.
    internal sealed class Preview : MaskableGraphic
    {
        internal Vector2 From, To;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Arrow(mesh, From, To, color);
        }
    }
}
