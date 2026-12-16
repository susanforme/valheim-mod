using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class GroundReseat : MonoBehaviour
{
	private sealed class Kind
	{
		internal bool Natural;

		internal bool Hangs;

		internal List<float> Offsets = new List<float>();
	}

	private const float Every = 3f;

	private const float Stood = 0.5f;

	private const float Hang = 6f;

	private const float Least = 0.05f;

	private const float Interiors = 3000f;

	private static readonly Dictionary<Heightmap, float[]> Changes = new Dictionary<Heightmap, float[]>();

	private static readonly List<Vector3> Marked = new List<Vector3>();

	private static float[] before = Array.Empty<float>();

	private static bool due;

	private static readonly AccessTools.FieldRef<Heightmap, HeightmapBuilder.HMBuildData> Build = AccessTools.FieldRefAccess<Heightmap, HeightmapBuilder.HMBuildData>("m_buildData");

	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	private static readonly AccessTools.FieldRef<LocationProxy, GameObject> ProxyInstance = AccessTools.FieldRefAccess<LocationProxy, GameObject>("m_instance");

	private readonly Dictionary<int, Kind> kinds = new Dictionary<int, Kind>();

	private Dictionary<int, List<ZoneSystem.ZoneVegetation>>? vegetation;

	private Dictionary<ZNetView, float> moved = new Dictionary<ZNetView, float>();

	private float next;

	internal static void Mark(Vector3 at, float reach)
	{
		Vector3 item = new Vector3(at.x, reach, at.z);
		if (!Marked.Contains(item))
		{
			Marked.Add(item);
		}
	}

	internal static void Before(Heightmap map)
	{
		if (map.IsDistantLod || map.m_scale != 1f)
		{
			return;
		}
		int num = map.m_width + 1;
		if (before.Length != num * num)
		{
			before = new float[num * num];
		}
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				before[i * num + j] = map.GetHeight(j, i);
			}
		}
	}

	internal static void After(Heightmap map)
	{
		if (map.IsDistantLod || map.m_scale != 1f)
		{
			return;
		}
		int num = map.m_width + 1;
		List<float> list = Build(map)?.m_baseHeights;
		if (list == null || list.Count != num * num || before.Length != num * num)
		{
			return;
		}
		Vector3 position = map.transform.position;
		float num2 = position.x - (float)(map.m_width / 2);
		float num3 = position.z - (float)(map.m_width / 2);
		List<(float, float, float, bool)> list2 = new List<(float, float, float, bool)>();
		foreach (TerrainModifier allInstance in TerrainModifier.GetAllInstances())
		{
			if (!(allInstance == null) && allInstance.enabled && allInstance.name.StartsWith("ImmersiveTrader_", StringComparison.Ordinal))
			{
				float num4 = Mathf.Max(allInstance.m_level ? allInstance.m_levelRadius : 0f, allInstance.m_smooth ? allInstance.m_smoothRadius : 0f);
				if (num4 > 0f)
				{
					list2.Add((allInstance.transform.position.x, allInstance.transform.position.z, num4, allInstance.m_square));
				}
			}
		}
		foreach (Vector3 item in Marked)
		{
			list2.Add((item.x, item.z, item.y, false));
		}
		float[] array = new float[num * num];
		bool flag = false;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num5 = i * num + j;
				float height = map.GetHeight(j, i);
				bool flag2 = Mathf.Abs(height - before[num5]) > 0.001f;
				int num6 = 0;
				while (!flag2 && num6 < list2.Count)
				{
					(float, float, float, bool) tuple = list2[num6];
					float num7 = Mathf.Abs(num2 + (float)j - tuple.Item1);
					float num8 = Mathf.Abs(num3 + (float)i - tuple.Item2);
					flag2 = (tuple.Item4 ? (num7 <= tuple.Item3 && num8 <= tuple.Item3) : (num7 * num7 + num8 * num8 <= tuple.Item3 * tuple.Item3));
					num6++;
				}
				if (flag2)
				{
					array[num5] = height - list[num5];
					if (Mathf.Abs(array[num5]) >= 0.05f)
					{
						flag = true;
					}
				}
			}
		}
		bool flag3 = Changes.ContainsKey(map);
		if (flag)
		{
			Changes[map] = array;
		}
		else
		{
			Changes.Remove(map);
		}
		if (flag || flag3)
		{
			due = true;
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(position, (float)map.m_width * 0.72f);
			}
		}
	}

	internal static void Appeared(Vector3 at)
	{
		if (due || Changes.Count == 0)
		{
			return;
		}
		foreach (Heightmap key in Changes.Keys)
		{
			if (!(key == null))
			{
				Vector3 position = key.transform.position;
				float num = key.m_width / 2;
				if (!(Mathf.Abs(at.x - position.x) > num) && !(Mathf.Abs(at.z - position.z) > num))
				{
					due = true;
					break;
				}
			}
		}
	}

	private static bool GroundAt(Vector3 at, out float was, out float now)
	{
		was = (now = 0f);
		foreach (KeyValuePair<Heightmap, float[]> change in Changes)
		{
			Heightmap key = change.Key;
			float tx;
			float tz;
			if (!(key == null))
			{
				Vector3 position = key.transform.position;
				float num = at.x - (position.x - (float)(key.m_width / 2));
				float num2 = at.z - (position.z - (float)(key.m_width / 2));
				if (!(num < 0f) && !(num2 < 0f) && !(num > (float)key.m_width) && !(num2 > (float)key.m_width))
				{
					int num3 = Mathf.Min((int)num, key.m_width - 1);
					int num4 = Mathf.Min((int)num2, key.m_width - 1);
					int num5 = key.m_width + 1;
					tx = num - (float)num3;
					tz = num2 - (float)num4;
					float[] value = change.Value;
					now = position.y + Blend(key.GetHeight(num3, num4), key.GetHeight(num3 + 1, num4), key.GetHeight(num3, num4 + 1), key.GetHeight(num3 + 1, num4 + 1));
					was = now - Blend(value[num4 * num5 + num3], value[num4 * num5 + num3 + 1], value[(num4 + 1) * num5 + num3], value[(num4 + 1) * num5 + num3 + 1]);
					return true;
				}
			}
			float Blend(float a, float b, float c, float d)
			{
				return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
			}
		}
		return false;
	}

	private static float Shift(Vector3 saved, List<float> offsets)
	{
		if (!GroundAt(saved, out var was, out var now) || Mathf.Abs(now - was) < 0.05f)
		{
			return 0f;
		}
		foreach (float offset in offsets)
		{
			float num = Mathf.Abs(saved.y - offset - was);
			float num2 = Mathf.Abs(saved.y - offset - now);
			if (num <= 0.5f && num < num2)
			{
				return now - was;
			}
		}
		return 0f;
	}

	private Kind KindOf(int hash)
	{
		if (kinds.TryGetValue(hash, out Kind value))
		{
			return value;
		}
		if (vegetation == null)
		{
			vegetation = new Dictionary<int, List<ZoneSystem.ZoneVegetation>>();
			foreach (ZoneSystem.ZoneVegetation item in ZoneSystem.instance.m_vegetation)
			{
				if (!(item?.m_prefab == null))
				{
					int stableHashCode = item.m_prefab.name.GetStableHashCode();
					if (!vegetation.TryGetValue(stableHashCode, out List<ZoneSystem.ZoneVegetation> value2))
					{
						value2 = (vegetation[stableHashCode] = new List<ZoneSystem.ZoneVegetation>());
					}
					value2.Add(item);
				}
			}
		}
		Kind kind = new Kind();
		GameObject prefab = ZNetScene.instance.GetPrefab(hash);
		if (prefab != null)
		{
			bool flag = vegetation.TryGetValue(hash, out List<ZoneSystem.ZoneVegetation> value3);
			Rigidbody component = prefab.GetComponent<Rigidbody>();
			bool flag2 = prefab.GetComponent<Character>() != null || prefab.GetComponent<ItemDrop>() != null || (component != null && !component.isKinematic);
			kind.Natural = !flag2 && (flag || NativeObjects.IsNaturalPrefab(ZNetScene.instance, hash, loosePickables: true));
			kind.Hangs = prefab.name.StartsWith("GuckSack", StringComparison.OrdinalIgnoreCase) || prefab.name.IndexOf("web", StringComparison.OrdinalIgnoreCase) >= 0;
			if (flag)
			{
				foreach (ZoneSystem.ZoneVegetation item2 in value3)
				{
					kind.Offsets.Add(item2.m_groundOffset);
					if (item2.m_snapToStaticSolid)
					{
						kind.Hangs = true;
					}
				}
			}
			else
			{
				kind.Offsets.Add(0f);
			}
		}
		kinds[hash] = kind;
		return kind;
	}

	private void Update()
	{
		if (!due || Time.time < next || ZNetScene.instance == null || ZoneSystem.instance == null)
		{
			return;
		}
		due = false;
		next = Time.time + 3f;
		if (Changes.Count == 0 && moved.Count == 0)
		{
			return;
		}
		List<Heightmap> list = new List<Heightmap>();
		foreach (Heightmap key in Changes.Keys)
		{
			if (key == null)
			{
				list.Add(key);
			}
		}
		foreach (Heightmap item in list)
		{
			Changes.Remove(item);
		}
		Look();
	}

	private void Look()
	{
		List<ZNetView> list = new List<ZNetView>(Instances(ZNetScene.instance).Values);
		Dictionary<ZNetView, float> dictionary = new Dictionary<ZNetView, float>();
		List<(int, Vector3, float)> list2 = new List<(int, Vector3, float)>();
		List<(Vector3, float)> list3 = new List<(Vector3, float)>();
		List<(ZNetView, Vector3)> list4 = new List<(ZNetView, Vector3)>();
		int stableHashCode = ZoneSystem.instance.m_locationProxyPrefab.name.GetStableHashCode();
		List<float> offsets = new List<float> { 0f };
		foreach (ZNetView item3 in list)
		{
			if (item3 == null || !item3.IsValid() || item3.GetZDO().GetPrefab() != stableHashCode)
			{
				continue;
			}
			float num = Shift(item3.GetZDO().GetPosition(), offsets);
			if (num == 0f || !item3.TryGetComponent<LocationProxy>(out var component))
			{
				continue;
			}
			GameObject gameObject = ProxyInstance(component);
			if (gameObject == null || gameObject.GetComponentInChildren<TraderCampBlueprint>(includeInactive: true) != null || gameObject.GetComponentInChildren<CampSlopes>(includeInactive: true) != null || gameObject.GetComponentInChildren<TraderLocationAnchor>(includeInactive: true) != null)
			{
				continue;
			}
			dictionary[item3] = num;
			moved.TryGetValue(item3, out var value);
			ZNetView[] componentsInChildren = gameObject.GetComponentsInChildren<ZNetView>(includeInactive: true);
			foreach (ZNetView zNetView in componentsInChildren)
			{
				if (!(zNetView.GetComponent<DungeonGenerator>() != null))
				{
					list2.Add((Utils.GetPrefabName(zNetView.gameObject).GetStableHashCode(), zNetView.transform.position - Vector3.up * value, num));
				}
			}
		}
		foreach (ZNetView item4 in list)
		{
			if (item4 == null || !item4.IsValid())
			{
				continue;
			}
			ZDO zDO = item4.GetZDO();
			int prefab = zDO.GetPrefab();
			if (prefab == stableHashCode)
			{
				continue;
			}
			Vector3 position = zDO.GetPosition();
			if (position.y > 3000f || NativeObjects.PlayerPlaced(zDO))
			{
				continue;
			}
			bool flag = false;
			foreach (var item5 in list2)
			{
				if (item5.Item1 == prefab && Mathf.Abs(item5.Item2.x - position.x) <= 0.5f && Mathf.Abs(item5.Item2.z - position.z) <= 0.5f && Mathf.Abs(item5.Item2.y - position.y) <= 3f)
				{
					dictionary[item4] = item5.Item3;
					flag = true;
					break;
				}
			}
			if (flag)
			{
				continue;
			}
			Kind kind = KindOf(prefab);
			if (kind.Natural)
			{
				float num2 = Shift(position, kind.Offsets);
				if (num2 != 0f)
				{
					dictionary[item4] = num2;
					list3.Add((position, num2));
				}
				else if (kind.Hangs)
				{
					list4.Add((item4, position));
				}
			}
		}
		foreach (var item6 in list4)
		{
			ZNetView item = item6.Item1;
			Vector3 item2 = item6.Item2;
			float num3 = 36f;
			float num4 = 0f;
			foreach (var item7 in list3)
			{
				float num5 = item7.Item1.x - item2.x;
				float num6 = item7.Item1.z - item2.z;
				float num7 = num5 * num5 + num6 * num6;
				if (num7 < num3)
				{
					num3 = num7;
					num4 = item7.Item2;
				}
			}
			if (num4 != 0f)
			{
				dictionary[item] = num4;
			}
		}
		foreach (ZNetView key2 in moved.Keys)
		{
			if (key2 != null && key2.IsValid() && !dictionary.ContainsKey(key2))
			{
				dictionary[key2] = 0f;
			}
		}
		Dictionary<ZNetView, float> dictionary2 = new Dictionary<ZNetView, float>();
		foreach (KeyValuePair<ZNetView, float> item8 in dictionary)
		{
			ZNetView key = item8.Key;
			float value2 = item8.Value;
			if (value2 != 0f && !moved.ContainsKey(key))
			{
				Hold(key.gameObject);
			}
			float num8 = key.GetZDO().GetPosition().y + value2;
			Vector3 position2 = key.transform.position;
			if (Mathf.Abs(position2.y - num8) > 0.01f)
			{
				TerrainModifier[] componentsInChildren2 = key.GetComponentsInChildren<TerrainModifier>(includeInactive: true);
				Vector3[] array = new Vector3[componentsInChildren2.Length];
				for (int j = 0; j < componentsInChildren2.Length; j++)
				{
					array[j] = componentsInChildren2[j].transform.position;
				}
				key.transform.position = new Vector3(position2.x, num8, position2.z);
				for (int k = 0; k < componentsInChildren2.Length; k++)
				{
					if (componentsInChildren2[k].transform != key.transform && (componentsInChildren2[k].m_level || componentsInChildren2[k].m_smooth))
					{
						componentsInChildren2[k].transform.position = array[k];
					}
				}
			}
			if (value2 != 0f)
			{
				dictionary2[key] = value2;
			}
		}
		moved = dictionary2;
	}

	private static void Hold(GameObject thing)
	{
		StaticPhysics[] componentsInChildren = thing.GetComponentsInChildren<StaticPhysics>(includeInactive: true);
		foreach (StaticPhysics obj in componentsInChildren)
		{
			obj.m_fall = false;
			obj.m_pushUp = false;
		}
		ZSyncTransform[] componentsInChildren2 = thing.GetComponentsInChildren<ZSyncTransform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].m_syncPosition = false;
		}
		WearNTear[] componentsInChildren3 = thing.GetComponentsInChildren<WearNTear>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			componentsInChildren3[i].m_noSupportWear = false;
		}
	}

	internal static void NewWorld()
	{
		Changes.Clear();
		Marked.Clear();
		due = false;
	}
}
