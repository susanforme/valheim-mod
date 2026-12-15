using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class NativeArenaGround
{
	[HarmonyPatch(typeof(ZNetScene), "IsAreaReady")]
	private static class HoldNativeTeleportUntilGroundLoads
	{
		private static void Postfix(Vector3 __0, ref bool __result)
		{
			RiftClient riftClient = Plugin.Instance?.Client;
			if (__result && riftClient != null && riftClient.InTrial && riftClient.Run.HasCheckpoint && !riftClient.ArenaReady && Vector3.Distance(__0, RiftWire.Vec(riftClient.Run.Checkpoint)) < 80f)
			{
				__result = false;
			}
		}
	}

	private const string Marker = "dr_arena_ground";
	private static readonly MethodInfo operation = AccessTools.Method(typeof(TerrainComp), "DoOperation");
	private static readonly MethodInfo createObject = AccessTools.Method(typeof(ZNetScene), "CreateObject");
	private static readonly Dictionary<string, float> verifiedUntil = new Dictionary<string, float>();
	internal static void Reset()
	{
		verifiedUntil.Clear();
	}

	public static bool Ensure(ArenaSite site)
	{
		if (ZNet.instance.IsServer() && !BiomeArenaPlacement.CanPrepare(site))
		{
			return false;
		}
		Vector3 vector = RiftWire.Vec(site.Origin);
		if (!BiomeTerrain.Prepare(vector))
		{
			return false;
		}
		if (verifiedUntil.TryGetValue(site.Id, out var value) && Time.unscaledTime < value)
		{
			return true;
		}
		bool flag = IsLevel(vector) && CheckpointLevel(site);
		if (!ZNet.instance.IsServer())
		{
			if (flag)
			{
				verifiedUntil[site.Id] = Time.unscaledTime + 2f;
			}
			return flag;
		}
		List<Heightmap> list = new List<Heightmap>();
		Heightmap.FindHeightmap(vector, 38f, list);
		foreach (Heightmap map in list)
		{
			TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(map.transform.position);
			if (!terrainComp)
			{
				int prefab = map.m_terrainCompilerPrefab.name.GetStableHashCode();
				ZDO zDO = RiftWire.NetworkObjects().FirstOrDefault((ZDO z) => z.GetPrefab() == prefab && Vector3.Distance(z.GetPosition(), map.transform.position) < 1f);
				if (zDO != null)
				{
					ZNetView zNetView = ZNetScene.instance.FindInstance(zDO);
					GameObject gameObject = (zNetView ? zNetView.gameObject : ((GameObject)createObject.Invoke(ZNetScene.instance, new object[1] { zDO })));
					terrainComp = (gameObject ? gameObject.GetComponent<TerrainComp>() : null);
				}
				else
				{
					terrainComp = map.GetAndCreateTerrainCompiler();
				}
			}
			if (!terrainComp)
			{
				return false;
			}
			ZNetView component = terrainComp.GetComponent<ZNetView>();
			if (!component || !component.IsValid())
			{
				return false;
			}
			string text = component.GetZDO().GetString("dr_arena_ground");
			if (!(text == site.Id) || (!flag && (site.Stage != 6 || site.TerrainVersion != 1 || !AshlandsTileReady(map, vector))))
			{
				if (text.Length > 0 && text != site.Id)
				{
					throw new InvalidOperationException("⟦dr_text_039⟧");
				}
				component.ClaimOwnership();
				if (!component.IsOwner())
				{
					return false;
				}
				if (site.Stage == 6 && site.TerrainVersion == 1)
				{
					FortressFoundation.Level(terrainComp, map, vector, 38f, clearLava: true);
					component.GetZDO().Set("dr_arena_ground", site.Id);
					return false;
				}
				if (text != site.Id)
				{
					TerrainOp.Settings settings = new TerrainOp.Settings
					{
						m_smooth = true,
						m_smoothRadius = 38f,
						m_smoothPower = 3f,
						m_square = false,
						m_paintCleared = false
					};
					operation.Invoke(terrainComp, new object[3]
					{
						vector,
						Vector3.zero,
						settings
					});
					map.Poke();
				}
				TerrainOp.Settings settings2 = new TerrainOp.Settings
				{
					m_level = true,
					m_levelRadius = 32f,
					m_square = false,
					m_paintCleared = false
				};
				operation.Invoke(terrainComp, new object[3]
				{
					vector,
					Vector3.zero,
					settings2
				});
				map.Poke();
				component.GetZDO().Set("dr_arena_ground", site.Id);
			}
		}
		if (!flag)
		{
			Physics.SyncTransforms();
		}
		int num;
		if (!flag)
		{
			if (IsLevel(vector))
			{
				num = (CheckpointLevel(site) ? 1 : 0);
				if (num != 0)
				{
					goto IL_03c1;
				}
			}
			else
			{
				num = 0;
			}
			goto IL_03dc;
		}
		num = 1;
		goto IL_03c1;
		IL_03c1:
		verifiedUntil[site.Id] = Time.unscaledTime + 2f;
		goto IL_03dc;
		IL_03dc:
		return (byte)num != 0;
	}

	private static bool AshlandsTileReady(Heightmap map, Vector3 origin)
	{
		float num = (float)map.m_width * map.m_scale * 0.5f;
		for (float num2 = 0f - num; num2 <= num; num2 += 4f)
		{
			for (float num3 = 0f - num; num3 <= num; num3 += 4f)
			{
				Vector3 worldPos = map.transform.position + new Vector3(num2, 0f, num3);
				float num4 = worldPos.x - origin.x;
				float num5 = worldPos.z - origin.z;
				if (!(num4 * num4 + num5 * num5 > 1296f) && (!map.GetWorldHeight(worldPos, out var height) || Mathf.Abs(height - origin.y) > 0.35f || map.IsLava(worldPos)))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool CheckpointLevel(ArenaSite site)
	{
		if (!site.Ready || site.Checkpoint == null)
		{
			return true;
		}
		Vector3 point = RiftWire.Vec(site.Checkpoint);
		if (BiomeTerrain.TryFloor(point, out var floor, checkObstacles: false))
		{
			return Mathf.Abs(floor.y + 1.2f - point.y) < 1f;
		}
		return false;
	}

	public static bool IsLevel(Vector3 origin)
	{
		for (int i = -24; i <= 24; i += 4)
		{
			for (int j = -24; j <= 24; j += 4)
			{
				if (i * i + j * j <= 576 && (!BiomeTerrain.TryFloor(origin + new Vector3(i, 0f, j), out var floor, checkObstacles: false) || Math.Abs(floor.y - origin.y) > 0.35f))
				{
					return false;
				}
			}
		}
		return true;
	}
}
