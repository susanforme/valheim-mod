using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaStormView
{
	private readonly int index;

	private readonly SeaBand band;

	private readonly GameObject root;

	private readonly List<SeaDrowned> drowned = new List<SeaDrowned>();

	private readonly List<Vector3> nets = new List<Vector3>();

	private float nextBolt;

	private float nextNet;

	private readonly List<string> kinds = new List<string>();

	private const int MaxBuilt = 60;

	private const int MaxLit = 60;

	internal SeaStormView(int index, SeaEvent site)
	{
		this.index = index;
		band = SeaBand.Of(site);
		root = new GameObject("Sea event " + index);
		root.transform.position = new Vector3(band.Middle.x, SeaWater.Level, band.Middle.z);
		root.transform.rotation = Quaternion.LookRotation(band.Along, Vector3.up);
		nextBolt = Time.time + UnityEngine.Random.Range(0.2f, 2f);
		if (!site.Drowned)
		{
			return;
		}
		System.Random random = new System.Random(site.Pos.GetHashCode() ^ 0x5EED);
		int num = 60;
		for (int i = 0; i < num; i++)
		{
			float x = ((float)random.NextDouble() * 2f - 1f) * (band.HalfLength - 12f);
			float z = ((float)random.NextDouble() * 2f - 1f) * (band.HalfWidth - 6f);
			nets.Add(new Vector3(x, 4.5f + (float)random.NextDouble() * 3.5f, z));
			kinds.Add(null);
		}
		List<string> list = new List<string> { "GoblinBrute", "Troll" };
		if (site.Fader)
		{
			list.Add("Fader");
		}
		foreach (string item in list)
		{
			float x2 = ((float)random.NextDouble() * 2f - 1f) * (band.HalfLength - 40f);
			float z2 = ((float)random.NextDouble() * 2f - 1f) * (band.HalfWidth - 40f);
			nets.Add(new Vector3(x2, 12f, z2));
			kinds.Add(item);
		}
	}

	internal void DropDrowned()
	{
		foreach (SeaDrowned item in drowned)
		{
			item.Destroy();
		}
		drowned.Clear();
		nets.Clear();
		kinds.Clear();
	}

	internal void Update(Player player)
	{
		Vector3 position = player.transform.position;
		if (Time.time >= nextBolt)
		{
			nextBolt = Time.time + UnityEngine.Random.Range(0.45f, 1.5f);
			if (SeaEventClient.IsDischarge(index))
			{
				Bolt(position);
			}
		}
		if (Time.time >= nextNet)
		{
			nextNet = Time.time + 0.7f;
			Nets(position);
		}
		for (int num = drowned.Count - 1; num >= 0; num--)
		{
			if (drowned[num].Root == null)
			{
				drowned.RemoveAt(num);
			}
			else
			{
				drowned[num].Tick();
			}
		}
	}

	private void Bolt(Vector3 viewer)
	{
		float u = UnityEngine.Random.Range(0f - band.HalfLength, band.HalfLength);
		float v = UnityEngine.Random.Range(0f - band.HalfWidth, band.HalfWidth);
		Vector3 vector = band.At(u, v);
		vector.y = SeaWater.Surface(vector);
		if (SeaEventClient.Instance != null)
		{
			SeaEventClient.Instance.StartCoroutine(SeaEventClient.Instance.Hit(vector, Vector3.Distance(viewer, vector)));
		}
	}

	private void Nets(Vector3 viewer)
	{
		float num = 170f;
		List<KeyValuePair<float, int>> near = new List<KeyValuePair<float, int>>();
		for (int i = 0; i < nets.Count; i++)
		{
			Vector3 vector = band.At(nets[i].x, nets[i].z);
			float sqrMagnitude = new Vector2(vector.x - viewer.x, vector.z - viewer.z).sqrMagnitude;
			if (sqrMagnitude < num * num)
			{
				near.Add(new KeyValuePair<float, int>(sqrMagnitude, i));
			}
		}
		near.Sort((KeyValuePair<float, int> x, KeyValuePair<float, int> y) => x.Key.CompareTo(y.Key));
		HashSet<int> hashSet = new HashSet<int>();
		for (int num2 = 0; num2 < near.Count && num2 < 60; num2++)
		{
			hashSet.Add(near[num2].Value);
		}
		for (int num3 = drowned.Count - 1; num3 >= 0; num3--)
		{
			SeaDrowned seaDrowned = drowned[num3];
			if (!hashSet.Contains(seaDrowned.Index))
			{
				Vector3 vector2 = band.At(nets[seaDrowned.Index].x, nets[seaDrowned.Index].z);
				if (new Vector2(vector2.x - viewer.x, vector2.z - viewer.z).sqrMagnitude > (num + 40f) * (num + 40f))
				{
					seaDrowned.Destroy();
					drowned.RemoveAt(num3);
				}
			}
		}
		foreach (KeyValuePair<float, int> pair in near)
		{
			if (hashSet.Contains(pair.Value) && !drowned.Exists((SeaDrowned d) => d.Index == pair.Value))
			{
				Vector3 vector3 = nets[pair.Value];
				SeaDrowned seaDrowned2 = SeaDrowned.Make(root.transform, pair.Value, band.At(vector3.x, vector3.z), vector3.y, index * 977 + pair.Value, kinds[pair.Value]);
				if (seaDrowned2 != null)
				{
					drowned.Add(seaDrowned2);
				}
			}
		}
		int num4 = 0;
		int k;
		for (k = 0; k < near.Count; k++)
		{
			SeaDrowned seaDrowned3 = drowned.Find((SeaDrowned x) => x.Index == near[k].Value);
			if (seaDrowned3 != null)
			{
				seaDrowned3.Lit = num4 < 60 || kinds[seaDrowned3.Index] != null;
				num4++;
			}
		}
	}

	internal void Destroy()
	{
		foreach (SeaDrowned item in drowned)
		{
			item.Destroy();
		}
		drowned.Clear();
		if (root != null)
		{
			UnityEngine.Object.Destroy(root);
		}
	}
}
