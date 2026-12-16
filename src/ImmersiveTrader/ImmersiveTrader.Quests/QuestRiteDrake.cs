using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestRiteDrake : MonoBehaviour
{
	private ZNetView view;

	private Character body;

	private Rigidbody mass;

	internal bool Standing;

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		body = GetComponent<Character>();
		mass = GetComponent<Rigidbody>();
	}

	private void FixedUpdate()
	{
		if (!view || !view.IsValid() || !view.IsOwner() || !ZNet.instance)
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		long num = zDO.GetLong("it_rite_born", 0L);
		double num2 = ((num == 0L) ? double.MaxValue : QuestRite.Since(num));
		if (num2 >= 45.0)
		{
			ZNetScene.instance.Destroy(gameObject);
			return;
		}
		Vector3 vec = zDO.GetVec3("it_rite_center", transform.position);
		Vector3 vector = Quaternion.Euler(0f, zDO.GetFloat("it_rite_angle"), 0f) * Vector3.forward;
		if (num2 >= 30.0)
		{
			Standing = false;
			Vector3 normalized = (vector + Vector3.up * 0.4f).normalized;
			body.SetRun(run: true);
			body.SetLookDir(normalized);
			body.SetMoveDir(normalized);
			return;
		}
		Vector3 vector2 = vec + vector * 8f;
		float b = (ZoneSystem.instance ? ZoneSystem.instance.GetGroundHeight(vector2) : vec.y);
		vector2.y = Mathf.Max(vec.y, b) + 2.5f;
		Vector3 vector3 = vector2 - transform.position;
		float magnitude = vector3.magnitude;
		if (magnitude > 1f)
		{
			Standing = false;
			Vector3 vector4 = vector3 / magnitude;
			body.SetRun(magnitude > 10f);
			body.SetLookDir(vector4);
			body.SetMoveDir(vector4 * Mathf.Clamp(magnitude / 5f, 0.2f, 1f));
			return;
		}
		Standing = true;
		body.SetRun(run: false);
		body.SetMoveDir(Vector3.zero);
		Vector3 forward = vec - transform.position;
		forward.y = 0f;
		if (!(forward.sqrMagnitude < 0.01f))
		{
			Quaternion rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), 180f * Time.fixedDeltaTime);
			transform.rotation = rotation;
			if ((bool)mass)
			{
				mass.rotation = rotation;
			}
			body.SetLookDir(forward.normalized);
		}
	}
}
