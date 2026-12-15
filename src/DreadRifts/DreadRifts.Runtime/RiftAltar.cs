using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftAltar : MonoBehaviour, IDestructible
{
	public string RunId;
	public DestructibleType GetDestructibleType()
	{
		return DestructibleType.Default;
	}

	public void Damage(HitData hit)
	{
		Character attacker = hit.GetAttacker();
		RiftActor riftActor = (attacker ? attacker.GetComponent<RiftActor>() : null);
		if ((bool)riftActor && (bool)riftActor.View && riftActor.View.IsOwner() && !(riftActor.RunId != RunId))
		{
			float num = hit.m_damage.GetTotalDamage() * riftActor.DamageFactor;
			if (!(num <= 0f))
			{
				Plugin.Instance.Wire.Request(new RiftRequest
				{
					Command = "altar_hit",
					RunId = RunId,
					ActorId = riftActor.ActorId,
					NetworkId = RiftWire.Identity(riftActor.View.GetZDO()),
					Amount = num
				});
			}
		}
	}
}
