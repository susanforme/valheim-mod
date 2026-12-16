// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using UnityEngine;

namespace AllInOne.Terrain.Water;

internal sealed class WaterRecord : MonoBehaviour
{
	internal static readonly int PrefabHash = SaveKeys.DryPitsRecord.GetStableHashCode();
	internal ZNetView View;

	internal int Zx;
	internal int Zz;

	internal bool Registered;
	internal bool Rejected;

	private uint seenRevision = uint.MaxValue;

	internal bool Valid => View && View.IsValid();
	internal bool Owned => Valid && View.IsOwner();
	internal bool Damaged;

	internal ZDOID Uid => View.GetZDO().m_uid;

	internal static void RegisterPrefab(ZNetScene scene)
	{
		if (scene.GetPrefab(PrefabHash)) return;
		GameObject gameObject = new GameObject("AllInOne.Terrain.Water");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(scene.transform, worldPositionStays: false);
		GameObject gameObject2 = new GameObject(SaveKeys.DryPitsRecord);
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.AddComponent<ZNetView>().m_persistent = true;
		gameObject2.AddComponent<WaterRecord>();
		scene.m_namedPrefabs.Add(PrefabHash, gameObject2);
	}

	private void Awake()
	{
		TryRegister();
	}

	private void Update()
	{
		if (!Registered)
		{
			if (!Rejected)
			{
				TryRegister();
			}
		}
		else if (!WaterSystem.Active)
		{
			Poll();
		}
	}

	internal void Poll()
	{
		if (Valid)
		{
			uint dataRevision = View.GetZDO().DataRevision;
			if (dataRevision != seenRevision)
			{
				seenRevision = dataRevision;
				WaterSystem.RecordChanged(this);
			}
		}
	}

	private void OnDestroy()
	{
		WaterSystem.UnregisterRecord(this);
	}

	private void TryRegister()
	{
		if (View == null)
		{
			View = GetComponent<ZNetView>();
		}
		if (Valid)
		{
			Vector2s zone = ZoneSystem.GetZone(transform.position);
			Zx = zone.x;
			Zz = zone.y;
			seenRevision = View.GetZDO().DataRevision;
			WaterSystem.RegisterRecord(this);
		}
	}

	internal byte[] Read()
	{
		if (!Valid)
		{
			return null;
		}
		return View.GetZDO().GetByteArray(SaveKeys.DryPitsState);
	}

	internal void Write(byte[] payload)
	{
		ZDO zDO = View.GetZDO();
		zDO.Set(SaveKeys.DryPitsState, payload);
		seenRevision = zDO.DataRevision;
	}
}
