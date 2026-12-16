using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class RuneBoardSet
{
	internal readonly SortedDictionary<int, RuneBoardSpot> Spots = new SortedDictionary<int, RuneBoardSpot>();

	internal string Key = "";

	internal Vector3 Meet;
}
