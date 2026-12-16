using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class Timed : MonoBehaviour
{
	private float born;

	private float emitFor = 3f;

	private float life = 6f;

	private bool stopped;

	internal Timed Setup(float emitSeconds, float lifeSeconds)
	{
		born = Time.time;
		emitFor = emitSeconds;
		life = lifeSeconds;
		return this;
	}

	private void Update()
	{
		float num = Time.time - born;
		if (!stopped && num >= emitFor)
		{
			stopped = true;
			ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
		if (num >= life)
		{
			Object.Destroy(gameObject);
		}
	}
}
