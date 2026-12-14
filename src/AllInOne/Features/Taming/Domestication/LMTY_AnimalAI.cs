// Adapted from Meldurson, LetMeTameYou 0.1.1.
namespace AllInOne.Domestication;

internal class LMTY_AnimalAI : MonsterAI
{
	public float m_timeToSafe = 4f;

	public override bool UpdateAI(float dt)
	{
		if (m_afraidOfFire && AvoidFire(dt, null, superAfraid: true))
		{
			return true;
		}
		m_updateTargetTimer -= dt;
		if (m_updateTargetTimer <= 0f)
		{
			m_updateTargetTimer = (Character.IsCharacterInRange(base.transform.position, 32f) ? 2f : 10f);
			Character character = FindEnemy();
			if ((bool)character)
			{
				m_targetCreature = character;
			}
		}
		if ((bool)m_tamable && (bool)m_tamable.m_saddle && m_tamable.m_saddle.UpdateRiding(dt))
		{
			return true;
		}
		if ((bool)m_targetCreature && m_targetCreature.IsDead())
		{
			m_targetCreature = null;
		}
		if ((bool)m_targetCreature)
		{
			bool flag = CanSenseTarget(m_targetCreature);
			SetTargetInfo(m_targetCreature.GetZDOID());
			if (flag)
			{
				SetAlerted(alert: true);
			}
		}
		else
		{
			SetTargetInfo(ZDOID.None);
		}
		if (IsAlerted())
		{
			m_timeSinceSensedTargetCreature += dt;
			if (m_timeSinceSensedTargetCreature > m_timeToSafe)
			{
				m_targetCreature = null;
				SetAlerted(alert: false);
			}
		}
		if ((!IsAlerted() || (m_targetStatic == null && m_targetCreature == null)) && UpdateConsumeItem(m_character as Humanoid, dt))
		{
			return true;
		}
		if ((bool)m_targetCreature)
		{
			Flee(dt, m_targetCreature.transform.position);
			m_targetCreature.OnTargeted(sensed: false, alerted: false);
			return true;
		}
		if ((bool)m_follow)
		{
			Follow(m_follow, dt);
		}
		else
		{
			IdleMovement(dt);
			m_randomMoveUpdateTimer -= dt;
		}
		ChargeStop();
		UpdateRegeneration(dt);
		return true;
	}
}
