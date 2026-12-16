using System.Reflection;
using SoftReferenceableAssets;
using UnityEngine;

namespace ImmersiveTrader;

internal static class LocationPrefab
{
	// The game renamed Name to name. Resolve once without requiring an external preloader.
	private static readonly PropertyInfo? AssetName =
		typeof(SoftReference<GameObject>).GetProperty("name") ??
		typeof(SoftReference<GameObject>).GetProperty("Name");

	internal static string Name(ZoneSystem.ZoneLocation location) =>
		AssetName?.GetValue(location.m_prefab) as string ?? location.m_prefabName ?? string.Empty;
}
