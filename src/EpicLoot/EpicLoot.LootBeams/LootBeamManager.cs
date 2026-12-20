using System;
using System.Collections.Generic;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot.LootBeams;

public class LootBeamManager : MonoBehaviour
{
	private const float RefreshInterval = 0.25f;

	private const float HeightOffset = 0.01f;

	private static LootBeamManager _instance;

	private static readonly List<LootBeam> Drops = new List<LootBeam>();

	private static readonly Comparison<LootBeam> ByDistance = (LootBeam a, LootBeam b) => a.DistanceSq.CompareTo(b.DistanceSq);

	private readonly Stack<GameObject>[] _pools = new Stack<GameObject>[Rarities.Count];

	private readonly Color?[] _poolColors = new Color?[Rarities.Count];

	private float _nextRefresh;

	internal static void Register(LootBeam drop)
	{
		if (_instance == null)
		{
			_instance = new GameObject("EpicLoot LootBeams").AddComponent<LootBeamManager>();
		}
		Drops.Add(drop);
		if (drop.OwnEffect != null)
		{
			drop.OwnEffect.SetActive(value: false);
		}
		_instance._nextRefresh = 0f;
	}

	internal static void Unregister(LootBeam drop)
	{
		Drops.Remove(drop);
		if (_instance != null)
		{
			_instance.Hide(drop);
		}
		else
		{
			drop.Beam = null;
		}
	}

	private void OnDestroy()
	{
		if (_instance == this)
		{
			_instance = null;
		}
	}

	private void Update()
	{
		if (Time.time < _nextRefresh)
		{
			return;
		}
		_nextRefresh = Time.time + 0.25f;
		Camera mainCamera = Utils.GetMainCamera();
		if (!(mainCamera == null))
		{
			Vector3 position = mainCamera.transform.position;
			for (int i = 0; i < Drops.Count; i++)
			{
				Drops[i].DistanceSq = (Drops[i].transform.position - position).sqrMagnitude;
			}
			Drops.Sort(ByDistance);
			int num = ELConfig.LootBeamLimit?.Value ?? 100;
			for (int j = num; j < Drops.Count; j++)
			{
				Hide(Drops[j]);
			}
			for (int k = 0; k < num && k < Drops.Count; k++)
			{
				Show(Drops[k]);
			}
		}
	}

	private void LateUpdate()
	{
		for (int i = 0; i < Drops.Count; i++)
		{
			LootBeam lootBeam = Drops[i];
			if (lootBeam.Beam != null)
			{
				lootBeam.Beam.transform.SetPositionAndRotation(lootBeam.transform.position + Vector3.up * 0.01f, Quaternion.identity);
			}
			if (lootBeam.OwnEffect != null && lootBeam.OwnEffect.activeSelf)
			{
				lootBeam.OwnEffect.transform.rotation = Quaternion.identity;
			}
		}
	}

	private void Show(LootBeam drop)
	{
		if (drop.OwnEffect != null && !drop.OwnEffect.activeSelf)
		{
			drop.OwnEffect.SetActive(value: true);
		}
		if (!(drop.Beam != null) && drop.BeamRarity.HasValue)
		{
			drop.BeamColor = EpicLoot.GetRarityColorARGB(drop.BeamRarity.Value);
			drop.Beam = Take(drop.BeamRarity.Value, drop.BeamColor);
			drop.Beam.transform.SetPositionAndRotation(drop.transform.position + Vector3.up * 0.01f, Quaternion.identity);
			drop.Beam.SetActive(value: true);
			if (drop.Beam.TryGetComponent<Animator>(out var component))
			{
				component.Play("Show", 0, 0f);
			}
		}
	}

	private void Hide(LootBeam drop)
	{
		if (drop.OwnEffect != null && drop.OwnEffect.activeSelf)
		{
			drop.OwnEffect.SetActive(value: false);
		}
		if (!(drop.Beam == null))
		{
			GameObject beam = drop.Beam;
			drop.Beam = null;
			beam.SetActive(value: false);
			int valueOrDefault = (int)drop.BeamRarity.GetValueOrDefault();
			Stack<GameObject>[] pools = _pools;
			int num = valueOrDefault;
			Stack<GameObject> stack = pools[num] ?? (pools[num] = new Stack<GameObject>());
			Color? color = _poolColors[valueOrDefault];
			Color beamColor = drop.BeamColor;
			if (!color.HasValue || color.GetValueOrDefault() != beamColor || stack.Count >= (ELConfig.LootBeamLimit?.Value ?? 100))
			{
				UnityEngine.Object.Destroy(beam);
			}
			else
			{
				stack.Push(beam);
			}
		}
	}

	private GameObject Take(ItemRarity rarity, Color color)
	{
		Stack<GameObject>[] pools = _pools;
		Stack<GameObject> stack = pools[(int)rarity] ?? (pools[(int)rarity] = new Stack<GameObject>());
		if (_poolColors[(int)rarity] != color)
		{
			while (stack.Count > 0)
			{
				UnityEngine.Object.Destroy(stack.Pop());
			}
			_poolColors[(int)rarity] = color;
		}
		if (stack.Count > 0)
		{
			return stack.Pop();
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(EpicAssets.MagicItemLootBeamPrefabs[(int)rarity], transform);
		gameObject.SetActive(value: false);
		BeamColor.Apply(gameObject, color);
		return gameObject;
	}
}
