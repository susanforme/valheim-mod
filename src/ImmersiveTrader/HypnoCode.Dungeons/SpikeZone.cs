using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SpikeZone : MonoBehaviour
{
	internal Vector3 Centre;

	internal Vector3 Size;

	internal float Damage = 30f;

	private float next;

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead())
		{
			Vector3 vector = transform.InverseTransformPoint(localPlayer.transform.position) - Centre;
			if (!(Mathf.Abs(vector.x) > Size.x / 2f) && !(Mathf.Abs(vector.y) > Size.y / 2f) && !(Mathf.Abs(vector.z) > Size.z / 2f))
			{
				next = Time.time + 0.6f;
				HitData hitData = new HitData();
				hitData.m_damage.m_pierce = Damage;
				hitData.m_point = localPlayer.transform.position;
				hitData.m_dir = Vector3.up;
				hitData.m_pushForce = 0f;
				localPlayer.Damage(hitData);
				Fx.Play("vfx_clubhit", localPlayer.transform.position + Vector3.up * 0.3f, Quaternion.identity, 2f);
			}
		}
	}
}
