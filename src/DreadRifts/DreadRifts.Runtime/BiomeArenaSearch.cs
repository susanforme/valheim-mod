using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DreadRifts.Core;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class BiomeArenaSearch
{
	public const int MaximumAttempts = 150000;
	private readonly System.Random random;
	private readonly int stage;
	private readonly float startedAt = Time.unscaledTime;
	public readonly Dictionary<string, int> Rejections = new Dictionary<string, int>();
	public int Attempts { get; private set; }
	public bool Exhausted
	{
		get
		{
			if (Attempts < 150000)
			{
				return Time.unscaledTime - startedAt >= 90f;
			}
			return true;
		}
	}

	public float BestHeightRange { get; private set; } = float.PositiveInfinity;
	public string Diagnostic => "attempts=" + Attempts + " best_height_range=" + BestHeightRange + " rejected=" + string.Join(",", Rejections.Select((KeyValuePair<string, int> x) => x.Key + ":" + x.Value));
	private void Reject(string reason)
	{
		Rejections[reason] = ((!Rejections.TryGetValue(reason, out var value)) ? 1 : (value + 1));
	}

	public BiomeArenaSearch(int seed, int stage, int retry = 0)
	{
		this.stage = stage;
		random = new System.Random(seed + stage * 7919 + retry * 104729);
	}

	public Vector3? Step(IEnumerable<ArenaSite> reserved, int budgetMs = 10)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (!Exhausted && stopwatch.ElapsedMilliseconds < budgetMs)
		{
			Attempts++;
			float num = ((stage == 0) ? 500 : ((stage == 1) ? 800 : ((stage == 2) ? 2000 : ((stage == 3) ? 1000 : ((stage == 4) ? 3200 : ((stage == 6) ? 6600 : 6200))))));
			float num2 = ((stage == 0) ? 4300 : ((stage == 1) ? 6000 : ((stage == 2) ? 7200 : ((stage == 4) ? 7900 : ((stage == 6) ? 9850 : 9650)))));
			float num3 = Mathf.Sqrt(Mathf.Lerp(num * num, num2 * num2, (float)random.NextDouble()));
			float f = (float)random.NextDouble() * (float)Math.PI * 2f;
			if (stage == 6)
			{
				float num4 = Mathf.Acos(6500f / num3);
				f = (float)Math.PI + Mathf.Lerp(0f - num4, num4, (float)random.NextDouble());
			}
			Vector3 point = new Vector3(Mathf.Sin(f) * num3, 0f, Mathf.Cos(f) * num3);
			if ((stage == 6 && point.z > -6500f) || (stage == 7 && point.z < 6500f))
			{
				Reject("latitude");
				continue;
			}
			if (WorldGenerator.instance.GetBiome(point) != BiomeTerrain.StageBiome(stage))
			{
				Reject("biome");
				continue;
			}
			if (reserved.Any((ArenaSite x) => HorizontalDistance(RiftWire.Vec(x.Origin), point) < 160f))
			{
				Reject("arena");
				continue;
			}
			if (ZoneSystem.instance.m_locationInstances.Values.Any((ZoneSystem.LocationInstance x) => HorizontalDistance(x.m_position, point) < Math.Max((x.m_location.m_iconAlways || x.m_location.m_unique) ? 180f : 55f, x.m_location.m_exteriorRadius + 45f)))
			{
				Reject("location");
				continue;
			}
			bool flag = BiomeTerrain.SuitableGeneratedGround(point, stage, out var averageHeight, out var reason, out var range);
			BestHeightRange = Math.Min(BestHeightRange, range);
			if (!flag)
			{
				Reject(reason);
				continue;
			}
			point.y = averageHeight;
			if (!BiomeArenaPlacement.IsFreshFootprint(point))
			{
				Reject("generated");
				continue;
			}
			if (RiftWire.NetworkObjects().Any((ZDO x) => (x.GetLong(ZDOVars.s_creator, 0L) != 0L || x.GetString("dr_fortress_id").Length > 0 || x.GetString("dr_cargo_fort").Length > 0) && HorizontalDistance(x.GetPosition(), point) < 140f))
			{
				Reject("player_property");
				continue;
			}
			return point;
		}
		return null;
	}

	private static float HorizontalDistance(Vector3 a, Vector3 b)
	{
		return new Vector2(a.x - b.x, a.z - b.z).magnitude;
	}
}
