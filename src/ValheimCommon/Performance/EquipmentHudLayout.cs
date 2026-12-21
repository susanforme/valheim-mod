using System.Collections.Generic;
using UnityEngine;

namespace ValheimCommon.Performance;

// Follow the lifetime of the HUD, bars and pooled cells. Cloned bars receive
// the same callbacks without carrying references to the original HUD.
internal sealed class HudLayoutObserver : MonoBehaviour
{
    internal static event System.Action Changed;

    internal static void Watch(Transform target)
    {
        if (!target.TryGetComponent<HudLayoutObserver>(out _))
            target.gameObject.AddComponent<HudLayoutObserver>();
    }

    private void OnEnable() => Changed?.Invoke();
    private void OnDisable() => Changed?.Invoke();
    private void OnTransformChildrenChanged() => Changed?.Invoke();
    private void OnRectTransformDimensionsChange() => Changed?.Invoke();

    // Moving or scaling a bar does not necessarily resize its RectTransform.
    private void OnHotbarLayoutChanged() => Changed?.Invoke();
}

internal sealed class EquipmentHudLayout : MonoBehaviour
{
    private readonly List<HotkeyBar> _bars = new();
    private readonly List<RectTransform> _parts = new();
    private readonly List<Rect> _cells = new();
    private readonly Vector3[] _corners = new Vector3[4];
    private RectTransform _slot;
    private Vector2 _preferred;
    private bool _pending;

    internal static void SetPosition(RectTransform slot, EquipmentHudPreset preset)
    {
        if (!slot.TryGetComponent<EquipmentHudLayout>(out var layout))
            layout = slot.gameObject.AddComponent<EquipmentHudLayout>();
        layout._slot = slot;
        layout._preferred = new Vector2(preset.PosX, preset.PosY);
        layout.RequestLayout();
    }

    private void OnEnable()
    {
        HudLayoutObserver.Changed += RequestLayout;
        RequestLayout();
    }

    private void OnDisable()
    {
        HudLayoutObserver.Changed -= RequestLayout;
        if (_pending) Canvas.willRenderCanvases -= Rebuild;
        _pending = false;
    }

    // Subscribe for one render only, after the bars have finished moving.
    private void RequestLayout()
    {
        if (_pending || !_slot || !isActiveAndEnabled) return;
        _pending = true;
        Canvas.willRenderCanvases += Rebuild;
    }

    private void Rebuild()
    {
        Canvas.willRenderCanvases -= Rebuild;
        if (!_pending) return;
        try { PlaceSlot(); }
        finally { _pending = false; }
    }

    private void PlaceSlot()
    {
        var panel = (RectTransform)_slot.parent;
        HudLayoutObserver.Watch(panel.parent);
        panel.parent.GetComponentsInChildren(true, _bars);
        _cells.Clear();
        foreach (var bar in _bars)
        {
            // The bar's own rect does not include wrapped rows. Its visible
            // children are the actual cells, even without a publicized game DLL.
            var row = bar.transform;
            HudLayoutObserver.Watch(row);
            if (!row.gameObject.activeInHierarchy) continue;
            for (int i = 0; i < row.childCount; i++)
            {
                if (row.GetChild(i) is not RectTransform rect) continue;
                HudLayoutObserver.Watch(rect);
                if (rect.gameObject.activeSelf) _cells.Add(BoundsIn(panel, rect));
            }
        }

        // Include the progress label, which can extend below the scaled icon.
        // Always test the configured position so removing a bar restores it.
        var current = _slot.anchoredPosition;
        var position = _preferred;
        if (_cells.Count > 0)
        {
            _slot.GetComponentsInChildren(true, _parts);
            var bounds = BoundsIn(panel, _slot);
            foreach (var part in _parts)
            {
                if (part == _slot) continue;
                HudLayoutObserver.Watch(part);
                if (!part.gameObject.activeInHierarchy) continue;
                var rect = BoundsIn(panel, part);
                bounds.min = Vector2.Min(bounds.min, rect.min);
                bounds.max = Vector2.Max(bounds.max, rect.max);
            }
            bounds.position += _preferred - current;
            position.y += VerticalOffset(bounds, panel.rect, _cells);
        }
        if (current != position) _slot.anchoredPosition = position;
    }

    private Rect BoundsIn(RectTransform panel, RectTransform rect)
    {
        rect.GetWorldCorners(_corners);
        var min = panel.InverseTransformPoint(_corners[0]);
        var max = panel.InverseTransformPoint(_corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    internal static float VerticalOffset(Rect slot, Rect screen, List<Rect> cells)
    {
        const float gap = 8f;
        // A move past one row may hit another. Retry from the original position
        // going down if there isn't enough room above all intersecting rows.
        for (int direction = 1; direction >= -1; direction -= 2)
        {
            var candidate = slot;
            while (true)
            {
                float y = candidate.y;
                foreach (var cell in cells)
                {
                    if (!candidate.Overlaps(cell)) continue;
                    candidate.y = direction > 0 ? cell.yMax + gap : cell.yMin - gap - slot.height;
                }
                if (candidate.yMin < screen.yMin || candidate.yMax > screen.yMax) break;
                if (candidate.y == y) return candidate.y - slot.y;
            }
        }
        return 0;
    }
}
