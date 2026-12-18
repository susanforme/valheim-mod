using System.Collections.Generic;
using UnityEngine;

namespace ValheimWorks;

// Local metres, centred on the root. Keep probes just inside seams between adjacent floors.
internal readonly struct DeviceFootprint(int width, int depth)
{
    internal static readonly DeviceFootprint Foundry = new(3, 2);
    internal static DeviceFootprint For(WorkKind kind) => kind switch
    {
        WorkKind.Kettle or WorkKind.Kneader => new(3, 2),
        WorkKind.Prep => new(2, 1),
        WorkKind.Fish => new(2, 2),
        _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
    };

    internal const float Inset = .12f;
    internal Vector2 Feet => new(width * .5f - Inset, depth * .5f - Inset);
    internal Vector3 Size(float height) => new(width, height, depth);

    // One snap per metre, clockwise around the base. Odd dimensions deliberately
    // have no centre snap: it would shift a row by half a floor tile.
    internal IEnumerable<Vector3> Perimeter()
    {
        float x = width * .5f, z = depth * .5f;
        for (int i = 0; i < width; i++) yield return new Vector3(i - x, 0, -z);
        for (int i = 0; i < depth; i++) yield return new Vector3(x, 0, i - z);
        for (int i = 0; i < width; i++) yield return new Vector3(x - i, 0, z);
        for (int i = 0; i < depth; i++) yield return new Vector3(-x, 0, z - i);
    }
}
