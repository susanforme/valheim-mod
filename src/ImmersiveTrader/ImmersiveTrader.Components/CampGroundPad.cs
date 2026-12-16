using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal static class CampGroundPad
{
	internal static bool TryGround(Vector3 p, out float height)
	{
		height = 0f;
		ZoneSystem instance = ZoneSystem.instance;
		if (instance != null)
		{
			return instance.GetGroundHeight(p, out height);
		}
		return false;
	}

	internal static IEnumerator WaitForGround(Transform thing)
	{
		yield return new WaitForSeconds(2.5f);
		for (float waited = 0f; waited < 45f; waited += 0.5f)
		{
			if (thing == null || ZoneSystem.instance == null)
			{
				yield break;
			}
			if (TryGround(thing.position, out var _) && (ZNetScene.instance == null || ZNetScene.instance.IsAreaReady(thing.position)))
			{
				yield return new WaitForSeconds(0.5f);
				break;
			}
			yield return new WaitForSeconds(0.5f);
		}
		while (thing != null && TraderCampBlueprint.StillBuilding(thing))
		{
			yield return new WaitForSeconds(0.5f);
		}
	}

	internal static float? GroundSpot(Vector3 spot, float savedY)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || Mathf.Abs(savedY) > 1f || spot.y < instance.m_waterLevel + 0.3f)
		{
			return null;
		}
		if (!TryGround(spot, out var height))
		{
			return null;
		}
		if (!(Mathf.Abs(height - spot.y) <= 0.6f))
		{
			return null;
		}
		return spot.y;
	}

	internal static void RepairPit(Vector3 spot, float lipRadius)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || !MultiplayerNetwork.IsServerAuthority)
		{
			return;
		}
		float num = float.MaxValue;
		for (int i = 0; i < 16; i++)
		{
			float f = (float)i * MathF.PI * 2f / 16f;
			if (!TryGround(spot + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * lipRadius, out var height))
			{
				return;
			}
			num = Mathf.Min(num, height);
		}
		if (!TryGround(spot, out var height2))
		{
			return;
		}
		for (int j = 0; j < 8; j++)
		{
			float f2 = (float)j * MathF.PI * 2f / 8f;
			if (!TryGround(spot + new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2)) * (lipRadius * 0.5f), out var height3))
			{
				return;
			}
			height2 = Mathf.Min(height2, height3);
		}
		if (!(num < instance.m_waterLevel + 0.3f) && !(num - height2 < 1.5f))
		{
			Plugin.Log.LogDebug($"Camp ground: a pit {num - height2:0.0} m deep at {spot.x:0},{spot.z:0} is filled up to {num:0.0} m.");
			GroundTools.RaiseTo(spot, lipRadius - 0.5f, num);
		}
	}

	internal static float? TerraceSpot(Vector3 spot, float savedY)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || Mathf.Abs(savedY) > 1f || spot.y < instance.m_waterLevel + 0.3f)
		{
			return null;
		}
		if (!TryGround(spot, out var height))
		{
			return null;
		}
		float num = height - spot.y;
		if (!(num > 0.6f) || !(num <= 3.5f))
		{
			return null;
		}
		return spot.y;
	}

	internal static Vector3? NearestLevelSpot(Vector3 spot, float savedY)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || Mathf.Abs(savedY) > 1f || spot.y < instance.m_waterLevel + 0.3f)
		{
			return null;
		}
		if (!TryGround(spot, out var height) || Mathf.Abs(height - spot.y) <= 1.2f)
		{
			return null;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
		float[] array = new float[2] { 0.6f, 1.2f };
		foreach (float num in array)
		{
			for (float num2 = 1.5f; num2 <= 16f; num2 += 1.5f)
			{
				for (int j = 0; j < 16; j++)
				{
					float f = (float)j * MathF.PI * 2f / 16f;
					Vector3 vector = spot + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
					if (TryGround(vector, out var height2) && !(Mathf.Abs(height2 - spot.y) > num) && !(height2 < instance.m_waterLevel + 0.3f))
					{
						bool flag = true;
						for (int k = 0; (k < 4) & flag; k++)
						{
							flag = TryGround(vector + new Vector3(Mathf.Cos((float)k * MathF.PI * 0.5f), 0f, Mathf.Sin((float)k * MathF.PI * 0.5f)) * 1.6f, out var height3) && Mathf.Abs(height3 - height2) <= 0.45f;
						}
						if (flag && !Physics.CheckSphere(new Vector3(vector.x, height2 + 1.6f, vector.z), 1.5f, mask, QueryTriggerInteraction.Ignore))
						{
							return new Vector3(vector.x, spot.y, vector.z);
						}
					}
				}
			}
		}
		return null;
	}

	internal static void CaveFloors(Transform blueprint, Transform parent)
	{
		string[] array = new string[5] { "loot_chest_stone", "Spawner_DraugrPile", "BonePileSpawner", "mudpile_old", "groundtorch" };
		int num = 0;
		foreach (Transform item in blueprint)
		{
			bool flag = false;
			string[] array2 = array;
			foreach (string value in array2)
			{
				flag |= item.name.Contains(value);
			}
			if (flag && !(item.localPosition.y > 8f))
			{
				Level(parent, null, item.position, item.position.y - 0.05f, 2.6f, 2.6f);
				num++;
			}
		}
		Plugin.Log.LogDebug($"Camp cave: {num} floor pad(s) level the ground under the lowest cave.");
	}

	internal static void ObjectGround(Transform clone, Transform parent, float height)
	{
		Collider[] array = (from c in clone.GetComponentsInChildren<Collider>(includeInactive: false)
			where c != null && c.enabled && !c.isTrigger
			select c).ToArray();
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		string text = "colliders";
		if (array.Length != 0)
		{
			Bounds bounds = array[0].bounds;
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				bounds.Encapsulate(collider.bounds);
			}
			float num2 = bounds.max.y + 1f;
			float maxDistance = num2 - (bounds.min.y - 1f);
			int mask = LayerMask.GetMask("Default", "static_solid", "piece", "Default_small");
			for (int num3 = Mathf.FloorToInt(bounds.min.x / 2f); num3 <= Mathf.FloorToInt(bounds.max.x / 2f); num3++)
			{
				for (int num4 = Mathf.FloorToInt(bounds.min.z / 2f); num4 <= Mathf.FloorToInt(bounds.max.z / 2f); num4++)
				{
					RaycastHit[] array3 = Physics.RaycastAll(new Vector3(((float)num3 + 0.5f) * 2f, num2, ((float)num4 + 0.5f) * 2f), Vector3.down, maxDistance, mask, QueryTriggerInteraction.Ignore);
					foreach (RaycastHit raycastHit in array3)
					{
						if (raycastHit.collider.transform.IsChildOf(clone))
						{
							hashSet.Add((num3, num4));
							break;
						}
					}
				}
			}
		}
		if (hashSet.Count == 0)
		{
			text = "piece positions";
			foreach (Transform item11 in clone)
			{
				if (item11.name.IndexOf("Fish", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					continue;
				}
				int num5 = Mathf.FloorToInt(item11.position.x / 2f);
				int num6 = Mathf.FloorToInt(item11.position.z / 2f);
				for (int num7 = -1; num7 <= 1; num7++)
				{
					for (int num8 = -1; num8 <= 1; num8++)
					{
						hashSet.Add((num5 + num7, num6 + num8));
					}
				}
			}
			Plugin.Log.LogWarning("Camp object: no collider of the building was hit from above; the ground is levelled under the positions of its pieces.");
		}
		if (hashSet.Count == 0)
		{
			return;
		}
		int num9 = array.Length;
		int num10 = hashSet.Min(((int, int) c) => c.Item1) - 1;
		int num11 = hashSet.Max(((int, int) c) => c.Item1) + 1;
		int num12 = hashSet.Min(((int, int) c) => c.Item2) - 1;
		int num13 = hashSet.Max(((int, int) c) => c.Item2) + 1;
		HashSet<(int, int)> hashSet2 = new HashSet<(int, int)>();
		Queue<(int, int)> queue = new Queue<(int, int)>();
		queue.Enqueue((num10, num12));
		hashSet2.Add((num10, num12));
		(int, int)[] array4 = new (int, int)[4]
		{
			(1, 0),
			(-1, 0),
			(0, 1),
			(0, -1)
		};
		while (queue.Count > 0)
		{
			(int, int) tuple = queue.Dequeue();
			int item = tuple.Item1;
			int item2 = tuple.Item2;
			(int, int)[] array5 = array4;
			for (int num = 0; num < array5.Length; num++)
			{
				(int, int) tuple2 = array5[num];
				int item3 = tuple2.Item1;
				int item4 = tuple2.Item2;
				(int, int) item5 = (item + item3, item2 + item4);
				if (item5.Item1 >= num10 && item5.Item1 <= num11 && item5.Item2 >= num12 && item5.Item2 <= num13 && !hashSet.Contains(item5) && hashSet2.Add(item5))
				{
					queue.Enqueue(item5);
				}
			}
		}
		HashSet<(int, int)> hashSet3 = new HashSet<(int, int)>();
		for (int num14 = num10; num14 <= num11; num14++)
		{
			for (int num15 = num12; num15 <= num13; num15++)
			{
				if (!hashSet2.Contains((num14, num15)))
				{
					hashSet3.Add((num14, num15));
				}
			}
		}
		int num16 = hashSet3.Count - hashSet.Count;
		HashSet<(int, int)> hashSet4 = new HashSet<(int, int)>(hashSet3);
		foreach (var item12 in hashSet3)
		{
			int item6 = item12.Item1;
			int item7 = item12.Item2;
			(int, int)[] array5 = new (int, int)[2]
			{
				(2, 0),
				(0, 2)
			};
			for (int num = 0; num < array5.Length; num++)
			{
				(int, int) tuple3 = array5[num];
				int item8 = tuple3.Item1;
				int item9 = tuple3.Item2;
				(int, int) item10 = (item6 + item8, item7 + item9);
				if (hashSet3.Contains(item10))
				{
					hashSet4.Add((item6 + item8 / 2, item7 + item9 / 2));
				}
			}
		}
		int num17 = hashSet4.Count - hashSet3.Count;
		int num18 = EncekGround.Fortress(parent.gameObject, hashSet4, height);
		Plugin.Log.LogDebug($"Camp object: {num9} collider(s) ({text}) cover {hashSet.Count} square(s) of 2 m, {num16} inside square(s) and {num17} gap square(s) added: {hashSet4.Count} square(s), {hashSet4.Count * 4} m2; the ground is flat at {height:0.0} m on {num18} point(s) of the terrain and laid in slopes round them.");
	}

	internal static GameObject? Level(Transform parent, GameObject? old, Vector3 stand, Vector3 centre, float radius)
	{
		ZoneSystem instance = ZoneSystem.instance;
		float height = 0f;
		if (instance == null || !TryGround(stand, out height) || Mathf.Abs(stand.y - height) > 0.35f || height < instance.m_waterLevel + 0.3f)
		{
			if (old != null)
			{
				UnityEngine.Object.Destroy(old);
			}
			return null;
		}
		return Level(parent, old, centre, height, radius, 0f);
	}

	internal static GameObject? Level(Transform parent, GameObject? old, Vector3 centre, float height, float radius, float dirtRadius, bool exact = false)
	{
		if (old != null)
		{
			UnityEngine.Object.Destroy(old);
		}
		if (ZoneSystem.instance == null)
		{
			return null;
		}
		float num = (TryGround(centre, out var height2) ? Mathf.Abs(height2 - height) : 0f);
		GameObject gameObject = new GameObject("ImmersiveTrader_GroundPad");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(parent, worldPositionStays: true);
		gameObject.transform.position = new Vector3(centre.x, height, centre.z);
		TerrainModifier terrainModifier = gameObject.AddComponent<TerrainModifier>();
		terrainModifier.m_sortOrder = 10;
		terrainModifier.m_level = true;
		terrainModifier.m_levelRadius = radius;
		terrainModifier.m_square = false;
		terrainModifier.m_smooth = !exact;
		terrainModifier.m_smoothRadius = radius + Mathf.Clamp(num * 3f, 3f, 14f);
		terrainModifier.m_paintCleared = dirtRadius > 0f;
		terrainModifier.m_paintType = TerrainModifier.PaintType.Dirt;
		terrainModifier.m_paintRadius = dirtRadius;
		terrainModifier.m_paintHeightCheck = false;
		gameObject.SetActive(value: true);
		return gameObject;
	}
}
