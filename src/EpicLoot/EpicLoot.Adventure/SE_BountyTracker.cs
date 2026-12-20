using UnityEngine;

namespace EpicLoot.Adventure;

public class SE_BountyTracker : StatusEffect
{
	private float m_updateTargetTimer = 1f;

	private BountyTether m_tether;

	public override void UpdateStatusEffect(float dt)
	{
		base.UpdateStatusEffect(dt);
		if (m_character != Player.m_localPlayer)
		{
			return;
		}
		m_updateTargetTimer += dt;
		if (m_updateTargetTimer <= 1f)
		{
			return;
		}
		m_updateTargetTimer = 0f;
		Character character = BountyTarget.FindClosestInRange(m_character.transform.position, EpicLoot.GetBountyTrackerRange());
		if (character == null)
		{
			RemoveTether();
			return;
		}
		if (m_tether == null)
		{
			m_tether = BountyTether.Create(m_character);
		}
		if (m_tether != null)
		{
			m_tether.SetTarget(character);
		}
	}

	private void RemoveTether()
	{
		if (m_tether != null)
		{
			Object.Destroy(m_tether.gameObject);
			m_tether = null;
		}
	}

	public override void Stop()
	{
		base.Stop();
		RemoveTether();
	}

	public override void OnDestroy()
	{
		base.OnDestroy();
		RemoveTether();
	}
}
