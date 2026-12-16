using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class TpRoom : MonoBehaviour
{
	internal readonly Dictionary<string, KeyValuePair<Vector3, Quaternion>> Spots = new Dictionary<string, KeyValuePair<Vector3, Quaternion>>(StringComparer.OrdinalIgnoreCase);
}
