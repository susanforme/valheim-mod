using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class DeckGrid
{
	internal const float Cell = 0.35f;

	private static readonly Dictionary<int, DeckGrid> Made = new Dictionary<int, DeckGrid>();

	private float x0;

	private float z0;

	private int nx;

	private int nz;

	private bool[] walk;

	private float[] top;

	internal bool Ready;

	private float at;

	private const float RetryAfter = 1f;

	internal static DeckGrid For(Ship ship, Transform hull)
	{
		if (ship == null || hull == null || ship.m_floatCollider == null)
		{
			return null;
		}
		int instanceID = hull.gameObject.GetInstanceID();
		bool flag = Made.TryGetValue(instanceID, out var value);
		if (flag && value != null && (value.Ready || Time.time - value.at < 1f))
		{
			return value;
		}
		if (!flag && Made.Count > 16)
		{
			Made.Clear();
		}
		DeckGrid deckGrid;
		try
		{
			deckGrid = Build(ship, hull);
		}
		catch (Exception ex)
		{
			SeaLog.Warn("pirates: the deck map of " + Utils.GetPrefabName(hull.gameObject) + " failed: " + ex.Message);
			deckGrid = new DeckGrid();
		}
		deckGrid.at = Time.time;
		Made[instanceID] = deckGrid;
		if (flag && deckGrid.Ready)
		{
			SeaLog.Limited("sea.deck.again", "pirates: the deck map of " + Utils.GetPrefabName(hull.gameObject) + " was not ready when it was first made; it is now (" + deckGrid.nx + " x " + deckGrid.nz + " cells).");
		}
		return deckGrid;
	}

	internal bool Inside(float x, float z)
	{
		if (x >= x0 && x <= x0 + (float)nx * 0.35f && z >= z0)
		{
			return z <= z0 + (float)nz * 0.35f;
		}
		return false;
	}

	internal static bool Counts(Collider c, Ship ship)
	{
		if (c == null || c.isTrigger || c == ship.m_floatCollider || c.GetComponentInParent<Ship>() != ship)
		{
			return false;
		}
		string text = c.name.ToLowerInvariant();
		if (!text.Contains("mast") && !text.Contains("sail") && !text.Contains("rudder"))
		{
			return !text.Contains("rope");
		}
		return false;
	}

	private static DeckGrid Build(Ship ship, Transform hull)
	{
		BoxCollider floatCollider = ship.m_floatCollider;
		Vector3 vector = floatCollider.transform.TransformPoint(floatCollider.center + new Vector3(0f, 0f, 0.06f * floatCollider.size.z));
		float num = float.NegativeInfinity;
		RaycastHit[] array = Physics.RaycastAll(vector + Vector3.up * 4f, Vector3.down, 9f, -1, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (Counts(raycastHit.collider, ship) && raycastHit.point.y > num)
			{
				num = raycastHit.point.y;
			}
		}
		vector.y = (float.IsNegativeInfinity(num) ? (ship.transform.position.y + 1.5f) : num);
		float y = hull.InverseTransformPoint(vector).y;
		Bounds bounds = floatCollider.bounds;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MaxValue;
		float num5 = float.MinValue;
		for (int j = 0; j < 8; j++)
		{
			Vector3 position = new Vector3((j % 2 == 0) ? bounds.min.x : bounds.max.x, (j / 2 % 2 == 0) ? bounds.min.y : bounds.max.y, (j / 4 == 0) ? bounds.min.z : bounds.max.z);
			Vector3 vector2 = hull.InverseTransformPoint(position);
			num2 = Mathf.Min(num2, vector2.x);
			num3 = Mathf.Max(num3, vector2.x);
			num4 = Mathf.Min(num4, vector2.z);
			num5 = Mathf.Max(num5, vector2.z);
		}
		DeckGrid deckGrid = new DeckGrid();
		deckGrid.x0 = num2 - 1f;
		deckGrid.z0 = num4 - 1f;
		deckGrid.nx = Mathf.CeilToInt((num3 - num2 + 2f) / 0.35f) + 1;
		deckGrid.nz = Mathf.CeilToInt((num5 - num4 + 2f) / 0.35f) + 1;
		deckGrid.walk = new bool[deckGrid.nx * deckGrid.nz];
		deckGrid.top = new float[deckGrid.nx * deckGrid.nz];
		bool[] array2 = new bool[deckGrid.nx * deckGrid.nz];
		Physics.SyncTransforms();
		Vector3 direction = -hull.up;
		int num6 = 0;
		for (int k = 0; k < deckGrid.nz; k++)
		{
			for (int l = 0; l < deckGrid.nx; l++)
			{
				Vector3 origin = hull.TransformPoint(new Vector3(deckGrid.x0 + (float)l * 0.35f, y + 2.6f, deckGrid.z0 + (float)k * 0.35f));
				float num7 = float.NegativeInfinity;
				array = Physics.RaycastAll(origin, direction, 5f, -1, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < array.Length; i++)
				{
					RaycastHit raycastHit2 = array[i];
					if (Counts(raycastHit2.collider, ship))
					{
						float y2 = hull.InverseTransformPoint(raycastHit2.point).y;
						if (y2 > num7)
						{
							num7 = y2;
						}
					}
				}
				if (!float.IsNegativeInfinity(num7) && !(num7 < y - 0.4f) && !(num7 > y + 0.35f))
				{
					array2[k * deckGrid.nx + l] = true;
					deckGrid.top[k * deckGrid.nx + l] = num7;
					num6++;
				}
			}
		}
		int num8 = 0;
		for (int m = 1; m < deckGrid.nz - 1; m++)
		{
			for (int n = 1; n < deckGrid.nx - 1; n++)
			{
				int num9 = m * deckGrid.nx + n;
				if (array2[num9] && array2[num9 - 1] && array2[num9 + 1] && array2[num9 - deckGrid.nx] && array2[num9 + deckGrid.nx])
				{
					deckGrid.walk[num9] = true;
					num8++;
				}
			}
		}
		deckGrid.Ready = num8 >= 8;
		SeaLog.Info("pirates: the deck map of " + Utils.GetPrefabName(hull.gameObject) + ": " + num6 + " cells of planks, " + num8 + " to walk on (" + ((float)num8 * 0.35f * 0.35f).ToString("0") + " m2), planks at " + y.ToString("0.00") + " m" + (deckGrid.Ready ? "." : " - too few: the crew is not held by it."));
		return deckGrid;
	}

	internal bool Walkable(float x, float z)
	{
		int num = Mathf.RoundToInt((x - x0) / 0.35f);
		int num2 = Mathf.RoundToInt((z - z0) / 0.35f);
		if (num >= 0 && num < nx && num2 >= 0 && num2 < nz)
		{
			return walk[num2 * nx + num];
		}
		return false;
	}

	internal bool NearestWalkable(float x, float z, out float rx, out float rz, out float ry, out float dist)
	{
		int num = Mathf.RoundToInt((x - x0) / 0.35f);
		int num2 = Mathf.RoundToInt((z - z0) / 0.35f);
		float num3 = float.MaxValue;
		rx = 0f;
		rz = 0f;
		ry = 0f;
		dist = 0f;
		for (int i = -14; i <= 14; i++)
		{
			for (int j = -14; j <= 14; j++)
			{
				int num4 = num + j;
				int num5 = num2 + i;
				if (num4 >= 0 && num4 < nx && num5 >= 0 && num5 < nz && walk[num5 * nx + num4])
				{
					float num6 = j * j + i * i;
					if (!(num6 >= num3))
					{
						num3 = num6;
						rx = x0 + (float)num4 * 0.35f;
						rz = z0 + (float)num5 * 0.35f;
						ry = top[num5 * nx + num4];
					}
				}
			}
		}
		dist = Mathf.Sqrt(num3) * 0.35f;
		return num3 < float.MaxValue;
	}

	internal bool Path(float fx, float fz, float tx, float tz, List<Vector2> result)
	{
		result.Clear();
		if (!NearestWalkable(fx, fz, out var rx, out var rz, out var _, out var dist) || !NearestWalkable(tx, tz, out var rx2, out var rz2, out var _, out dist))
		{
			return false;
		}
		int num = Mathf.RoundToInt((rz - z0) / 0.35f) * nx + Mathf.RoundToInt((rx - x0) / 0.35f);
		int num2 = Mathf.RoundToInt((rz2 - z0) / 0.35f) * nx + Mathf.RoundToInt((rx2 - x0) / 0.35f);
		int[] array = new int[nx * nz];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = -2;
		}
		Queue<int> queue = new Queue<int>();
		array[num] = -1;
		queue.Enqueue(num);
		while (queue.Count > 0 && array[num2] == -2)
		{
			int num3 = queue.Dequeue();
			int num4 = num3 % nx;
			int num5 = num3 / nx;
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (k == 0 && j == 0)
					{
						continue;
					}
					int num6 = num4 + k;
					int num7 = num5 + j;
					if (num6 >= 0 && num6 < nx && num7 >= 0 && num7 < nz)
					{
						int num8 = num7 * nx + num6;
						if (walk[num8] && array[num8] == -2 && (k == 0 || j == 0 || (walk[num5 * nx + num6] && walk[num7 * nx + num4])))
						{
							array[num8] = num3;
							queue.Enqueue(num8);
						}
					}
				}
			}
		}
		if (array[num2] == -2)
		{
			return false;
		}
		for (int num9 = num2; num9 != -1; num9 = array[num9])
		{
			result.Add(new Vector2(x0 + (float)(num9 % nx) * 0.35f, z0 + (float)(num9 / nx) * 0.35f));
		}
		result.Reverse();
		return true;
	}

	internal bool RandomWalkableNear(float cx, float cz, float radius, out float x, out float z)
	{
		for (int i = 0; i < 80; i++)
		{
			int num = UnityEngine.Random.Range(0, nx);
			int num2 = UnityEngine.Random.Range(0, nz);
			if (walk[num2 * nx + num])
			{
				float num3 = x0 + (float)num * 0.35f;
				float num4 = z0 + (float)num2 * 0.35f;
				float num5 = (num3 - cx) * (num3 - cx) + (num4 - cz) * (num4 - cz);
				if (!(num5 > radius * radius) && !(num5 < 1f))
				{
					x = num3;
					z = num4;
					return true;
				}
			}
		}
		x = 0f;
		z = 0f;
		return false;
	}

	internal bool RandomWalkable(out float x, out float z)
	{
		for (int i = 0; i < 60; i++)
		{
			int num = UnityEngine.Random.Range(0, nx);
			int num2 = UnityEngine.Random.Range(0, nz);
			if (walk[num2 * nx + num])
			{
				x = x0 + (float)num * 0.35f;
				z = z0 + (float)num2 * 0.35f;
				return true;
			}
		}
		x = 0f;
		z = 0f;
		return false;
	}

	internal float Height(float x, float z, float fallback)
	{
		int num = Mathf.RoundToInt((x - x0) / 0.35f);
		int num2 = Mathf.RoundToInt((z - z0) / 0.35f);
		if (num < 0 || num >= nx || num2 < 0 || num2 >= nz || !walk[num2 * nx + num])
		{
			return fallback;
		}
		return top[num2 * nx + num];
	}
}
