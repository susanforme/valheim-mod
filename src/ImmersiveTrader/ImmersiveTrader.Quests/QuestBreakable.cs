using System;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestBreakable : MonoBehaviour, IDestructible, Hoverable
{
	internal string Title;

	internal float Health = 60f;

	internal Action Broken;

	private bool done;

	public string GetHoverText()
	{
		return Tr.F("{0}\n<color=orange>Smash it</color>", Title);
	}

	public string GetHoverName()
	{
		return Title;
	}

	public float GetHoverOffset()
	{
		return 1.2f;
	}

	public DestructibleType GetDestructibleType()
	{
		return DestructibleType.Default;
	}

	public void Damage(HitData hit)
	{
		if (!done && hit != null && hit.GetAttacker() is Player)
		{
			Health -= Mathf.Max(hit.GetTotalDamage(), 5f);
			GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab("vfx_SawDust") : null);
			if ((bool)gameObject)
			{
				UnityEngine.Object.Instantiate(gameObject, hit.m_point, Quaternion.identity);
			}
			if (!(Health > 0f))
			{
				done = true;
				Broken?.Invoke();
			}
		}
	}
}
