using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

public sealed class DummySpot : MonoBehaviour
{
	internal const string KeyTrader = "it_dummy_trader";

	public string TraderId = string.Empty;

	public bool IsDefault;

	private static readonly List<DummySpot> Active = new List<DummySpot>();

	private GameObject? _dummy;

	private bool _owned;

	private bool _groundReady;

	private float _enabledAt;

	private float _nextCheck;

	private const int MadeLimit = 3;

	private const float MadeWindow = 60f;

	private const float MadePause = 300f;

	private int _made;

	private float _madeSince;

	private float _pausedUntil;

	private void OnEnable()
	{
		_enabledAt = Time.time;
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
		if (!(TraderId != "mokra_dzika"))
		{
			MokraGround mokraGround = MokraGround.Of(gameObject);
			if (mokraGround.Empty)
			{
				mokraGround.Heap(Vector3.zero, 1.5f, 1f);
			}
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	internal static DummySpot? Nearest(Vector3 point, float range)
	{
		return (from c in Active
			where c != null
			orderby (c.transform.position - point).sqrMagnitude
			select c).FirstOrDefault((DummySpot c) => Vector3.Distance(c.transform.position, point) <= range);
	}

	private IEnumerator Start()
	{
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			yield return CampGroundPad.WaitForGround(transform);
			_groundReady = true;
		}
	}

	internal void Relocate(Vector3 localPosition, float rotationY)
	{
		IsDefault = false;
		transform.localPosition = localPosition;
		transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
		if (_owned)
		{
			Remove();
		}
		_nextCheck = 0f;
		_made = 0;
		_pausedUntil = 0f;
	}

	private void Update()
	{
		if (Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 2f;
		if (!MultiplayerNetwork.IsDedicatedServer && !string.IsNullOrEmpty(TraderId) && _groundReady)
		{
			if (!DummyConfig.Enabled.Value)
			{
				Remove();
			}
			else if (_dummy == null)
			{
				_owned = false;
				Ensure();
			}
			else
			{
				ResolveDuplicates();
			}
		}
	}

	private IEnumerable<DummyUse> Mine()
	{
		return DummyUse.All.Where((DummyUse d) => d.TraderId == TraderId && Vector3.Distance(d.transform.position, transform.position) < 3f);
	}

	private Vector3 StandAt()
	{
		Vector3 position = transform.position;
		float y = position.y;
		position.y = TraderNoticeBoard.SurfaceBelow(position, y + 1.5f, transform) + 0.05f;
		if (!IsDefault || Mathf.Abs(position.y - y) <= 2.5f)
		{
			return position;
		}
		Vector3 result = position;
		float num = Mathf.Abs(position.y - y);
		for (float num2 = 2f; num2 <= 8f; num2 += 2f)
		{
			for (int i = 0; i < 8; i++)
			{
				float f = (float)i * MathF.PI / 4f;
				Vector3 vector = new Vector3(position.x + Mathf.Cos(f) * num2, y, position.z + Mathf.Sin(f) * num2);
				vector.y = TraderNoticeBoard.SurfaceBelow(vector, y + 1.5f, transform) + 0.05f;
				float num3 = Mathf.Abs(vector.y - y);
				if (num3 < num)
				{
					result = vector;
					num = num3;
				}
				if (num3 <= 1.2f)
				{
					return vector;
				}
			}
		}
		return result;
	}

	private void Ensure()
	{
		if (Player.m_localPlayer == null || ZNetScene.instance == null || !ZNetScene.instance.IsAreaReady(transform.position) || Time.time - _enabledAt < 4f)
		{
			return;
		}
		DummyUse dummyUse = Mine().FirstOrDefault();
		if (dummyUse != null)
		{
			_dummy = dummyUse.gameObject;
			_owned = false;
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("TD_TraderDummy");
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Dummy " + TraderId + ": prefab TD_TraderDummy is missing.");
			_nextCheck = Time.time + 30f;
		}
		else
		{
			if (Time.time < _pausedUntil)
			{
				return;
			}
			if (Time.time - _madeSince > 60f)
			{
				_madeSince = Time.time;
				_made = 0;
			}
			if (_made >= 3)
			{
				_pausedUntil = Time.time + 300f;
				_made = 0;
				Plugin.Log.LogWarning($"Dummy {TraderId}: made {3} times within a minute and gone again each time (another mod removing it?), not made again for {5f:0} minutes.");
				return;
			}
			_made++;
			Vector3 position = StandAt();
			bool activeSelf = prefab.activeSelf;
			prefab.SetActive(value: false);
			GameObject gameObject;
			try
			{
				gameObject = UnityEngine.Object.Instantiate(prefab, position, transform.rotation);
			}
			finally
			{
				prefab.SetActive(activeSelf);
			}
			ZNetView component = gameObject.GetComponent<ZNetView>();
			if (component != null)
			{
				component.m_persistent = false;
			}
			gameObject.SetActive(value: true);
			((component != null && component.IsValid()) ? component.GetZDO() : null)?.Set("it_dummy_trader", TraderId);
			_dummy = gameObject;
			_owned = true;
			Plugin.Log.LogDebug($"Dummy {TraderId}: stands at {position.x:0.0}, {position.y:0.0}, {position.z:0.0}.");
		}
	}

	private void ResolveDuplicates()
	{
		GameObject gameObject = null;
		ZDOID zDOID = ZDOID.None;
		foreach (DummyUse item in Mine())
		{
			ZDOID id = item.Id;
			if (!(id == ZDOID.None) && (gameObject == null || id.UserID < zDOID.UserID || (id.UserID == zDOID.UserID && id.ID < zDOID.ID)))
			{
				gameObject = item.gameObject;
				zDOID = id;
			}
		}
		if (!(gameObject == null) && !(gameObject == _dummy))
		{
			if (_owned)
			{
				Plugin.Log.LogInfo($"Dummy {TraderId}: a duplicate was removed, keeping {zDOID}.");
				Erase(_dummy);
			}
			_dummy = gameObject;
			_owned = false;
		}
	}

	private void Remove()
	{
		if (_owned)
		{
			Erase(_dummy);
		}
		_dummy = null;
		_owned = false;
	}

	private static void Erase(GameObject? obj)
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

	private void OnDestroy()
	{
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			if (_owned)
			{
				Erase(_dummy);
			}
			_dummy = null;
		}
	}
}
