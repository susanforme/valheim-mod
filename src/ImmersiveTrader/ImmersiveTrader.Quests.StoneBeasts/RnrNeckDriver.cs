using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

public sealed class RnrNeckDriver : MonoBehaviour
{
	public Transform[] Bones;

	public Quaternion[] Rest;

	public Quaternion[] Sculpt;

	public float[] Untwist;

	public float HeadYaw;

	private Character character;

	private BaseAI ai;

	private Quaternion[] delta;

	private float look;

	private void Awake()
	{
		character = GetComponent<Character>();
		ai = GetComponent<BaseAI>();
	}

	private void LateUpdate()
	{
		if (Bones == null || Bones.Length == 0 || character == null || character.IsDead())
		{
			return;
		}
		if (delta == null || delta.Length != Bones.Length)
		{
			delta = new Quaternion[Bones.Length];
		}
		bool flag = (ai != null && ai.IsAlerted()) || character.InAttack() || character.GetVelocity().sqrMagnitude > 0.25f;
		look = Mathf.MoveTowards(look, flag ? 1f : 0f, Time.deltaTime * 1.8f);
		float num = look * look * (3f - 2f * look);
		Quaternion rotation = transform.rotation;
		Quaternion quaternion = Quaternion.Inverse(rotation);
		for (int i = 0; i < Bones.Length; i++)
		{
			delta[i] = ((Bones[i] != null) ? (quaternion * Bones[i].rotation * Quaternion.Inverse(Rest[i])) : Quaternion.identity);
		}
		for (int j = 0; j < Bones.Length; j++)
		{
			if (!(Bones[j] == null))
			{
				Quaternion quaternion2 = Quaternion.AngleAxis((0f - HeadYaw) * Untwist[j] * num, Vector3.up);
				Bones[j].rotation = rotation * delta[j] * quaternion2 * Sculpt[j] * Rest[j];
			}
		}
	}
}
