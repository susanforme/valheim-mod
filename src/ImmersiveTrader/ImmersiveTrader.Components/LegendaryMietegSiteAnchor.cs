using System;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class LegendaryMietegSiteAnchor : MonoBehaviour
{
	internal const string PrefabName = "ImmersiveTrader_NPC_legendary_mieteg";

	private const float Radius = 10f;

	private GameObject? _npc;

	private bool _ownsNpc;

	private float _nextCheck;

	private float _enabledAt;

	private void OnEnable()
	{
		_enabledAt = Time.time;
	}

	private void Update()
	{
		if (Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 2f;
		if (ZNetScene.instance == null || MultiplayerNetwork.IsDedicatedServer)
		{
			return;
		}
		if (!LegendaryMietegSchedule.IsActiveNear(transform.position, 5f))
		{
			RemoveAll();
		}
		else if (!(Player.m_localPlayer == null) && ZNetScene.instance.IsAreaReady(transform.position) && !(Time.time - _enabledAt < 4f))
		{
			if (_npc == null)
			{
				_ownsNpc = false;
				EnsureNpc();
			}
			else
			{
				ResolveDuplicates();
			}
		}
	}

	private void EnsureNpc()
	{
		TraderNpc[] array = TraderNpc.All();
		foreach (TraderNpc traderNpc in array)
		{
			if (IsMieteg(traderNpc))
			{
				_npc = traderNpc.gameObject;
				return;
			}
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_NPC_legendary_mieteg");
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Mieteg site: prefab missing.");
			return;
		}
		bool activeSelf = prefab.activeSelf;
		prefab.SetActive(value: false);
		_npc = UnityEngine.Object.Instantiate(prefab, transform.position, transform.rotation);
		prefab.SetActive(activeSelf);
		ZNetView component = _npc.GetComponent<ZNetView>();
		if (component != null)
		{
			component.m_persistent = false;
		}
		_npc.SetActive(value: true);
		_ownsNpc = true;
		NpcStayOnLand npcStayOnLand = _npc.GetComponent<NpcStayOnLand>() ?? _npc.AddComponent<NpcStayOnLand>();
		npcStayOnLand.HoldAtHome = true;
		npcStayOnLand.SetHome(transform.position);
		Plugin.Log.LogInfo($"Legendary Mieteg appeared at {transform.position.x:0},{transform.position.z:0}.");
	}

	private void ResolveDuplicates()
	{
		GameObject gameObject = null;
		ZDOID zDOID = ZDOID.None;
		TraderNpc[] array = TraderNpc.All();
		foreach (TraderNpc traderNpc in array)
		{
			if (!IsMieteg(traderNpc))
			{
				continue;
			}
			ZDO zDO = traderNpc.GetComponent<ZNetView>()?.GetZDO();
			if (zDO != null)
			{
				ZDOID uid = zDO.m_uid;
				if (gameObject == null || uid.UserID < zDOID.UserID || (uid.UserID == zDOID.UserID && uid.ID < zDOID.ID))
				{
					gameObject = traderNpc.gameObject;
					zDOID = uid;
				}
			}
		}
		if (!(gameObject == null) && !(gameObject == _npc))
		{
			if (_ownsNpc)
			{
				DestroyNpc(_npc);
			}
			_npc = gameObject;
			_ownsNpc = false;
		}
	}

	private void RemoveAll()
	{
		_npc = null;
		_ownsNpc = false;
		TraderNpc[] array = TraderNpc.All();
		foreach (TraderNpc traderNpc in array)
		{
			if (IsMieteg(traderNpc))
			{
				ZNetView component = traderNpc.GetComponent<ZNetView>();
				if (!(component != null) || !component.IsValid() || component.IsOwner())
				{
					Plugin.Log.LogInfo($"Legendary Mieteg left {transform.position.x:0},{transform.position.z:0}.");
					DestroyNpc(traderNpc.gameObject);
				}
			}
		}
	}

	private bool IsMieteg(TraderNpc npc)
	{
		if (npc == null || !string.Equals(npc.TraderId, "legendary_mieteg", StringComparison.Ordinal))
		{
			return false;
		}
		Vector3 vector = npc.transform.position - transform.position;
		vector.y = 0f;
		return vector.sqrMagnitude <= 100f;
	}

	private void OnDestroy()
	{
		if (_ownsNpc)
		{
			DestroyNpc(_npc);
		}
		_npc = null;
	}

	private static void DestroyNpc(GameObject? obj)
	{
		if (obj == null)
		{
			return;
		}
		ZNetView component = obj.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && ZNetScene.instance != null)
		{
			if (!component.IsOwner())
			{
				component.ClaimOwnership();
			}
			ZNetScene.instance.Destroy(obj);
		}
		else
		{
			UnityEngine.Object.Destroy(obj);
		}
	}
}
