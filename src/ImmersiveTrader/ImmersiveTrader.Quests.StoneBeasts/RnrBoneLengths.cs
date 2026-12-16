using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class RnrBoneLengths
{
	internal static void Restore(Transform[] bones, Vector3[] local, float[] lengths, ref Vector3[] last, ref Vector3[] anim)
	{
		if (bones == null || local == null || lengths == null || lengths.Length != local.Length)
		{
			return;
		}
		if (last == null || last.Length != local.Length)
		{
			last = (Vector3[])local.Clone();
		}
		if (anim == null || anim.Length != local.Length)
		{
			anim = new Vector3[local.Length];
			for (int i = 0; i < local.Length; i++)
			{
				anim[i] = local[i] / Mathf.Max(0.01f, lengths[i]);
			}
		}
		for (int j = 0; j < bones.Length && j < local.Length; j++)
		{
			if (!(bones[j] == null))
			{
				Vector3 localPosition = bones[j].localPosition;
				if ((localPosition - last[j]).sqrMagnitude > 1E-10f)
				{
					anim[j] = localPosition;
				}
				Vector3 vector = local[j] + (anim[j] - local[j] / Mathf.Max(0.01f, lengths[j]));
				bones[j].localPosition = vector;
				last[j] = vector;
			}
		}
	}
}
