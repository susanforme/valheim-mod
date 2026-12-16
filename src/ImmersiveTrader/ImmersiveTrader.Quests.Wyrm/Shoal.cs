using System.Collections.Generic;
using System.Linq;
using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class Shoal : MonoBehaviour
{
	private static readonly List<Shoal> all = new List<Shoal>();

	private static readonly int[] Groups = new int[3] { 54, 54, 52 };

	private const float Spread = 1.5f;

	private const float Length = 1.1f;

	private bool released;

	private Vector3 center;

	internal void Release()
	{
		released = true;
	}

	private void OnDestroy()
	{
		all.Remove(this);
	}

	internal static Shoal Create(Vector3 center)
	{
		foreach (Shoal item in all)
		{
			if ((bool)item && QuestObjectives.Flat(item.center, center) < 3f)
			{
				item.released = false;
				return item;
			}
		}
		GameObject gameObject = new GameObject("IT Shoal");
		gameObject.transform.position = center;
		Shoal shoal = gameObject.AddComponent<Shoal>();
		shoal.center = center;
		shoal.Build();
		all.Add(shoal);
		return shoal;
	}

	private void Build()
	{
		List<string> list = new string[1] { "Fish5" }.Where((string n) => ZNetScene.instance.GetPrefab(n)).ToList();
		if (list.Count == 0)
		{
			list = new string[3] { "Fish6", "Fish1", "Fish2" }.Where((string n) => ZNetScene.instance.GetPrefab(n)).ToList();
		}
		if (list.Count != 0)
		{
			for (int num = 0; num < Groups.Length; num++)
			{
				float f = (float)num * 2.094f;
				float num2 = 13f + 5f * (float)num;
				Vector3 centre = center + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
				centre.y = SeaWater.Level;
				ShoalView.Create(centre, list, Groups[num], 1.5f, 1.1f).transform.SetParent(transform, worldPositionStays: true);
			}
		}
	}

	private void Update()
	{
		if (released)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!localPlayer || QuestObjectives.Flat(localPlayer.transform.position, center) > 300f)
			{
				Object.Destroy(gameObject);
			}
		}
	}
}
