using System;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaReturnGate : MonoBehaviour
{
	public string RunId;
	public string ArenaId;
	private float nextAttempt;
	private bool armed;
	public bool OpenPose { get; private set; }
	internal static Quaternion RotationFor(ArenaSite site)
	{
		Vector3 vector = RiftWire.Vec(site.Origin) - RiftWire.Vec(site.Checkpoint);
		vector.y = 0f;
		return Quaternion.LookRotation((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.forward);
	}

	internal static Vector3 PositionFor(ArenaSite site)
	{
		return RiftWire.Vec(site.Checkpoint) - RotationFor(site) * Vector3.forward * 3.25f - Vector3.up * 1.2f;
	}

	internal static bool Contains(ArenaSite site, Vector3 position)
	{
		if (site != null)
		{
			return RiftGate.ContainsEntry(Quaternion.Inverse(RotationFor(site)) * (position - PositionFor(site)));
		}
		return false;
	}

	internal static bool BlocksStation(ArenaSite site, Vector3 position)
	{
		Vector3 vector = Quaternion.Inverse(RotationFor(site)) * (position - PositionFor(site));
		if (Mathf.Abs(vector.x) < 6.5f && vector.z > -8.5f)
		{
			return vector.z < 3.5f;
		}
		return false;
	}

	internal static ArenaReturnGate Create(ArenaRuntime arena, ArenaSite site)
	{
		GameObject gameObject = new GameObject("DreadRifts Return Gate");
		gameObject.transform.SetParent(arena.Geometry.Root.transform, worldPositionStays: false);
		gameObject.SetActive(value: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(PrefabManager.Instance.GetPrefab("DreadRifts_Gate"), PositionFor(site), RotationFor(site), gameObject.transform);
		gameObject2.name = "DreadRifts Arena Gate";
		Door component = gameObject2.GetComponent<Door>();
		GameObject gameObject3 = (component ? component.m_openEnable : null);
		foreach (MonoBehaviour item in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
		{
			UnityEngine.Object.DestroyImmediate(item);
		}
		Rigidbody[] componentsInChildren = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		foreach (Rigidbody obj in componentsInChildren)
		{
			obj.isKinematic = true;
			obj.useGravity = false;
		}
		Animator componentInChildren = gameObject2.GetComponentInChildren<Animator>(includeInactive: true);
		if (!componentInChildren || !componentInChildren.runtimeAnimatorController)
		{
			throw new InvalidOperationException("⟦dr_error_103⟧");
		}
		AnimationClip animationClip = componentInChildren.runtimeAnimatorController.animationClips.FirstOrDefault((AnimationClip x) => x.name == "Open");
		if (!animationClip)
		{
			throw new InvalidOperationException("⟦dr_error_104⟧");
		}
		ArenaReturnGate arenaReturnGate = gameObject2.AddComponent<ArenaReturnGate>();
		arenaReturnGate.RunId = arena.RunId;
		arenaReturnGate.ArenaId = arena.Id;
		componentInChildren.enabled = false;
		gameObject2.SetActive(value: true);
		gameObject.SetActive(value: true);
		animationClip.SampleAnimation(componentInChildren.gameObject, animationClip.length);
		if ((bool)gameObject3)
		{
			gameObject3.SetActive(value: true);
		}
		arenaReturnGate.OpenPose = true;
		Physics.SyncTransforms();
		return arenaReturnGate;
	}

	private void Update()
	{
		if ((bool)Plugin.Instance && !GUIManager.IsHeadless())
		{
			Player localPlayer = Player.m_localPlayer;
			RiftClient client = Plugin.Instance.Client;
			if (!localPlayer || localPlayer.IsDead() || localPlayer.IsTeleporting() || !client.InTrial || client.Own.Dead || client.Run.Id != RunId || client.Run.ArenaId != ArenaId)
			{
				armed = false;
			}
			else if (!RiftGate.ContainsEntry(transform.InverseTransformPoint(localPlayer.transform.position)))
			{
				armed = true;
			}
			else if (armed && !(Time.unscaledTime < nextAttempt))
			{
				nextAttempt = Time.unscaledTime + 3f;
				client.Send("leave_gate");
			}
		}
	}
}
