using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class KineticQuakeRocks : MonoBehaviour
{
	private class Rock
	{
		public GameObject Object;

		public float Slot;

		public float Grow;

		public float Phase;

		public Vector3 Axis;
	}

	private const string RockItemPrefab = "Stone";

	private const float RockScale = 0.6f;

	private const float OrbitRadius = 0.9f;

	private const float OrbitHeight = 1f;

	private const float OrbitSpeed = 90f;

	private const float ArmedOrbitSpeed = 180f;

	private const float SpreadSpeed = 180f;

	private const float BobHeight = 0.1f;

	private const float BobRate = 2f;

	private const float TumbleSpeed = 60f;

	private const float GrowTime = 0.25f;

	private static Mesh _mesh;

	private static Material[] _materials;

	private static Vector3 _baseScale;

	private static bool _assetsFailed;

	private readonly List<Rock> _rocks = new List<Rock>();

	private Player _player;

	private float _orbitAngle;

	private void Awake()
	{
		_player = GetComponent<Player>();
	}

	private void OnDestroy()
	{
		foreach (Rock rock in _rocks)
		{
			if (rock.Object != null)
			{
				UnityEngine.Object.Destroy(rock.Object);
			}
		}
		_rocks.Clear();
	}

	private int GetTargetCount()
	{
		if (_player == null || _player.IsDead())
		{
			return 0;
		}
		ZDO zDO = ((((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null);
		if (zDO != null)
		{
			return Mathf.Clamp(zDO.GetInt(KineticQuake.RocksZdoHash), 0, 5);
		}
		return 0;
	}

	private void LateUpdate()
	{
		int num = GetTargetCount();
		if (num > 0 && !EnsureAssets())
		{
			num = 0;
		}
		if (_player != null && ((Character)_player).m_nview != null && ((Character)_player).m_nview.IsValid() && !_player.IsDead() && _rocks.Count > num)
		{
			RemoveRock(_rocks.Count - 1, puff: true);
		}
		else
		{
			while (_rocks.Count > num)
			{
				RemoveRock(_rocks.Count - 1, puff: false);
			}
		}
		while (_rocks.Count < num)
		{
			AddRock();
		}
		if (_rocks.Count == 0)
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		_orbitAngle = Mathf.Repeat(_orbitAngle + ((num >= 5) ? 180f : 90f) * deltaTime, 360f);
		Vector3 vector = _player.transform.position + Vector3.up * 1f;
		float num2 = 360f / (float)_rocks.Count;
		for (int i = 0; i < _rocks.Count; i++)
		{
			Rock rock = _rocks[i];
			if (!(rock.Object == null))
			{
				rock.Slot = Mathf.MoveTowardsAngle(rock.Slot, (float)i * num2, 180f * deltaTime);
				rock.Grow = Mathf.Min(1f, rock.Grow + deltaTime / 0.25f);
				float f = (_orbitAngle + rock.Slot) * (UnityEngine.Mathf.PI / 180f);
				float y = Mathf.Sin(Time.time * 2f + rock.Phase) * 0.1f;
				Transform transform = rock.Object.transform;
				transform.position = vector + new Vector3(Mathf.Cos(f) * 0.9f, y, Mathf.Sin(f) * 0.9f);
				transform.rotation = Quaternion.AngleAxis(60f * deltaTime, rock.Axis) * transform.rotation;
				transform.localScale = _baseScale * (0.6f * Mathf.SmoothStep(0f, 1f, rock.Grow));
			}
		}
	}

	private void AddRock()
	{
		GameObject gameObject = new GameObject("EL_KineticQuakeRock");
		gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterials = _materials;
		gameObject.transform.rotation = UnityEngine.Random.rotationUniform;
		gameObject.transform.localScale = Vector3.zero;
		float slot = ((_rocks.Count > 0) ? _rocks[_rocks.Count - 1].Slot : 0f);
		_rocks.Add(new Rock
		{
			Object = gameObject,
			Slot = slot,
			Grow = 0f,
			Phase = UnityEngine.Random.Range(0f, UnityEngine.Mathf.PI * 2f),
			Axis = UnityEngine.Random.onUnitSphere
		});
	}

	private void RemoveRock(int index, bool puff)
	{
		Rock rock = _rocks[index];
		_rocks.RemoveAt(index);
		if (!(rock.Object == null))
		{
			if (puff)
			{
				KineticQuake.SpawnRockPuff(rock.Object.transform.position);
			}
			UnityEngine.Object.Destroy(rock.Object);
		}
	}

	private static bool EnsureAssets()
	{
		if (_mesh != null)
		{
			return true;
		}
		if (_assetsFailed || ObjectDB.instance == null)
		{
			return false;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("Stone");
		MeshFilter meshFilter = ((itemPrefab != null) ? itemPrefab.GetComponentInChildren<MeshFilter>(includeInactive: true) : null);
		MeshRenderer meshRenderer = ((meshFilter != null) ? meshFilter.GetComponent<MeshRenderer>() : null);
		if (meshFilter == null || meshFilter.sharedMesh == null || meshRenderer == null)
		{
			_assetsFailed = true;
			EpicLoot.LogWarning("[KineticQuake] could not find the 'Stone' item's model; the charge shows without orbiting rocks.");
			return false;
		}
		_mesh = meshFilter.sharedMesh;
		_materials = meshRenderer.sharedMaterials;
		_baseScale = meshFilter.transform.lossyScale;
		return true;
	}
}
