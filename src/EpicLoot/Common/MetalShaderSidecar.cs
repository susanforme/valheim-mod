using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Common;

internal static class MetalShaderSidecar
{
	private const string Suffix = "_metal";

	private const string ForceArgument = "-force-metal-sidecar";

	private const string MockPrefix = "JVLmock_";

	private static readonly List<AssetBundle> _loadedSidecars = new List<AssetBundle>();

	private static readonly List<Material> _movedMaterials = new List<Material>();

	internal static void Apply(AssetBundle bundle, string filename, Assembly assembly)
	{
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Metal && !IsForced())
		{
			return;
		}
		string text = assembly.GetName().Name + "." + filename + "_metal";
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			byte[] binary;
			using (Stream stream = assembly.GetManifestResourceStream(text))
			{
				if (stream == null)
				{
					ModLogger.LogDebug("No Metal shaders are embedded for asset bundle '" + filename + "'.");
					return;
				}
				using MemoryStream memoryStream = new MemoryStream();
				stream.CopyTo(memoryStream);
				binary = memoryStream.ToArray();
			}
			AssetBundle assetBundle = AssetBundle.LoadFromMemory(binary);
			if (assetBundle == null)
			{
				ModLogger.LogError("Embedded Metal shaders '" + text + "' failed to load; '" + filename + "' will render pink.");
				return;
			}
			_loadedSidecars.Add(assetBundle);
			Dictionary<string, Shader> dictionary = new Dictionary<string, Shader>();
			Material[] array = assetBundle.LoadAllAssets<Material>();
			foreach (Material material in array)
			{
				if (material.shader != null)
				{
					dictionary[material.shader.name] = material.shader;
				}
			}
			HashSet<Material> hashSet = new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
			bundle.LoadAllAssets();
			int num = 0;
			SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.Ordinal);
			array = Resources.FindObjectsOfTypeAll<Material>();
			foreach (Material material2 in array)
			{
				Shader shader = material2.shader;
				if (shader == null || hashSet.Contains(material2))
				{
					continue;
				}
				if (dictionary.TryGetValue(shader.name, out var value))
				{
					if (!(shader == value))
					{
						int renderQueue = material2.renderQueue;
						material2.shader = value;
						material2.renderQueue = renderQueue;
						_movedMaterials.Add(material2);
						num++;
					}
				}
				else if (!shader.isSupported && !shader.name.StartsWith("JVLmock_", StringComparison.Ordinal))
				{
					sortedSet.Add(shader.name);
				}
			}
			ModLogger.LogInfo($"Moved {num} materials in asset bundle '{filename}' onto {dictionary.Count} Metal shaders " + $"in {stopwatch.Elapsed.TotalMilliseconds:0} ms.");
			if (sortedSet.Count > 0)
			{
				ModLogger.LogWarning("Asset bundle '" + filename + "' has materials using " + string.Join(", ", sortedSet) + ", which '" + text + "' has no Metal copy of, so they render pink. Rebuild the asset bundles.");
			}
		}
		catch (Exception ex)
		{
			ModLogger.LogError("Failed to apply Metal shaders '" + text + "': " + ex.Message);
		}
	}

	private static bool IsForced()
	{
		return Environment.GetCommandLineArgs().Any((string arg) => string.Equals(arg, "-force-metal-sidecar", StringComparison.OrdinalIgnoreCase));
	}
}
