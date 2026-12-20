using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class ThrownShieldVisual : MonoBehaviour
{
	internal const string Rpc = "el-stv";

	private const float SpinDegreesPerSecond = 1080f;

	private const float ImpactFxLifetime = 5f;

	private Player _thrower;

	private EffectList _impactEffects;

	private bool _impactPlayed;

	private GameObject _hiddenHandModel;

	private Vector3 _start;

	private Vector3 _end;

	private float _outTime;

	private float _hangTime;

	private float _backTime;

	private float _elapsed;

	private float _spin;

	internal static void Broadcast(Player player, ItemDrop.ItemData shield, Vector3 end, float outTime, float hangTime, float backTime, bool hitSolid)
	{
		if (!(((Character)player).m_nview == null) && ((Character)player).m_nview.IsValid() && !(shield.m_dropPrefab == null))
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(shield.m_dropPrefab.name.GetStableHashCode());
			zPackage.Write(end);
			zPackage.Write(outTime);
			zPackage.Write(hangTime);
			zPackage.Write(backTime);
			zPackage.Write(hitSolid);
			((Character)player).m_nview.InvokeRPC(ZNetView.Everybody, "el-stv", zPackage);
		}
	}

	internal static void OnRpc(Player thrower, ZPackage pkg)
	{
		if (thrower == null || (ZNet.instance != null && ZNet.instance.IsDedicated()))
		{
			return;
		}
		int hash = pkg.ReadInt();
		Vector3 end = pkg.ReadVector3();
		float outTime = pkg.ReadSingle();
		float hangTime = pkg.ReadSingle();
		float backTime = pkg.ReadSingle();
		bool flag = pkg.ReadBool();
		GameObject gameObject = ObjectDB.instance?.GetItemPrefab(hash);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("attach") : null);
		if (!(transform == null))
		{
			GameObject gameObject2 = new GameObject("EL_ShieldThrow");
			GameObject gameObject3 = Object.Instantiate(transform.gameObject, gameObject2.transform, worldPositionStays: false);
			Collider[] componentsInChildren = gameObject3.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			LayFlat(gameObject3.transform);
			ThrownShieldVisual thrownShieldVisual = gameObject2.AddComponent<ThrownShieldVisual>();
			thrownShieldVisual._impactEffects = ((!flag) ? null : gameObject.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_blockEffect);
			thrownShieldVisual.Begin(thrower, end, outTime, hangTime, backTime);
		}
	}

	private static void LayFlat(Transform model)
	{
		MeshFilter[] componentsInChildren = model.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		bool flag = false;
		Vector3 vector = Vector3.positiveInfinity;
		Vector3 vector2 = Vector3.negativeInfinity;
		MeshFilter[] array = componentsInChildren;
		foreach (MeshFilter meshFilter in array)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (!(sharedMesh == null))
			{
				Bounds bounds = sharedMesh.bounds;
				for (int j = 0; j < 8; j++)
				{
					Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
					Vector3 rhs = model.InverseTransformPoint(meshFilter.transform.TransformPoint(position));
					vector = Vector3.Min(vector, rhs);
					vector2 = Vector3.Max(vector2, rhs);
					flag = true;
				}
			}
		}
		if (flag)
		{
			Vector3 vector3 = vector2 - vector;
			Vector3 fromDirection;
			if (vector3.x <= vector3.y && vector3.x <= vector3.z)
			{
				fromDirection = Vector3.right;
			}
			else
			{
				fromDirection = ((vector3.y <= vector3.z) ? Vector3.up : Vector3.forward);
			}
			Quaternion quaternion = Quaternion.FromToRotation(fromDirection, Vector3.up);
			Vector3 vector4 = Vector3.Scale(model.localScale, (vector + vector2) * 0.5f);
			model.localRotation = quaternion;
			model.localPosition = -(quaternion * vector4);
		}
	}

	private void Begin(Player thrower, Vector3 end, float outTime, float hangTime, float backTime)
	{
		_thrower = thrower;
		_start = ShieldThrow.LeftHandPosition(thrower);
		_end = end;
		_outTime = Mathf.Max(0.05f, outTime);
		_hangTime = Mathf.Max(0f, hangTime);
		_backTime = Mathf.Max(0.05f, backTime);
		transform.position = _start;
		VisEquipment visEquipment = ((Humanoid)thrower).m_visEquipment;
		GameObject gameObject = ((visEquipment != null) ? visEquipment.m_leftItemInstance : null);
		if (gameObject != null && gameObject.activeSelf)
		{
			gameObject.SetActive(value: false);
			_hiddenHandModel = gameObject;
		}
	}

	public void Update()
	{
		if (_thrower == null)
		{
			Object.Destroy(gameObject);
			return;
		}
		_elapsed += Time.deltaTime;
		transform.position = ShieldThrow.PathPosition(_start, _end, ShieldThrow.LeftHandPosition(_thrower), _outTime, _hangTime, _backTime, _elapsed, out var leg);
		if (leg != 0 && !_impactPlayed)
		{
			_impactPlayed = true;
			PlayImpact();
		}
		if (leg == 3)
		{
			Object.Destroy(gameObject);
			return;
		}
		_spin = (_spin + 1080f * Time.deltaTime) % 360f;
		transform.rotation = Quaternion.AngleAxis(_spin, Vector3.up);
	}

	private void PlayImpact()
	{
		if (_impactEffects?.m_effectPrefabs == null)
		{
			return;
		}
		EffectList.EffectData[] effectPrefabs = _impactEffects.m_effectPrefabs;
		foreach (EffectList.EffectData effectData in effectPrefabs)
		{
			if (effectData != null && effectData.m_enabled && effectData.m_prefab != null)
			{
				LocalFx.Spawn(effectData.m_prefab, _end, Quaternion.identity, 1f, null, 5f, noCameraShake: true);
			}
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
