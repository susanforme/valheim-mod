using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class ClutterBrush : MonoBehaviour
{
	internal const float MinRadius = 0.5f;

	internal const float MaxRadius = 20f;

	public string PrefabName;

	public float BaseRadius = 2f;

	public bool EraseMode;

	public bool ClearForestry;

	internal float CurrentRadius => Mathf.Clamp(BaseRadius + LandscapeTools.lastTotalDelta, 0.5f, 20f);
}
