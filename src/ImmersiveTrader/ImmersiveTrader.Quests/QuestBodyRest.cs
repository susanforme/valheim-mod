using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestBodyRest : MonoBehaviour
{
	private const float Settle = 4f;

	private const float Stray = 2f;

	internal Rigidbody[] Bodies = new Rigidbody[0];

	private Vector3 start;

	private float passed;

	private void Start()
	{
		if (Bodies.Length != 0)
		{
			start = Bodies[0].position;
		}
	}

	private void FixedUpdate()
	{
		if (Bodies.Length == 0 || !Bodies[0])
		{
			Object.Destroy(this);
			return;
		}
		passed += Time.fixedDeltaTime;
		Vector3 position = Bodies[0].position;
		if (ZoneSystem.instance != null)
		{
			float num = ZoneSystem.instance.GetGroundHeight(position) - position.y;
			if (num > 0.3f)
			{
				Rigidbody[] bodies = Bodies;
				foreach (Rigidbody obj in bodies)
				{
					obj.position += Vector3.up * (num + 0.4f);
					obj.velocity = Vector3.zero;
				}
			}
		}
		Vector3 vector = Bodies[0].position - start;
		vector.y = 0f;
		if (!(passed < 4f) || !(vector.magnitude < 2f))
		{
			Rigidbody[] bodies = Bodies;
			foreach (Rigidbody obj2 in bodies)
			{
				obj2.velocity = Vector3.zero;
				obj2.angularVelocity = Vector3.zero;
				obj2.isKinematic = true;
			}
			Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			Object.Destroy(this);
		}
	}
}
