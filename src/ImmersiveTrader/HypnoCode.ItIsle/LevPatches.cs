using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevPatches
{
	[HarmonyPatch(typeof(Heightmap), "FindHeightmap", new Type[] { typeof(Vector3) })]
	internal static class FindOne
	{
		private static void Postfix(Vector3 point, ref Heightmap __result)
		{
			if (LevIsland.All.Count == 0)
			{
				return;
			}
			if (binding != null)
			{
				LevIsland levIsland = LevIsland.WithMiddle(binding.transform.position);
				if (levIsland != null)
				{
					__result = levIsland.Ground;
				}
				else if (LevIsland.Of(__result) != null)
				{
					__result = WorldGround(point);
				}
			}
			else
			{
				LevIsland levIsland2 = LevIsland.At(point);
				if (levIsland2 != null)
				{
					__result = levIsland2.Ground;
				}
				else if (LevIsland.Of(__result) != null)
				{
					__result = WorldGround(point);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Heightmap), "FindHeightmap", new Type[]
	{
		typeof(Vector3),
		typeof(float),
		typeof(List<Heightmap>)
	})]
	internal static class FindMany
	{
		private static void Postfix(Vector3 point, List<Heightmap> heightmaps)
		{
			if (LevIsland.All.Count == 0)
			{
				return;
			}
			LevIsland levIsland = LevIsland.At(point);
			if (levIsland != null)
			{
				heightmaps.Clear();
				heightmaps.Add(levIsland.Ground);
			}
			else
			{
				heightmaps.RemoveAll((Heightmap map) => LevIsland.Of(map) != null);
			}
		}
	}

	[HarmonyPatch(typeof(TerrainComp), "FindTerrainCompiler")]
	internal static class FindCompiler
	{
		private static void Postfix(Vector3 pos, ref TerrainComp __result)
		{
			if (!LevIsland.IsZoneSpot(pos))
			{
				LevIsland levIsland = LevIsland.WithMiddle(pos) ?? LevIsland.At(pos);
				if (levIsland != null)
				{
					__result = null;
					{
						foreach (TerrainComp item in Compilers())
						{
							if (item != null && LevIsland.WithMiddle(item.transform.position) == levIsland)
							{
								__result = item;
								break;
							}
						}
						return;
					}
				}
			}
			if (__result == null || !LevIsland.IsIslandSpot(__result.transform.position))
			{
				return;
			}
			__result = null;
			foreach (TerrainComp item2 in Compilers())
			{
				if (!(item2 == null) && !LevIsland.IsIslandSpot(item2.transform.position))
				{
					Vector3 position = item2.transform.position;
					Heightmap heightmap = LevIsland.GroundOf(item2);
					float num = ((heightmap != null) ? ((float)heightmap.m_width * heightmap.m_scale * 0.5f) : 32f);
					if (Mathf.Abs(pos.x - position.x) <= num && Mathf.Abs(pos.z - position.z) <= num)
					{
						__result = item2;
						break;
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(TerrainComp), "Awake")]
	internal static class CompilerWakes
	{
		private static bool Prefix(TerrainComp __instance)
		{
			Vector3 position = __instance.transform.position;
			if (LevIsland.IsIslandSpot(position) && LevIsland.WithMiddle(position) == null)
			{
				__instance.enabled = false;
				if (!Waiting.Contains(__instance))
				{
					Waiting.Add(__instance);
				}
				return false;
			}
			binding = __instance;
			return true;
		}

		private static void Finalizer()
		{
			binding = null;
		}
	}

	[HarmonyPatch(typeof(Heightmap), "RebuildCollisionMesh")]
	internal static class Cut
	{
		private static void Postfix(Heightmap __instance)
		{
			LevIsland levIsland = LevIsland.Of(__instance);
			if (levIsland == null)
			{
				return;
			}
			Mesh mesh = CollisionMesh.GetValue(__instance) as Mesh;
			if (mesh == null)
			{
				return;
			}
			Vector3[] vertices = mesh.vertices;
			int[] indices = mesh.GetIndices(0);
			Vector3 position = __instance.transform.position;
			bool[] array = new bool[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				array[i] = levIsland.InMesh(position + vertices[i]);
			}
			LevCastle component = levIsland.GetComponent<LevCastle>();
			if (component != null && component.Layout == LevLayout.Mistvale && levIsland.Shape is LevCastleShape levCastleShape)
			{
				for (int j = 0; j < vertices.Length; j++)
				{
					Vector3 local = levIsland.Local(position + vertices[j]);
					if (!(Mathf.Abs(local.x) > 21f) && !(Mathf.Abs(local.z) > 21f))
					{
						vertices[j] += levIsland.transform.TransformDirection(levCastleShape.MistvaleWallOffset(local));
					}
				}
				mesh.vertices = vertices;
			}
			List<int> list = new List<int>(indices.Length);
			for (int k = 0; k + 2 < indices.Length; k += 3)
			{
				if (array[indices[k]] || array[indices[k + 1]] || array[indices[k + 2]])
				{
					list.Add(indices[k]);
					list.Add(indices[k + 1]);
					list.Add(indices[k + 2]);
				}
			}
			mesh.SetIndices(list.ToArray(), MeshTopology.Triangles, 0);
			MeshCollider meshCollider = SolidField.GetValue(__instance) as MeshCollider;
			if (meshCollider != null)
			{
				meshCollider.sharedMesh = null;
				meshCollider.sharedMesh = mesh;
			}
		}
	}

	private static readonly FieldInfo MapList = AccessTools.Field(typeof(Heightmap), "s_heightmaps");

	private static readonly FieldInfo CompilerList = AccessTools.Field(typeof(TerrainComp), "s_instances");

	private static readonly MethodInfo CompilerAwake = AccessTools.Method(typeof(TerrainComp), "Awake");

	private static readonly FieldInfo CollisionMesh = AccessTools.Field(typeof(Heightmap), "m_collisionMesh");

	private static readonly FieldInfo SolidField = AccessTools.Field(typeof(Heightmap), "m_collider");

	private static readonly List<TerrainComp> Waiting = new List<TerrainComp>();

	private static TerrainComp binding;

	private static List<Heightmap> Maps()
	{
		return (List<Heightmap>)MapList.GetValue(null);
	}

	private static List<TerrainComp> Compilers()
	{
		return (List<TerrainComp>)CompilerList.GetValue(null);
	}

	internal static void Forget()
	{
		Waiting.Clear();
		binding = null;
	}

	private static Heightmap WorldGround(Vector3 point)
	{
		foreach (Heightmap item in Maps())
		{
			if (item != null && LevIsland.Of(item) == null && item.IsPointInside(point))
			{
				return item;
			}
		}
		return null;
	}

	internal static void BindWaiting(LevIsland island)
	{
		for (int num = Waiting.Count - 1; num >= 0; num--)
		{
			TerrainComp terrainComp = Waiting[num];
			if (terrainComp == null)
			{
				Waiting.RemoveAt(num);
			}
			else if (!(LevIsland.WithMiddle(terrainComp.transform.position) != island))
			{
				Waiting.RemoveAt(num);
				terrainComp.enabled = true;
				CompilerAwake.Invoke(terrainComp, null);
				Host.Log.LogInfo("lev island: the island's saved terrain changes are put back.");
			}
		}
		foreach (TerrainComp item in Compilers())
		{
			if (item != null && LevIsland.WithMiddle(item.transform.position) == island && LevIsland.GroundOf(item) == null)
			{
				LevIsland.SetGround(item, island.Ground);
				island.Ground.Poke(1);
			}
		}
	}
}
