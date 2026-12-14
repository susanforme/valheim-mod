using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static class PackAssets
{
	private static readonly Dictionary<string, AssetBundle> Bundles = new(StringComparer.Ordinal);
	private static readonly Dictionary<string, Shader> Shaders = new(StringComparer.Ordinal);
	private static bool indexedShaders;
	private static readonly string[] Embedded = typeof(PackAssets).Assembly.GetManifestResourceNames();

	// The manifest is immutable for the lifetime of the plugin. Treat the result as read-only.
	internal static string[] ResourcesFor(Assembly assembly) =>
		assembly == typeof(PackAssets).Assembly ? Embedded : assembly.GetManifestResourceNames();
	private static Dictionary<string, Assembly> prefabOwners;

	internal static AssetBundle BackpackBundle(string file, string folder)
	{
		string resource = "AdventureBackpacks." + (string.IsNullOrEmpty(folder) ? "" : folder + ".") + file;
		if (Bundles.TryGetValue(resource, out var bundle) && bundle) return bundle;
		foreach (var loaded in AssetBundle.GetAllLoadedAssetBundles())
			if (loaded && loaded.name == file) return Bundles[resource] = loaded;

		// Unity may still read this stream after LoadFromStream returns.
		var stream = typeof(PackAssets).Assembly.GetManifestResourceStream(resource);
		if (stream == null) return null;
		bundle = AssetBundle.LoadFromStream(stream);
		if (bundle) Bundles[resource] = bundle;
		else stream.Dispose();
		return bundle;
	}

	internal static Shader FindShader(string name)
	{
		if (Settings.Dedicated || string.IsNullOrEmpty(name)) return null;
		if (Shaders.TryGetValue(name, out var shader) && shader) return shader;
		shader = Shader.Find(name);
		if (shader) return Shaders[name] = shader;
		// Bundle-only shaders may not be in Shader.Find. Inspect resident objects once,
		// without loading every shader in every other mod's bundle.
		if (!indexedShaders)
		{
			foreach (var loaded in Resources.FindObjectsOfTypeAll<Shader>())
				if (loaded && !Shaders.ContainsKey(loaded.name)) Shaders.Add(loaded.name, loaded);
			indexedShaders = true;
		}
		return Shaders.TryGetValue(name, out shader) && shader ? shader : null;
	}

	internal static Assembly PrefabOwner(string prefab)
	{
		prefabOwners ??= BuildOwnerIndex();
		return prefabOwners.TryGetValue(prefab, out var owner) ? owner : null;
	}

	private static Dictionary<string, Assembly> BuildOwnerIndex()
	{
		var bundles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		var owners = new Dictionary<string, Assembly>(StringComparer.Ordinal);
		foreach (var bundle in AssetBundle.GetAllLoadedAssetBundles())
		{
			if (!bundle || bundle.isStreamedSceneAssetBundle || string.IsNullOrEmpty(bundle.name)) continue;
			string name = bundle.name;
			foreach (var path in bundle.GetAllAssetNames())
			{
				if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
				bundles[Path.GetFileNameWithoutExtension(path)] = name;
				owners[name] = null;
			}
		}
		// Multiple BepInEx plugin IDs can belong to the same assembly.
		var seen = new HashSet<Assembly>();
		var pending = new List<string>(owners.Keys);
		foreach (var plugin in Chainloader.PluginInfos.Values)
		{
			if (pending.Count == 0) break;
			if (!plugin.Instance) continue;
			var assembly = plugin.Instance.GetType().Assembly;
			if (!seen.Add(assembly) || assembly.IsDynamic) continue;
			string[] resources;
			try { resources = ResourcesFor(assembly); }
			catch (NotSupportedException) { continue; }
			foreach (var resource in resources)
				for (int i = pending.Count - 1; i >= 0; --i)
				{
					if (!resource.EndsWith(pending[i], StringComparison.Ordinal)) continue;
					owners[pending[i]] = assembly;
					pending.RemoveAt(i);
				}
		}
		var result = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
		foreach (var pair in bundles)
			if (owners[pair.Value] is Assembly owner) result.Add(pair.Key, owner);
		return result;
	}

	internal static void Reset()
	{
		Database.Clear();
		LongshipUpgrades.ItemNameTokens.Clear();
		WorldBudget.Reset();
		if (!Settings.Dedicated)
		{
			Client.BuildingBatch.Reset();
			Client.TerrainEdges.Reset();
			CraftFromContainers.ClearScene();
			QuickStackStore.ContainerFinder.AllContainers.Clear();
		}
		AspectPhase.Reset();
		Pheromones.Reset();
		AdventureBackpacks.Extensions.PlayerExtensions.Proxy = null;
		ModHooks.Reset();
		CreatureLevels.Reset();
		prefabOwners = null;
		Shaders.Clear();
		indexedShaders = false;
		Bundles.Clear();
	}
}

[HarmonyPatch(typeof(ZoneSystem), "OnDestroy")]
internal static class ClearCommunityCaches
{
	private static void Postfix() => PackAssets.Reset();
}
