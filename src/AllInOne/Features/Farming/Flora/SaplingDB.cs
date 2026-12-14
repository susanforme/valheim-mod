// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using UnityEngine;

namespace AllInOne.Flora;

internal sealed class SaplingDB : PrefabDB
{
	internal string source;

	internal float growTime;

	internal float growRadius;

	internal float minScale;

	internal float maxScale;

	internal GameObject[] grownPrefabs;
}
