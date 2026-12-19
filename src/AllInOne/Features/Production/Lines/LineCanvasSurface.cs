using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllInOne;

// One clipped graphic for all connectors. It also receives gestures from
// empty space between slots without registering a drag handler per station.
internal sealed class LineCanvasSurface : MaskableGraphic, IDragHandler, IScrollHandler
{
    internal LineCanvas Graph;
    internal readonly List<Path> Paths = new();
    private bool resized;

    internal readonly struct Path
    {
        internal readonly Vector2 Start, Bend, Join, End;
        internal readonly Color32 Tint;
        internal Vector2 Center => (Bend + Join) * .5f;

        internal Path(Vector2 from, Vector2 to, float size, Color32 color)
        {
            float dir = Mathf.Sign(to.x - from.x);
            var radius = Vector2.right * (size * .5f + 3) * dir;
            Start = from + radius;
            End = to - radius;
            Tint = color;
            var step = Vector2.right * dir * size * .45f;
            Bend = Start + step;
            Join = End - step;
            // Return routes and long jumps run over the intermediate slots.
            if (dir < 0 || Mathf.Abs(to.x - from.x) > 3 * size)
            {
                float top = Mathf.Min(from.y, to.y) - size * .72f;
                Bend = new Vector2(Bend.x, top);
                Join = new Vector2(Join.x, top);
            }
        }
    }

    public void OnDrag(PointerEventData e)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var current) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position - e.delta, e.pressEventCamera, out var previous))
            Graph?.Move(new Vector2(current.x - previous.x, previous.y - current.y), Vector2.zero, 0);
    }

    public void OnScroll(PointerEventData e)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.enterEventCamera, out var p))
            Graph?.Move(Vector2.zero, new Vector2(p.x, -p.y), e.scrollDelta.y);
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
        // Retain a raycast target for pan and zoom even before the first link.
        var size = rectTransform.rect.size;
        Color32 shade = new(20, 14, 9, 60);
        Vertex(mesh, Vector2.zero, shade);
        Vertex(mesh, new Vector2(size.x, 0), shade);
        Vertex(mesh, size, shade);
        Vertex(mesh, new Vector2(0, size.y), shade);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
        foreach (var path in Paths)
        {
            // Unity UI meshes are limited to 65k vertices.
            if (mesh.currentVertCount >= 65000) break;
            Segment(mesh, path.Start, path.Bend, path.Tint);
            Segment(mesh, path.Bend, path.Join, path.Tint);
            var dir = (path.End - path.Join).normalized;
            var tail = path.End - dir * 10;
            Segment(mesh, path.Join, tail, path.Tint);
            var side = new Vector2(-dir.y, dir.x) * 6;
            int first = mesh.currentVertCount;
            Vertex(mesh, tail + side, path.Tint);
            Vertex(mesh, tail - side, path.Tint);
            Vertex(mesh, path.End, path.Tint);
            mesh.AddTriangle(first, first + 1, first + 2);
        }
    }

    private static void Vertex(VertexHelper mesh, Vector2 point, Color32 color) =>
        mesh.AddVert(new Vector3(point.x, -point.y), color, Vector2.zero);

    private static void Segment(VertexHelper mesh, Vector2 a, Vector2 b, Color32 color)
    {
        var dir = (b - a).normalized;
        var side = new Vector2(-dir.y, dir.x) * 1.7f;
        int first = mesh.currentVertCount;
        Vertex(mesh, a + side, color);
        Vertex(mesh, a - side, color);
        Vertex(mesh, b - side, color);
        Vertex(mesh, b + side, color);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
