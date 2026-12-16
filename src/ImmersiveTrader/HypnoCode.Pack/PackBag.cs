using UnityEngine;

namespace HypnoCode.Pack;

[DefaultExecutionOrder(55)]
internal sealed class PackBag : MonoBehaviour
{
	private const float Along = 28f;

	private const float Out = 32f;

	private const float In = 3f;

	private const float Damping = 0.12f;

	private const float Jolt = 1.6f;

	private const float Evening = 0.05f;

	private const float LargestChange = 12f;

	private Transform animal;

	private float side = 1f;

	private float length = 0.5f;

	private float stiffness = 4.5f;

	private float along;

	private float alongSpeed;

	private float outward;

	private float outSpeed;

	private Vector3 last;

	private Vector3 moving;

	private bool started;

	internal void Init(Transform root, Vector3 hangs)
	{
		animal = root;
		side = ((hangs.x < 0f) ? (-1f) : 1f);
		length = Mathf.Max(0.2f, hangs.magnitude);
		stiffness = Mathf.Sqrt(9.81f / length);
	}

	private void LateUpdate()
	{
		if (animal == null)
		{
			return;
		}
		float num = Mathf.Min(Time.deltaTime, 0.05f);
		if (!(num <= 0f))
		{
			Vector3 position = transform.position;
			if (!started || (position - last).sqrMagnitude > 25f)
			{
				started = true;
				last = position;
				moving = Vector3.zero;
				along = (alongSpeed = (outward = (outSpeed = 0f)));
				return;
			}
			Vector3 b = (position - last) / num;
			last = position;
			Vector3 vector = Vector3.Lerp(moving, b, 1f - Mathf.Exp((0f - num) / 0.05f));
			Vector3 direction = Vector3.ClampMagnitude(vector - moving, 12f);
			moving = vector;
			Vector3 vector2 = animal.InverseTransformDirection(direction);
			float num2 = 1.6f / length * 57.29578f;
			alongSpeed += vector2.z * num2;
			outSpeed += ((0f - vector2.x) * side + Mathf.Abs(vector2.y) * 0.5f) * num2;
			Spring(ref along, ref alongSpeed, num, -28f, 28f);
			Spring(ref outward, ref outSpeed, num, -3f, 32f);
			transform.localRotation = Quaternion.Euler(along, 0f, outward * side);
		}
	}

	private void Spring(ref float value, ref float speed, float dt, float least, float most)
	{
		speed += ((0f - value) * stiffness * stiffness - 0.24f * stiffness * speed) * dt;
		value += speed * dt;
		if (value > most)
		{
			value = most;
			if (speed > 0f)
			{
				speed = 0f;
			}
		}
		if (value < least)
		{
			value = least;
			if (speed < 0f)
			{
				speed *= -0.3f;
			}
		}
	}
}
