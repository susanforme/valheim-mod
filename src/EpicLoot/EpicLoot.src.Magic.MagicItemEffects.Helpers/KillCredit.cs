using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public sealed class KillCredit
{
	private const float BurstWindow = 0.25f;

	private ZDOID _victim = ZDOID.None;

	private float _time;

	public bool TryClaim(Character target, HitData hit)
	{
		if (!MagicEffectsHelper.IsLethalHit(target, hit))
		{
			return false;
		}
		ZDOID uid = target.m_nview.GetZDO().m_uid;
		if (uid == _victim && Time.time - _time < 0.25f)
		{
			return false;
		}
		_victim = uid;
		_time = Time.time;
		return true;
	}
}
