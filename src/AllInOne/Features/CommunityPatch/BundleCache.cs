using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Install before any integrated module opens its bundles. Never replace the source,
// take ownership of a caller's stream or redirect a request with a CRC/offset.
internal static class BundleCache
{
	private const long Minimum = 2 * 1024 * 1024;
	private const long Capacity = 2L * 1024 * 1024 * 1024;
	private static readonly HashSet<string> Pending = new(StringComparer.Ordinal);
	private static string directory;
	private static long bytes;
	private static int mainThread;
	[ThreadStatic] private static bool redirecting;

	internal static void Attach(Harmony harmony)
	{
		mainThread = Environment.CurrentManagedThreadId;
		foreach (var method in typeof(AssetBundle).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public))
		{
			if (method.Name is not ("LoadFromFile" or "LoadFromMemory" or "LoadFromStream") ||
				method.GetParameters().Length != 1 || method.ReturnType != typeof(AssetBundle)) continue;
			try { harmony.Patch(method, prefix: new HarmonyMethod(typeof(BundleCache), nameof(Load)) { priority = Priority.Last }); }
			catch (Exception ex) { AllInOnePlugin.Log.LogWarning(Loc.T("AllInOnePlugin.Patch_failed") + method.Name + " - " + ex.Message); }
		}
	}

	private static bool Load(object __0, ref AssetBundle __result, bool __runOriginal)
	{
		if (!__runOriginal || redirecting || !Performance.Bundles.Value || Environment.CurrentManagedThreadId != mainThread) return true;
		redirecting = true;
		try
		{
			string copy;
			switch (__0)
			{
				case byte[] data when data.LongLength >= Minimum:
					using (var memory = new MemoryStream(data, false)) copy = Find(memory);
					break;
				case Stream stream when stream.CanSeek && stream.CanRead && stream.Position == 0:
					try { copy = Find(stream); }
					finally { stream.Position = 0; }
					break;
				case string file when File.Exists(file):
					using (var disk = File.OpenRead(file)) copy = Find(disk);
					break;
				default: return true;
			}
			if (copy == null) return true;
			try
			{
				var bundle = AssetBundle.LoadFromFile(copy);
				if (bundle) { __result = bundle; return false; }
			}
			catch (Exception) { /* Retry with the caller's original bundle. */ }
			Delete(copy);
		}
		catch (Exception ex) { AllInOnePlugin.Log.LogDebug(ex); }
		finally { redirecting = false; }
		return true;
	}

	private static string Find(Stream input)
	{
		if (input.Length < Minimum || input.Length > Capacity / 2) return null;
		foreach (char c in "UnityFS\0") if (input.ReadByte() != c) return null;
		if (directory == null)
		{
			string path = Path.Combine(Paths.CachePath, "AllInOne", Application.unityVersion);
			Directory.CreateDirectory(path);
			foreach (var f in new DirectoryInfo(path).EnumerateFiles())
			{
				if (f.Extension == ".bundle") bytes += f.Length;
				else if (f.Extension == ".partial" && f.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-1)) Delete(f.FullName);
			}
			directory = path;
		}
		input.Position = 0;
		using var hash = SHA256.Create();
		string key = BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "");
		string target = Path.Combine(directory, key + ".bundle");
		if (File.Exists(target)) return target;
		long reservation = input.Length * 2;
		if (bytes + reservation > Capacity || !Pending.Add(target)) return null;
		// A unique source snapshot avoids racing an update to a pack on disk.
		string prefix = Path.Combine(directory, Guid.NewGuid().ToString("N"));
		string source = prefix + ".src.partial", output = prefix + ".lz4.partial";
		bytes += reservation;
		void Finish()
		{
			bytes -= reservation;
			Pending.Remove(target);
			Delete(source);
			Delete(output);
		}
		try
		{
			input.Position = 0;
			using (var dest = File.Create(source)) input.CopyTo(dest);
			var operation = AssetBundle.RecompressAssetBundleAsync(source, output, BuildCompression.LZ4Runtime);
			if (operation == null) { Finish(); return null; }
			operation.completed += _ =>
			{
				try
				{
					if (!operation.success || !File.Exists(output)) return;
					long length = new FileInfo(output).Length;
					if (length <= 0 || bytes - reservation + length > Capacity) return;
					File.Move(output, target);
					bytes += length;
				}
				catch (IOException) { /* Another game process may have published this copy. */ }
				catch (UnauthorizedAccessException) { }
				finally { Finish(); }
			};
		}
		catch { Finish(); throw; }
		return null;
	}

	private static void Delete(string temp)
	{
		try { File.Delete(temp); }
		catch (IOException) { }
		catch (UnauthorizedAccessException) { }
	}
}
