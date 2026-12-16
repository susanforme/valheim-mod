using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class KillZone : MonoBehaviour
{
	internal Vector3 Half;

	private float next;

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead() && !localPlayer.IsTeleporting() && !(Time.time < next))
		{
			Vector3 vector = transform.InverseTransformPoint(localPlayer.transform.position);
			if (!(Mathf.Abs(vector.x) > Half.x) && !(Mathf.Abs(vector.y) > Half.y) && !(Mathf.Abs(vector.z) > Half.z))
			{
				next = Time.time + 2f;
				HitData hitData = new HitData();
				hitData.m_damage.m_damage = 100000f;
				hitData.m_blockable = false;
				hitData.m_dodgeable = false;
				hitData.m_point = localPlayer.transform.position;
				hitData.m_dir = Vector3.down;
				localPlayer.Damage(hitData);
			}
		}
	}
}
