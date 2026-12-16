using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class TrapWatch : MonoBehaviour
{
	private float next;

	private Trap trap;

	private ZNetView view;

	private float baseline = -1f;

	internal float Dps;

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.25f;
		if (trap == null)
		{
			Find();
		}
		else if (view == null || !view.IsValid())
		{
			trap = null;
		}
		else
		{
			if (!view.IsOwner())
			{
				return;
			}
			ZDO zDO = view.GetZDO();
			float num = zDO.GetFloat(ZDOVars.s_health, -1f);
			if (num < 0f)
			{
				return;
			}
			if (baseline < 0f || num > baseline)
			{
				baseline = num;
			}
			if (num < baseline - 0.5f)
			{
				zDO.Set(ZDOVars.s_health, baseline);
				if (zDO.GetInt(ZDOVars.s_state) == 1)
				{
					view.InvokeRPC("RPC_RequestStateChange", 0);
				}
			}
		}
	}

	private void Find()
	{
		Trap[] array = Object.FindObjectsOfType<Trap>();
		foreach (Trap trap in array)
		{
			if ((trap.transform.position - transform.position).sqrMagnitude > 6.25f)
			{
				continue;
			}
			ZNetView component = trap.GetComponent<ZNetView>();
			if (component == null || !component.IsValid())
			{
				continue;
			}
			this.trap = trap;
			view = component;
			baseline = -1f;
			Aoe aoe = ((Dps > 0f && trap.m_AOE != null) ? trap.m_AOE.GetComponent<Aoe>() : null);
			if (aoe != null)
			{
				float totalDamage = aoe.m_damage.GetTotalDamage();
				aoe.m_hitInterval = 1f;
				if (totalDamage > 0.01f)
				{
					aoe.m_damage.Modify(Dps / totalDamage);
				}
				Host.Log.LogInfo("IT dung troll trap: " + Dps.ToString("0") + " damage a second (the game's own was " + totalDamage.ToString("0") + " a hit).");
			}
			Use.On(Scenery.Body("Disarm", trap.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.9f, 0.9f, 1.9f), "piece_nonsolid"), "Troll trap", () => (!view.IsValid() || view.GetZDO().GetInt(ZDOVars.s_state) != 1) ? "" : "Disarm the trap", (Humanoid user) =>
			{
				if (view.IsValid() && view.GetZDO().GetInt(ZDOVars.s_state) == 1)
				{
					view.InvokeRPC("RPC_RequestStateChange", 0);
					return true;
				}
				return false;
			});
			break;
		}
	}
}
