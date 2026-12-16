using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// ImmersiveTrader 1.6.9 publishes a new table when the island layout changes.
// Its island height and paint calculations must stay on the original builder.
internal sealed class TraderTerrain
{
	private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
	private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
	private readonly Func<object[]> table;
	private readonly Func<bool> bypass, lab;
	private readonly FieldInfo x, z, reach;
	private object[] snapshot;
	private (float X, float Z, float Reach)[] islands;

	internal TraderTerrain(Assembly assembly)
	{
		var sea = assembly.GetType("HypnoCode.Sea.SeaTerrain", true);
		var world = assembly.GetType("HypnoCode.Sea.LabWorld", true);
		var site = assembly.GetType("HypnoCode.Sea.TerrainSite", true);
		table = (Func<object[]>)sea.GetProperty("Table", Static).GetGetMethod(true).CreateDelegate(typeof(Func<object[]>));
		bypass = (Func<bool>)sea.GetProperty("Bypass", Static).GetGetMethod(true).CreateDelegate(typeof(Func<bool>));
		lab = (Func<bool>)world.GetProperty("On", Static).GetGetMethod(true).CreateDelegate(typeof(Func<bool>));
		x = site.GetField("X", Instance);
		z = site.GetField("Z", Instance);
		reach = site.GetField("Reach", Instance);
		if (x?.FieldType != typeof(float) || z?.FieldType != typeof(float) || reach?.FieldType != typeof(float))
			throw new MissingFieldException(site.FullName);
	}

	// Called under CpuWork's exclusive reservation. Include the last vertex and
	// a one-metre margin so a boundary rounded to float never loses a sample.
	internal bool Outside(Vector3 origin, int width, float scale)
	{
		if (bypass() || lab() || !(scale > 0)) return false;
		var current = table();
		if (current == null) return false;
		if (snapshot != current)
		{
			var next = new (float, float, float)[current.Length];
			for (int i = 0; i < current.Length; i++)
			{
				var site = current[i];
				next[i] = ((float)x.GetValue(site), (float)z.GetValue(site), (float)reach.GetValue(site));
			}
			islands = next;
			snapshot = current;
		}
		double length = (double)width * scale;
		foreach (var site in islands)
		{
			double r = Math.Abs((double)site.Reach) + 1;
			if (site.X + r < origin.x || site.X - r > origin.x + length ||
				site.Z + r < origin.z || site.Z - r > origin.z + length) continue;
			return false;
		}
		return true;
	}

	internal bool Unchanged() => !bypass() && !lab() && snapshot == table();

	internal static bool Known(string target, string type) => target switch
	{
		"Initialize" => type is "HypnoCode.Sea.SeaLabPatches+Init" or "HypnoCode.Sea.SeaTerrainPatches+Init",
		"GetBiome" => type is "HypnoCode.Sea.SeaLabPatches+Biome" or "HypnoCode.Sea.SeaTerrainPatches+Biome",
		"GetBiomeHeight" => type is "HypnoCode.Sea.SeaLabPatches+BiomeHeight" or "HypnoCode.Sea.SeaTerrainPatches+BiomeHeight",
		"GetBiomeSector" => type == "HypnoCode.Sea.SeaTerrainPatches+Sector",
		"GetTerrainDelta" => type == "ImmersiveTrader.Patches.CampKeepOut",
		_ => false
	};

	internal static bool Compatible(MethodBase target, Patches patches, ref TraderTerrain trader)
	{
		if (target.DeclaringType != typeof(WorldGenerator) || patches.Prefixes.Count != 0 ||
			patches.Finalizers.Count != 0 || patches.Transpilers.Count != 0 || patches.ILManipulators.Count != 0) return false;
		foreach (var patch in patches.Postfixes)
		{
			var method = patch.PatchMethod;
			var type = method?.DeclaringType;
			if (type == null || patch.owner != ModHooks.Trader || method.Name != "Postfix" ||
				!Known(target.Name, type.FullName) || !ModHooks.Matches(patch.owner, "1.6.9", type.Assembly)) return false;
			try { trader ??= new TraderTerrain(type.Assembly); }
			catch (Exception) { return false; }
		}
		return trader != null;
	}
}
