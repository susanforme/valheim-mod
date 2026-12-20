using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class LaunchedWeaponVisual : MonoBehaviour
{
	internal const string Rpc = "el-olv";

	private const float ArcPerMetre = 0.15f;

	private const float MaxArcHeight = 4f;

	private const float MinPhaseTime = 0.05f;

	private Player _thrower;

	private bool _leftHand;

	private GameObject _hiddenHandModel;

	private Vector3 _start;

	private Vector3 _landing;

	private float _outTime;

	private float _hangTime;

	private float _backTime;

	private float _arcHeight;

	private float _elapsed;

	internal static void Broadcast(Player player, ItemDrop.ItemData weapon, bool leftHand, Vector3 landing, float outTime, float hangTime, float backTime)
	{
		if (!(((Character)player).m_nview == null) && ((Character)player).m_nview.IsValid() && !(weapon.m_dropPrefab == null))
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(weapon.m_dropPrefab.name.GetStableHashCode());
			zPackage.Write(leftHand);
			zPackage.Write(landing);
			zPackage.Write(outTime);
			zPackage.Write(hangTime);
			zPackage.Write(backTime);
			((Character)player).m_nview.InvokeRPC(ZNetView.Everybody, "el-olv", zPackage);
		}
	}

	internal static void OnRpc(Player thrower, ZPackage pkg)
	{
		if (thrower == null || (ZNet.instance != null && ZNet.instance.IsDedicated()))
		{
			return;
		}
		int hash = pkg.ReadInt();
		bool leftHand = pkg.ReadBool();
		Vector3 landing = pkg.ReadVector3();
		float outTime = pkg.ReadSingle();
		float hangTime = pkg.ReadSingle();
		float backTime = pkg.ReadSingle();
		Transform transform = ObjectDB.instance?.GetItemPrefab(hash)?.transform.Find("attach");
		if (!(transform == null))
		{
			GameObject gameObject = new GameObject("EL_OverwhelmingLaunch");
			GameObject gameObject2 = Object.Instantiate(transform.gameObject, gameObject.transform, worldPositionStays: false);
			Collider[] componentsInChildren = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			gameObject2.AddComponent<Spinny>();
			gameObject.AddComponent<LaunchedWeaponVisual>().Begin(thrower, leftHand, landing, outTime, hangTime, backTime);
		}
	}

	private void Begin(Player thrower, bool leftHand, Vector3 landing, float outTime, float hangTime, float backTime)
	{
		_thrower = thrower;
		_leftHand = leftHand;
		_start = HandPosition();
		_landing = landing;
		_outTime = Mathf.Max(0.05f, outTime);
		_hangTime = Mathf.Max(0f, hangTime);
		_backTime = Mathf.Max(0.05f, backTime);
		_arcHeight = Mathf.Min(4f, Vector3.Distance(_start, _landing) * 0.15f);
		transform.position = _start;
		VisEquipment visEquipment = ((Humanoid)thrower).m_visEquipment;
		GameObject gameObject;
		if (visEquipment == null)
		{
			gameObject = null;
		}
		else
		{
			gameObject = (leftHand ? visEquipment.m_leftItemInstance : visEquipment.m_rightItemInstance);
		}
		if (gameObject != null && gameObject.activeSelf)
		{
			gameObject.SetActive(value: false);
			_hiddenHandModel = gameObject;
		}
	}

	private Vector3 HandPosition()
	{
		VisEquipment visEquipment = ((Humanoid)_thrower).m_visEquipment;
		Transform transform;
		if (visEquipment == null)
		{
			transform = null;
		}
		else
		{
			transform = (_leftHand ? visEquipment.m_leftHand : visEquipment.m_rightHand);
		}
		if (!(transform != null))
		{
			return _thrower.GetCenterPoint();
		}
		return transform.position;
	}

	private static Vector3 Arc(Vector3 from, Vector3 to, float t, float height)
	{
		return Vector3.Lerp(from, to, t) + Vector3.up * (height * 4f * t * (1f - t));
	}

	public void Update()
	{
		if (_thrower == null)
		{
			Object.Destroy(gameObject);
			return;
		}
		_elapsed += Time.deltaTime;
		if (_elapsed < _outTime)
		{
			transform.position = Arc(_start, _landing, _elapsed / _outTime, _arcHeight);
			return;
		}
		float num = _elapsed - _outTime - _hangTime;
		if (num < 0f)
		{
			transform.position = _landing;
		}
		else if (num >= _backTime)
		{
			Object.Destroy(gameObject);
		}
		else
		{
			transform.position = Arc(_landing, HandPosition(), num / _backTime, _arcHeight);
		}
	}

	public void OnDestroy()
	{
		if (_hiddenHandModel != null)
		{
			_hiddenHandModel.SetActive(value: true);
		}
	}
}
