using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class ClutterDefinition
{
	public string PrefabName;

	public int Amount;

	public float ScaleMin;

	public float ScaleMax;

	public bool TerrainTilt;

	public bool SnapToWater;

	public float RandomOffset;

	public ClutterMesh[] Meshes;

	public GameObject Visual;
}
