using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderLocationAnchor : MonoBehaviour
{
	public string TraderId = string.Empty;

	public bool Indoor;

	public bool HasHouse;

	public bool FindFloor;

	public string? SeatPrefab;

	public float SeatPull;

	private GameObject? _npc;

	private GameObject? _jackie;

	private bool _ownsNpc;

	private bool _ownsJackie;

	private float _nextCheck;

	private const float Radius = 8f;

	private const float SpawnGrace = 4f;

	private float _enabledAt;

	private static readonly List<TraderLocationAnchor> IndoorAnchors = new List<TraderLocationAnchor>();

	internal const float ComfortRadius = 18f;

	private bool _rebuiltCamp;

	internal bool HasSpawned => _npc != null;

	internal void RefreshHome()
	{
		if (_npc == null)
		{
			return;
		}
		ZNetView component = _npc.GetComponent<ZNetView>();
		if (!(component != null) || !component.IsValid() || component.IsOwner())
		{
			Physics.SyncTransforms();
			Vector3 vector = TraderSpotGuard.SafeSpot(TraderId) ?? (FindFloor ? FloorUnder(transform.position, Indoor ? 3.2f : 12f) : transform.position);
			NpcStayOnLand component2 = _npc.GetComponent<NpcStayOnLand>();
			if (component2 != null)
			{
				component2.HoldAtHome = true;
				component2.SetHome(vector);
				MakeTraderWalk(_npc, component2, vector);
			}
			_npc.transform.SetPositionAndRotation(vector, transform.rotation);
			Rigidbody component3 = _npc.GetComponent<Rigidbody>();
			if (component3 != null)
			{
				component3.position = vector;
				component3.linearVelocity = Vector3.zero;
			}
			Plugin.Log.LogInfo($"Trader {TraderId} placed at {vector.x:0.00}, {vector.y:0.00}, {vector.z:0.00} (owner).");
		}
	}

	private IEnumerator Start()
	{
		yield return null;
		EnsureNpc();
	}

	internal static bool PlayerNearIndoorTrader(Vector3 point)
	{
		return IndoorComfortAt(point) > 0;
	}

	internal static bool IsLoadedNear(string traderId, Vector3 point, float range)
	{
		foreach (TraderLocationAnchor indoorAnchor in IndoorAnchors)
		{
			if (indoorAnchor != null && string.Equals(indoorAnchor.TraderId, traderId, StringComparison.OrdinalIgnoreCase) && Vector3.Distance(indoorAnchor.transform.position, point) <= range)
			{
				return true;
			}
		}
		return false;
	}

	internal static string? NearestTraderId(Vector3 point, float range)
	{
		return (from a in IndoorAnchors
			where a != null && !string.IsNullOrEmpty(a.TraderId)
			orderby (a.transform.position - point).sqrMagnitude
			where Vector3.Distance(a.transform.position, point) <= range
			select a.TraderId).FirstOrDefault();
	}

	internal static int IndoorComfortAt(Vector3 point)
	{
		int num = 0;
		foreach (TraderLocationAnchor anchor in IndoorAnchors)
		{
			if (!(anchor == null) && anchor.HasHouse && !(Vector3.Distance(anchor.transform.position, point) > 18f))
			{
				TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == anchor.TraderId);
				int biomeTier = ((!(traderDefinition == null)) ? traderDefinition.BiomeTier : 0);
				num = Mathf.Max(num, ComfortForTier(biomeTier));
			}
		}
		return num;
	}

	private static int ComfortForTier(int biomeTier)
	{
		if (biomeTier > 0)
		{
			return biomeTier switch
			{
				1 => 3,
				2 => 4,
				3 => 5,
				_ => 6,
			};
		}
		return 2;
	}

	private void OnEnable()
	{
		_enabledAt = Time.time;
		IndoorAnchors.Add(this);
		if (gameObject.activeInHierarchy)
		{
			StartCoroutine(EnsureNextFrame());
		}
	}

	private IEnumerator EnsureNextFrame()
	{
		yield return null;
		EnsureNpc();
	}

	private void Update()
	{
		if (Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 2f;
		if (!MultiplayerNetwork.IsDedicatedServer && !string.IsNullOrEmpty(TraderId))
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

	private void ResolveDuplicates()
	{
		GameObject gameObject = null;
		ZDOID zDOID = ZDOID.None;
		TraderNpc[] array = TraderNpc.All();
		foreach (TraderNpc traderNpc in array)
		{
			if (traderNpc == null || !string.Equals(traderNpc.TraderId, TraderId, StringComparison.OrdinalIgnoreCase) || Vector3.Distance(traderNpc.transform.position, transform.position) > 16f || IsLegacyNpc(traderNpc.gameObject))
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
				Plugin.Log.LogInfo($"Location anchor: duplicate {TraderId} removed, keeping {zDOID}.");
				DestroyOwned(_npc);
			}
			_npc = gameObject;
			_ownsNpc = false;
		}
	}

	private void EnsureNpc()
	{
		if (_npc != null || string.IsNullOrEmpty(TraderId) || ZNetScene.instance == null || MultiplayerNetwork.IsDedicatedServer || TraderCampBlueprint.StillBuilding(transform) || Player.m_localPlayer == null || !ZNetScene.instance.IsAreaReady(transform.position) || Time.time - _enabledAt < 4f)
		{
			return;
		}
		TraderNpc[] array = TraderNpc.All();
		foreach (TraderNpc traderNpc in array)
		{
			if (traderNpc == null || !string.Equals(traderNpc.TraderId, TraderId, StringComparison.OrdinalIgnoreCase) || Vector3.Distance(traderNpc.transform.position, transform.position) > 8f)
			{
				continue;
			}
			if (IsLegacyNpc(traderNpc.gameObject))
			{
				RemoveLegacy(traderNpc.gameObject);
				continue;
			}
			_npc = traderNpc.gameObject;
			NpcStayOnLand npcStayOnLand = _npc.GetComponent<NpcStayOnLand>() ?? _npc.AddComponent<NpcStayOnLand>();
			npcStayOnLand.HoldAtHome = true;
			npcStayOnLand.SetHome(FindFloor ? FloorUnder(transform.position, Indoor ? 3.2f : 12f) : transform.position);
			if (string.Equals(TraderId, "troldad", StringComparison.OrdinalIgnoreCase))
			{
				MakeTroldadStroll(_npc, npcStayOnLand, FindFloor ? FloorUnder(transform.position, Indoor ? 3.2f : 12f) : transform.position);
			}
			MakeTraderWalk(_npc, npcStayOnLand, FindFloor ? FloorUnder(transform.position, Indoor ? 3.2f : 12f) : transform.position);
			if (!string.IsNullOrEmpty(SeatPrefab) && _npc.GetComponent<TraderSeated>() == null)
			{
				StartCoroutine(SitDown(_npc, npcStayOnLand));
			}
			return;
		}
		string text = "ImmersiveTrader_NPCLOOK_" + TraderId;
		GameObject prefab = PrefabManager.Instance.GetPrefab(text);
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Location anchor: prefab missing: " + text);
			return;
		}
		Vector3 vector = TraderSpotGuard.SafeSpot(TraderId) ?? (FindFloor ? FloorUnder(transform.position, Indoor ? 3.2f : 12f) : transform.position);
		bool activeSelf = prefab.activeSelf;
		prefab.SetActive(value: false);
		_npc = UnityEngine.Object.Instantiate(prefab, vector, transform.rotation);
		prefab.SetActive(activeSelf);
		ZNetView component = _npc.GetComponent<ZNetView>();
		if (component != null)
		{
			component.m_persistent = false;
		}
		_npc.SetActive(value: true);
		_ownsNpc = true;
		NpcStayOnLand npcStayOnLand2 = _npc.GetComponent<NpcStayOnLand>() ?? _npc.AddComponent<NpcStayOnLand>();
		npcStayOnLand2.HoldAtHome = true;
		if (string.Equals(TraderId, "troldad", StringComparison.OrdinalIgnoreCase))
		{
			npcStayOnLand2.LeashRadius = 4f;
			npcStayOnLand2.DisableDistanceTeleport = true;
			npcStayOnLand2.HoldAtHome = true;
			MakeTroldadStroll(_npc, npcStayOnLand2, vector);
		}
		if (Indoor)
		{
			npcStayOnLand2.HoldAtHome = true;
			npcStayOnLand2.DisableDistanceTeleport = true;
		}
		npcStayOnLand2.SetHome(vector);
		MakeTraderWalk(_npc, npcStayOnLand2, vector);
		StartCoroutine(KeepTraderFree(_npc, npcStayOnLand2));
		if (!string.IsNullOrEmpty(SeatPrefab))
		{
			StartCoroutine(SitDown(_npc, npcStayOnLand2));
		}
		if (!Indoor && string.IsNullOrEmpty(SeatPrefab))
		{
			StartCoroutine(KeepTraderOnFloor(_npc, npcStayOnLand2));
		}
		if (string.Equals(TraderId, "troldad", StringComparison.OrdinalIgnoreCase))
		{
			EnsureJackie();
		}
		Plugin.Log.LogDebug($"Location anchor created {TraderId} at {vector.x:0.00}, {vector.y:0.00}, {vector.z:0.00}");
	}

	private static void MakeTroldadStroll(GameObject npc, NpcStayOnLand land, Vector3 home)
	{
		land.HoldAtHome = false;
		land.DisableDistanceTeleport = true;
		(npc.GetComponent<TroldadStroll>() ?? npc.AddComponent<TroldadStroll>()).SetHomePosition(home);
	}

	private void MakeTraderWalk(GameObject npc, NpcStayOnLand land, Vector3 home)
	{
		TraderWalk component = npc.GetComponent<TraderWalk>();
		if (!(component == null) && string.IsNullOrEmpty(SeatPrefab))
		{
			land.HoldAtHome = false;
			land.DisableDistanceTeleport = true;
			component.SetHomePosition(home);
		}
	}

	private static Vector3 FloorUnder(Vector3 point, float above)
	{
		Vector3 vector = point + Vector3.up * above;
		float num = float.MaxValue;
		RaycastHit[] array = Physics.RaycastAll(vector, Vector3.down, above + 9f, -1, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!(raycastHit.collider.GetComponentInParent<Character>() != null) && (!(raycastHit.collider.GetComponentInParent<Heightmap>() == null) || IsFloorPiece(raycastHit.collider.transform)) && raycastHit.distance < num)
			{
				num = raycastHit.distance;
			}
		}
		if (num == float.MaxValue)
		{
			return point;
		}
		Vector3 result = vector + Vector3.down * num + Vector3.up * 0.02f;
		Plugin.Log.LogDebug($"Trader floor found {result.y - point.y:+0.00;-0.00} m from the camp ground.");
		return result;
	}

	private IEnumerator KeepTraderOnFloor(GameObject npc, NpcStayOnLand land)
	{
		yield return new WaitForSeconds(25f);
		int missed = 0;
		while (npc != null)
		{
			yield return new WaitForSeconds(4f);
			if (npc == null)
			{
				break;
			}
			ZNetView component = npc.GetComponent<ZNetView>();
			if (component != null && component.IsValid() && !component.IsOwner())
			{
				missed = 0;
				continue;
			}
			Vector3 position = npc.transform.position;
			if (SupportBelow(position, 1.6f).HasValue)
			{
				missed = 0;
				continue;
			}
			int num = missed + 1;
			missed = num;
			if (num < 3)
			{
				continue;
			}
			missed = 0;
			if (!_rebuiltCamp)
			{
				_rebuiltCamp = true;
				Plugin.Log.LogInfo("Trader " + TraderId + ": nothing carries him, the camp's buildings are built again first.");
				TraderCampBlueprint.RebuildAll();
				yield return new WaitForSeconds(12f);
				continue;
			}
			Vector3? vector = SupportBelow(position, 80f);
			if (vector.HasValue && !(position.y - vector.Value.y < 1.6f))
			{
				npc.transform.position = vector.Value;
				Rigidbody component2 = npc.GetComponent<Rigidbody>();
				if (component2 != null)
				{
					component2.velocity = Vector3.zero;
					component2.position = vector.Value;
				}
				land.SetHome(vector.Value);
				Plugin.Log.LogInfo($"Trader {TraderId}: nothing carried him ({position.y - vector.Value.y:0.0} m of air), he stands on the first floor below.");
			}
		}
	}

	private IEnumerator KeepTraderFree(GameObject npc, NpcStayOnLand land)
	{
		yield return new WaitForSeconds(8f);
		int blockedRows = 0;
		int round = 0;
		while (npc != null)
		{
			yield return new WaitForSeconds((round < 15) ? 4f : 30f);
			round++;
			if (npc == null)
			{
				break;
			}
			ZNetView component = npc.GetComponent<ZNetView>();
			if ((component != null && component.IsValid() && !component.IsOwner()) || ZNetScene.instance == null || !ZNetScene.instance.IsAreaReady(npc.transform.position))
			{
				continue;
			}
			if (!TraderSpotGuard.Blocked(npc, npc.transform.position, out string _, out List<Collider> _))
			{
				TraderSpotGuard.Check(TraderId, npc, transform.position);
				blockedRows = 0;
				continue;
			}
			int num = blockedRows + 1;
			blockedRows = num;
			if (num < 2)
			{
				continue;
			}
			blockedRows = 0;
			Vector3? vector = TraderSpotGuard.Check(TraderId, npc, FindFloor ? FloorUnder(transform.position, Indoor ? 3.2f : 12f) : transform.position);
			if (vector.HasValue)
			{
				npc.transform.position = vector.Value;
				Rigidbody component2 = npc.GetComponent<Rigidbody>();
				if (component2 != null)
				{
					component2.position = vector.Value;
					component2.linearVelocity = Vector3.zero;
				}
				land.SetHome(vector.Value);
				TroldadStroll component3 = npc.GetComponent<TroldadStroll>();
				if (component3 != null)
				{
					component3.SetHomePosition(vector.Value);
				}
			}
		}
	}

	internal static Vector3? SupportBelow(Vector3 point, float reach)
	{
		Vector3 vector = point + Vector3.up * 0.6f;
		float num = float.MaxValue;
		RaycastHit[] array = Physics.RaycastAll(vector, Vector3.down, reach + 0.6f, -1, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!(raycastHit.collider.GetComponentInParent<Character>() != null) && (!(raycastHit.collider.GetComponentInParent<Heightmap>() == null) || IsFloorPiece(raycastHit.collider.transform)) && raycastHit.distance < num)
			{
				num = raycastHit.distance;
			}
		}
		if (num != float.MaxValue)
		{
			return vector + Vector3.down * num + Vector3.up * 0.05f;
		}
		return null;
	}

	private static bool IsFloorPiece(Transform t)
	{
		while (t != null)
		{
			string text = t.name;
			if (text.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
			{
				if (text.IndexOf("floor", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("stair", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("rug", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("rock", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("cliff", StringComparison.OrdinalIgnoreCase) < 0)
				{
					return text.IndexOf("widestone", StringComparison.OrdinalIgnoreCase) >= 0;
				}
				return true;
			}
			t = t.parent;
		}
		return false;
	}

	private IEnumerator SitDown(GameObject npc, NpcStayOnLand? land)
	{
		for (int tries = 0; tries < 20; tries++)
		{
			if (!(npc != null))
			{
				break;
			}
			TraderSeatMarker traderSeatMarker = (from s in ((transform.parent != null) ? transform.parent : transform).GetComponentsInChildren<TraderSeatMarker>(includeInactive: true)
				where string.Equals(s.Prefab, SeatPrefab, StringComparison.OrdinalIgnoreCase) && s.Point != null
				orderby (s.Point.position - transform.position).sqrMagnitude
				select s).FirstOrDefault();
			if (traderSeatMarker != null)
			{
				if (land != null)
				{
					land.HoldAtHome = true;
					land.SetHome(traderSeatMarker.Point.position);
				}
				TraderSeated traderSeated = npc.GetComponent<TraderSeated>() ?? npc.AddComponent<TraderSeated>();
				traderSeated.Seat = traderSeatMarker;
				traderSeated.Pull = SeatPull;
				Plugin.Log.LogInfo("Trader " + TraderId + " seated on " + SeatPrefab + " (animation '" + traderSeatMarker.Animation + "').");
				yield break;
			}
			yield return new WaitForSeconds(1f);
		}
		Plugin.Log.LogWarning("Trader " + TraderId + ": seat " + SeatPrefab + " not found in the camp; standing instead.");
	}

	private void EnsureJackie()
	{
		if (_jackie != null)
		{
			return;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_Jackie");
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Location anchor: Jackie prefab missing");
			return;
		}
		bool activeSelf = prefab.activeSelf;
		prefab.SetActive(value: false);
		_jackie = UnityEngine.Object.Instantiate(prefab, transform.position + transform.right * 2.2f + transform.forward * 1.2f, transform.rotation);
		prefab.SetActive(activeSelf);
		ZNetView component = _jackie.GetComponent<ZNetView>();
		if (component != null)
		{
			component.m_persistent = false;
		}
		_jackie.SetActive(value: true);
		_ownsJackie = true;
		NpcStayOnLand npcStayOnLand = _jackie.GetComponent<NpcStayOnLand>() ?? _jackie.AddComponent<NpcStayOnLand>();
		npcStayOnLand.LeashRadius = 12f;
		npcStayOnLand.DisableDistanceTeleport = true;
		npcStayOnLand.SetHome(transform.position);
		JackieCompanion jackieCompanion = _jackie.GetComponent<JackieCompanion>() ?? _jackie.AddComponent<JackieCompanion>();
		jackieCompanion.CampRange = 12f;
		jackieCompanion.SetHome(transform);
		Plugin.Log.LogDebug($"Location anchor created Jackie for Troldad at {transform.position.x:0},{transform.position.z:0}");
	}

	internal static bool IsLegacyNpc(GameObject go)
	{
		string prefabName = Utils.GetPrefabName(go);
		if (prefabName.StartsWith("ImmersiveTrader_NPC_", StringComparison.Ordinal))
		{
			return !prefabName.StartsWith("ImmersiveTrader_NPCLOOK_", StringComparison.Ordinal);
		}
		return false;
	}

	private static void RemoveLegacy(GameObject go)
	{
		Plugin.Log.LogInfo($"Location anchor removed legacy trader {go.name} at {go.transform.position.x:0},{go.transform.position.z:0}");
		DestroyOwned(go);
	}

	private void OnDestroy()
	{
		IndoorAnchors.Remove(this);
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			if (_ownsJackie)
			{
				DestroyOwned(_jackie);
			}
			_jackie = null;
			if (_ownsNpc)
			{
				DestroyOwned(_npc);
			}
			_npc = null;
		}
	}

	private static void DestroyOwned(GameObject? obj)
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
