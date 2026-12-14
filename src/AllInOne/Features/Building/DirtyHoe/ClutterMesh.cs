using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.DirtyHoe;

internal sealed class ClutterMesh
{
	public Mesh Mesh;

	public Material Material;

	public Vector3 Scale;

	public ShadowCastingMode Shadows;

	public bool UseLod;

	public float LodMin;

	public float LodMax;

	public float Reach;
}
