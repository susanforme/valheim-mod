using UnityEngine;

internal sealed class RnrBloodReplay : MonoBehaviour
{
	private float next = 6f;

	private int left = 3;

	private void Update()
	{
		if (left <= 0)
		{
			return;
		}
		next -= Time.deltaTime;
		if (next > 0f)
		{
			return;
		}
		next = 10f;
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && !((localPlayer.transform.position - transform.position).sqrMagnitude > 1600f))
		{
			left--;
			ParticleSystem component = GetComponent<ParticleSystem>();
			if ((bool)component)
			{
				component.Play(withChildren: true);
			}
		}
	}
}
