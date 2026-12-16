using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class IslandBuilder
{
	internal readonly Transform Root;

	internal readonly System.Random Rng;

	internal readonly IslandPlan Plan = new IslandPlan();

	internal Land Ground;

	internal int Site = -1;

	private readonly List<Vector3> kept = new List<Vector3>();

	private int missing;

	internal IslandBuilder(Transform root, int seed)
	{
		Root = root;
		Rng = new System.Random(seed);
	}

	internal float Next()
	{
		return (float)Rng.NextDouble();
	}

	internal float Between(float a, float b)
	{
		return a + (b - a) * Next();
	}

	internal T Pick<T>(IList<T> list)
	{
		return list[Rng.Next(list.Count)];
	}

	internal GameObject Prop(string prefab, Vector3 local, float yaw, Vector3 scale)
	{
		GameObject gameObject = Scenery.Prop(prefab, Root, local, Quaternion.Euler(0f, yaw, 0f), scale);
		if (gameObject == null)
		{
			missing++;
		}
		return gameObject;
	}

	internal GameObject Prop(string prefab, float x, float y, float z, float yaw = 0f, float scale = 1f)
	{
		return Prop(prefab, new Vector3(x, y, z), yaw, Vector3.one * scale);
	}

	internal static Bounds Box(GameObject go)
	{
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: false);
		Bounds result = default;
		bool flag = true;
		Renderer[] array = componentsInChildren;
		foreach (Renderer renderer in array)
		{
			if (!(renderer is ParticleSystemRenderer) && !(renderer is TrailRenderer) && !(renderer is LineRenderer))
			{
				if (flag)
				{
					result = renderer.bounds;
					flag = false;
				}
				else
				{
					result.Encapsulate(renderer.bounds);
				}
			}
		}
		return result;
	}

	internal GameObject Fit(GameObject go, float x, float z, float bottom, float top = float.NaN)
	{
		if (go == null)
		{
			return null;
		}
		Bounds bounds = Box(go);
		if (bounds.size == Vector3.zero)
		{
			return go;
		}
		Vector3 vector = Root.TransformPoint(new Vector3(x, 0f, z));
		float y = Root.position.y;
		float y2 = ((!float.IsNaN(bottom)) ? (y + bottom - bounds.min.y) : (y + top - bounds.max.y));
		go.transform.position += new Vector3(vector.x - bounds.center.x, y2, vector.z - bounds.center.z);
		return go;
	}

	internal Land MakeLand(LandStyle style, float radius, float flat, float top, float relief, bool road = false, float dirt = 0f)
	{
		Ground = new Land(Rng, style, radius, flat, top, relief)
		{
			Road = road,
			DirtRadius = dirt
		};
		Ground.Build(Root);
		Plan.Top = top;
		Plan.Ground = Ground;
		return Ground;
	}

	internal bool UseTerrain(float top)
	{
		if (!SeaSettings.RealTerrain || Site < 0 || !SeaTerrain.Has(Site))
		{
			return false;
		}
		Ground = SeaTerrain.LandOf(Site);
		Plan.Top = top;
		Plan.Ground = Ground;
		Plan.RealTerrain = true;
		return true;
	}

	internal void ShoreWrecks(string[] kinds, int count, Func<float, float, bool> avoid)
	{
		if (kinds == null || kinds.Length == 0 || Ground == null)
		{
			return;
		}
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < count * 80; i++)
		{
			if (list.Count >= count)
			{
				break;
			}
			float f = Between(0f, 6.2832f);
			float num = Between(20f, 95f);
			float num2 = Mathf.Cos(f) * num;
			float num3 = Mathf.Sin(f) * num;
			float num4 = Ground.ShoreDistance(num2, num3);
			if (num4 < 6f || num4 > 22f || (avoid != null && avoid(num2, num3)))
			{
				continue;
			}
			bool flag = true;
			foreach (Vector2 item in list)
			{
				if ((item.x - num2) * (item.x - num2) + (item.y - num3) * (item.y - num3) < 1024f)
				{
					flag = false;
					break;
				}
			}
			if (!flag)
			{
				continue;
			}
			string text = Pick(kinds);
			GameObject gameObject = Prop(text, new Vector3(num2, 0f, num3), 0f, Vector3.one);
			list.Add(new Vector2(num2, num3));
			if (!(gameObject == null))
			{
				if (text.EndsWith("_DN", StringComparison.Ordinal))
				{
					StripWinter(gameObject);
				}
				gameObject.transform.localRotation = Quaternion.Euler(Between(-6f, 6f), Between(0f, 360f), Between(-8f, 8f));
				Fit(gameObject, num2, num3, Mathf.Max(-2.2f, Ground.Height(num2, num3) + 0.4f));
			}
		}
	}

	internal static void StripWinter(GameObject go)
	{
		Transform[] componentsInChildren = go.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (!(transform == null) && !(transform == go.transform))
			{
				string text = transform.name.ToLowerInvariant();
				if (text.Contains("snow") || text.Contains("ice") || text.Contains("frost") || text.Contains("icicle"))
				{
					UnityEngine.Object.Destroy(transform.gameObject);
				}
			}
		}
	}

	internal Land MakeYardLand(YardShape yard, float flat, float top, float relief)
	{
		if (SeaSettings.RealTerrain && Site >= 0 && SeaTerrain.Has(Site))
		{
			Ground = SeaTerrain.LandOf(Site);
			Plan.Top = top;
			Plan.Ground = Ground;
			Plan.RealTerrain = true;
			return Ground;
		}
		Ground = new Land(Rng, LandStyle.Meadows, yard.Disc, flat, top, relief)
		{
			Yard = yard
		};
		Ground.Build(Root);
		Plan.Top = top;
		Plan.Ground = Ground;
		return Ground;
	}

	internal void Keep(float x, float z, float radius)
	{
		kept.Add(new Vector3(x, z, radius));
	}

	private bool Kept(float x, float z)
	{
		foreach (Vector3 item in kept)
		{
			float num = x - item.x;
			float num2 = z - item.y;
			if (num * num + num2 * num2 < item.z * item.z)
			{
				return true;
			}
		}
		return false;
	}

	internal void Plant(string[] kinds, int count, float from, float to, float scaleMin, float scaleMax, float minHeight = 0.6f)
	{
		if (kinds == null || kinds.Length == 0)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < count * 12; i++)
		{
			if (num >= count)
			{
				break;
			}
			float num2 = Between(0f, 6.2832f);
			float num3 = Ground.Shore(num2);
			float num4 = Between(from, to) * num3;
			float x = Mathf.Cos(num2) * num4;
			float z = Mathf.Sin(num2) * num4;
			float num5 = Ground.Height(x, z);
			if (!(num5 < minHeight) && !Kept(x, z) && !(Ground.Slope(x, z) > 0.6f) && Prop(Pick(kinds), new Vector3(x, num5 - 0.15f, z), Between(0f, 360f), Vector3.one * Between(scaleMin, scaleMax)) != null)
			{
				num++;
			}
		}
	}

	internal void Stones(string[] kinds, int count, float from, float to, float scaleMin, float scaleMax, float maxHeight, float sink)
	{
		if (kinds == null || kinds.Length == 0)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < count * 12; i++)
		{
			if (num >= count)
			{
				break;
			}
			float num2 = Between(0f, 6.2832f);
			float num3 = Between(from, to) * Ground.Shore(num2);
			float x = Mathf.Cos(num2) * num3;
			float z = Mathf.Sin(num2) * num3;
			float num4 = Ground.Height(x, z);
			if (Kept(x, z) || num4 < -5f)
			{
				continue;
			}
			GameObject gameObject = Prop(Pick(kinds), new Vector3(x, num4, z), Between(0f, 360f), new Vector3(Between(scaleMin, scaleMax), Between(scaleMin, scaleMax) * 0.9f, Between(scaleMin, scaleMax)));
			if (!(gameObject == null))
			{
				Bounds bounds = Box(gameObject);
				float num5 = maxHeight - (num4 - sink);
				if (bounds.size.y > num5 && num5 > 0.5f)
				{
					gameObject.transform.localScale *= num5 / bounds.size.y;
				}
				bounds = Box(gameObject);
				float num6 = ((num4 > 0.3f) ? Mathf.Max(sink, bounds.size.y * 0.45f) : sink);
				Fit(gameObject, x, z, num4 - num6);
				num++;
			}
		}
	}

	internal void Wrecks(string[] kinds, int count, float from, float to, float sink, Func<float, float, bool> avoid = null)
	{
		if (kinds == null || kinds.Length == 0)
		{
			return;
		}
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < count * 40; i++)
		{
			if (list.Count >= count)
			{
				break;
			}
			float f = Between(0f, 6.2832f);
			float num = Between(from, to);
			float num2 = Mathf.Cos(f) * num;
			float num3 = Mathf.Sin(f) * num;
			if (Ground.Height(num2, num3) > -4f || (avoid != null && avoid(num2, num3)))
			{
				continue;
			}
			bool flag = true;
			foreach (Vector2 item in list)
			{
				if ((item.x - num2) * (item.x - num2) + (item.y - num3) * (item.y - num3) < 1024f)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				GameObject gameObject = Prop(Pick(kinds), new Vector3(num2, 0f, num3), 0f, Vector3.one);
				if (gameObject == null)
				{
					list.Add(new Vector2(num2, num3));
					continue;
				}
				gameObject.transform.localRotation = Quaternion.Euler(Between(-7f, 7f), Between(0f, 360f), Between(-9f, 9f));
				Fit(gameObject, num2, num3, 0f - sink);
				list.Add(new Vector2(num2, num3));
			}
		}
	}

	internal void Report(string kind)
	{
		if (missing > 0)
		{
			SeaLog.Warn("island " + kind + ": " + missing + " part(s) of the game's were not found and are left out.");
		}
	}
}
