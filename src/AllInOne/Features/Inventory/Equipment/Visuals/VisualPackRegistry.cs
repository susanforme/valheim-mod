using System;
using System.Collections.Generic;
using AdventureBackpacks.API;
using UnityEngine;

namespace AllInOne.InventoryFeatures.Equipment;

internal static class VisualPackRegistry
{
	internal const string Native = "Native";

	private static readonly Dictionary<string, Dictionary<string, AssetBundle>> _bundleOverrides = new Dictionary<string, Dictionary<string, AssetBundle>>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> _defaultPacks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _embeddedResources = new HashSet<string>(AllInOne.CommunityPatch.PackAssets.ResourcesFor(typeof(VisualPackRegistry).Assembly), StringComparer.OrdinalIgnoreCase);

	private static string NormalizeId(string backpackId)
	{
		if (string.IsNullOrEmpty(backpackId))
		{
			return string.Empty;
		}
		if (backpackId.StartsWith("classic_", StringComparison.OrdinalIgnoreCase))
		{
			return backpackId.Substring(8);
		}
		return backpackId;
	}

	private static string MakeKey(string backpackId, ModelStyle modelStyle)
	{
		return $"{NormalizeId(backpackId)}:{(int)modelStyle}";
	}

	internal static void Register(string packName, string backpackId, ModelStyle modelStyle, AssetBundle bundle, bool isDefault = false)
	{
		if (!string.IsNullOrEmpty(packName) && !string.IsNullOrEmpty(backpackId) && !(bundle == null))
		{
			string key = MakeKey(backpackId, modelStyle);
			if (!_bundleOverrides.TryGetValue(key, out var value))
			{
				value = new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);
				_bundleOverrides[key] = value;
			}
			value[packName] = bundle;
			if (isDefault)
			{
				_defaultPacks[key] = packName;
			}
		}
	}

	internal static void Register(string packName, string targetBundleName, AssetBundle bundle, bool isDefault = false)
	{
		if (!string.IsNullOrEmpty(targetBundleName))
		{
			ModelStyle modelStyle = (targetBundleName.StartsWith("classic_", StringComparison.OrdinalIgnoreCase) ? ModelStyle.Classic : ModelStyle.Modern);
			Register(packName, NormalizeId(targetBundleName), modelStyle, bundle, isDefault);
		}
	}

	internal static string GetDefaultPackFor(string backpackId, ModelStyle modelStyle)
	{
		string key = MakeKey(backpackId, modelStyle);
		if (_defaultPacks.TryGetValue(key, out var value) && _bundleOverrides.TryGetValue(key, out var value2) && value2.ContainsKey(value))
		{
			return value;
		}
		return "Native";
	}

	internal static string GetDefaultPackFor(string targetBundleName)
	{
		ModelStyle modelStyle = (targetBundleName.StartsWith("classic_", StringComparison.OrdinalIgnoreCase) ? ModelStyle.Classic : ModelStyle.Modern);
		return GetDefaultPackFor(NormalizeId(targetBundleName), modelStyle);
	}

	internal static string[] GetAvailablePacksFor(string backpackId, ModelStyle modelStyle)
	{
		List<string> list = new List<string> { "Native" };
		string key = MakeKey(backpackId, modelStyle);
		if (_bundleOverrides.TryGetValue(key, out var value))
		{
			foreach (string key2 in value.Keys)
			{
				bool flag = false;
				for (int i = 0; i < list.Count; i++)
				{
					if (string.Equals(list[i], key2, StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list.Add(key2);
				}
			}
		}
		return list.ToArray();
	}

	internal static string[] GetAvailablePacksFor(string targetBundleName)
	{
		ModelStyle modelStyle = (targetBundleName.StartsWith("classic_", StringComparison.OrdinalIgnoreCase) ? ModelStyle.Classic : ModelStyle.Modern);
		return GetAvailablePacksFor(NormalizeId(targetBundleName), modelStyle);
	}

	internal static bool TryGetOverride(string packName, string backpackId, ModelStyle modelStyle, out AssetBundle bundle)
	{
		bundle = null;
		if (string.IsNullOrEmpty(packName) || string.Equals(packName, "Native", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(backpackId))
		{
			return false;
		}
		string key = MakeKey(backpackId, modelStyle);
		if (_bundleOverrides.TryGetValue(key, out var value) && value.TryGetValue(packName, out bundle))
		{
			return bundle != null;
		}
		return false;
	}

	internal static bool TryGetOverride(string packName, string targetBundleName, out AssetBundle bundle)
	{
		ModelStyle modelStyle = (targetBundleName.StartsWith("classic_", StringComparison.OrdinalIgnoreCase) ? ModelStyle.Classic : ModelStyle.Modern);
		return TryGetOverride(packName, NormalizeId(targetBundleName), modelStyle, out bundle);
	}

	internal static bool HasOverride(string packName, string backpackId, ModelStyle modelStyle)
	{
		AssetBundle bundle;
		return TryGetOverride(packName, backpackId, modelStyle, out bundle);
	}

	internal static bool HasOverride(string packName, string targetBundleName)
	{
		AssetBundle bundle;
		return TryGetOverride(packName, targetBundleName, out bundle);
	}

	internal static string GetNativeBundleName(string backpackId, ModelStyle modelStyle)
	{
		string text = NormalizeId(backpackId);
		if (modelStyle != ModelStyle.Classic)
		{
			return text;
		}
		return "classic_" + text;
	}

	internal static bool HasNativeBundle(string backpackId, ModelStyle modelStyle)
	{
		if (string.IsNullOrEmpty(backpackId))
		{
			return false;
		}
		string nativeBundleName = GetNativeBundleName(backpackId, modelStyle);
		return _embeddedResources.Contains("AdventureBackpacks.Assets.Bundles." + nativeBundleName);
	}

	internal static bool HasStyleSupport(string backpackId, ModelStyle modelStyle)
	{
		if (HasNativeBundle(backpackId, modelStyle))
		{
			return true;
		}
		string key = MakeKey(backpackId, modelStyle);
		if (_bundleOverrides.TryGetValue(key, out var value))
		{
			return value.Count > 0;
		}
		return false;
	}

	internal static ModelStyle ResolveEffectiveStyle(string backpackId, ModelStyle requestedStyle)
	{
		if (HasStyleSupport(backpackId, requestedStyle))
		{
			return requestedStyle;
		}
		ModelStyle modelStyle = ((requestedStyle != ModelStyle.Classic) ? ModelStyle.Classic : ModelStyle.Modern);
		if (HasStyleSupport(backpackId, modelStyle))
		{
			return modelStyle;
		}
		return requestedStyle;
	}

	internal static string ResolveBundle(string packName, string backpackId, ModelStyle modelStyle)
	{
		ModelStyle modelStyle2 = ResolveEffectiveStyle(backpackId, modelStyle);
		if (TryGetOverride(packName, backpackId, modelStyle2, out var bundle))
		{
			return bundle.name;
		}
		if (HasNativeBundle(backpackId, modelStyle2))
		{
			return GetNativeBundleName(backpackId, modelStyle2);
		}
		ModelStyle modelStyle3 = ((modelStyle2 != ModelStyle.Classic) ? ModelStyle.Classic : ModelStyle.Modern);
		if (TryGetOverride(packName, backpackId, modelStyle3, out var bundle2))
		{
			return bundle2.name;
		}
		if (HasNativeBundle(backpackId, modelStyle3))
		{
			return GetNativeBundleName(backpackId, modelStyle3);
		}
		return GetNativeBundleName(backpackId, modelStyle2);
	}
}
