namespace ImmersiveTrader.Chains;

internal sealed class SE_ChainBones : SE_Stats
{
	public override void OnDamaged(HitData hit, Character attacker)
	{
		base.OnDamaged(hit, attacker);
		hit.m_damage.m_blunt *= 0.99f;
		hit.m_damage.m_slash *= 0.99f;
		hit.m_damage.m_pierce *= 0.99f;
	}
}
