using System;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class FortressRuntime : MonoBehaviour
{
	internal ZNetView View;
	private bool built;
	private float retry;
	internal bool IsBuilt => built;
	private void Awake()
	{
		View = GetComponent<ZNetView>();
	}

	private void Update()
	{
		if (built || Time.unscaledTime < retry || !View || !View.IsValid() || View.GetZDO().GetString("dr_fortress_id").Length == 0)
		{
			return;
		}
		retry = Time.unscaledTime + 5f;
		try
		{
			GameObject copy = FortressAssets.Copy(transform);
			for (int i = 0; i < 2; i++)
			{
				Transform[] array = FortressAssets.Doors(copy, i);
				for (int j = -1; j <= 1; j += 2)
				{
					GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
					gameObject.name = "Fortress gate " + i + " mechanism " + j;
					gameObject.transform.SetParent(transform, worldPositionStays: false);
					gameObject.transform.localPosition = FortressAssets.GateControlPosition(i, j);
					gameObject.transform.localScale = new Vector3(0.5f, 1.1f, 0.5f);
					gameObject.layer = LayerMask.NameToLayer("piece");
					FortressGate fortressGate = gameObject.AddComponent<FortressGate>();
					fortressGate.Root = this;
					fortressGate.DoorIndex = i;
					fortressGate.Moving = ((j == -1) ? array : null);
				}
			}
			GameObject gameObject2 = new GameObject("DreadRifts fortress pylon");
			gameObject2.SetActive(value: false);
			gameObject2.transform.SetParent(transform, worldPositionStays: false);
			GameObject gameObject3 = UnityEngine.Object.Instantiate(PrefabManager.Instance.GetPrefab("guard_stone"), gameObject2.transform);
			gameObject3.transform.localPosition = Vector3.zero;
			gameObject3.transform.localRotation = Quaternion.identity;
			foreach (MonoBehaviour item in gameObject3.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
			{
				if ((bool)item)
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
			Collider[] componentsInChildren = gameObject3.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren)
			{
				if (collider.isTrigger)
				{
					UnityEngine.Object.DestroyImmediate(collider);
				}
			}
			Rigidbody[] componentsInChildren2 = gameObject3.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			for (int k = 0; k < componentsInChildren2.Length; k++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[k]);
			}
			gameObject3.SetActive(value: true);
			float num = transform.position.y;
			Physics.SyncTransforms();
			RaycastHit[] array2 = Physics.RaycastAll(transform.position + Vector3.up * 8f, Vector3.down, 12f, LayerMask.GetMask("piece", "terrain"), QueryTriggerInteraction.Ignore);
			for (int k = 0; k < array2.Length; k++)
			{
				RaycastHit raycastHit = array2[k];
				if (raycastHit.collider.GetComponentInParent<FortressRuntime>() == this || (bool)raycastHit.collider.GetComponentInParent<Heightmap>())
				{
					num = Mathf.Max(num, raycastHit.point.y);
				}
			}
			gameObject2.transform.localPosition = new Vector3(0f, num - transform.position.y + 0.05f, 0f);
			gameObject2.layer = LayerMask.NameToLayer("piece");
			gameObject2.AddComponent<FortressPylon>().Root = this;
			gameObject2.SetActive(value: true);
			built = true;
		}
		catch (Exception error)
		{
			Plugin.Instance?.Fail(error);
		}
	}

	internal FortressRecord Snapshot()
	{
		ZDO zDO = View.GetZDO();
		return new FortressRecord
		{
			Id = zDO.GetString("dr_fortress_id"),
			Run = zDO.GetString("dr_fortress_run"),
			Owner = zDO.GetLong("dr_fortress_owner", 0L),
			Revision = zDO.GetInt("dr_fortress_revision"),
			Phase = FortressPhase.Placed,
			NetworkId = RiftWire.Identity(zDO),
			Position = RiftWire.Pos(transform.position),
			Rotation = transform.eulerAngles.y
		};
	}
}
