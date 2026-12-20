using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Common;

public static class AssetBundleLoader
{
	private static readonly List<Stream> _liveStreams = new List<Stream>();

	public static AssetBundle LoadFromResources(string filename, Assembly assembly)
	{
		if (assembly == null)
		{
			throw new ArgumentNullException("assembly");
		}
		string text = assembly.GetName().Name + "." + filename;
		try
		{
			Stream manifestResourceStream = assembly.GetManifestResourceStream(text);
			if (manifestResourceStream == null)
			{
				ModLogger.LogError("Embedded asset bundle '" + text + "' not found in " + assembly.GetName().Name + ".");
				return null;
			}
			AssetBundle assetBundle = AssetBundle.LoadFromStream(manifestResourceStream);
			if (assetBundle == null)
			{
				manifestResourceStream.Dispose();
				ModLogger.LogError("Embedded asset bundle '" + text + "' failed to load.");
				return null;
			}
			_liveStreams.Add(manifestResourceStream);
			MetalShaderSidecar.Apply(assetBundle, filename, assembly);
			return assetBundle;
		}
		catch (Exception ex)
		{
			ModLogger.LogError("Failed to load embedded asset bundle '" + text + "': " + ex.Message);
			return null;
		}
	}

	public static AssetBundle LoadFromResourcesInMemory(string filename, Assembly assembly)
	{
		if (assembly == null)
		{
			throw new ArgumentNullException("assembly");
		}
		string text = assembly.GetName().Name + "." + filename;
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			byte[] array;
			using (Stream stream = assembly.GetManifestResourceStream(text))
			{
				if (stream == null)
				{
					ModLogger.LogError("Embedded asset bundle '" + text + "' not found in " + assembly.GetName().Name + ".");
					return null;
				}
				array = new byte[stream.Length];
				int i;
				int num;
				for (i = 0; i < array.Length; i += num)
				{
					num = stream.Read(array, i, array.Length - i);
					if (num <= 0)
					{
						break;
					}
				}
				if (i < array.Length)
				{
					ModLogger.LogError($"Embedded asset bundle '{text}' ended after {i} of {array.Length} bytes.");
					return null;
				}
			}
			AssetBundle assetBundle = AssetBundle.LoadFromMemory(array);
			if (assetBundle == null)
			{
				ModLogger.LogError("Embedded asset bundle '" + text + "' failed to load.");
				return null;
			}
			ModLogger.LogDebug($"Loaded embedded asset bundle '{text}' ({array.Length / 1024} KB) from memory in {stopwatch.Elapsed.TotalMilliseconds:0} ms.");
			MetalShaderSidecar.Apply(assetBundle, filename, assembly);
			return assetBundle;
		}
		catch (Exception ex)
		{
			ModLogger.LogError("Failed to load embedded asset bundle '" + text + "': " + ex.Message);
			return null;
		}
	}

	public static AssetBundle LoadIntoContext(string filename, Assembly assembly)
	{
		AssetBundle assetBundle = LoadFromResources(filename, assembly);
		if (assetBundle != null)
		{
			ModContext.AssetBundle = assetBundle;
		}
		return assetBundle;
	}
}
