using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class StalactiteStrike : MonoBehaviour
{
	internal float Damage = 30f;

	internal float Radius = 1.05f;

	private bool done;

	private void FixedUpdate()
	{
		if (done)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead())
		{
			Vector3 vector = localPlayer.transform.position - transform.position;
			if (!(new Vector2(vector.x, vector.z).magnitude > Radius) && !(vector.y > 0.4f) && !(vector.y < -2.2f))
			{
				done = true;
				ExactDamage.Hit(localPlayer, Damage, transform.position);
			}
		}
	}
}
