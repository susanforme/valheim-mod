using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.Adventure;

public class SE_CustomFinder : SE_Finder
{
	public List<Type> RequiredComponentTypes;

	public List<Type> DisallowedComponentTypes;

	public override void UpdateStatusEffect(float dt)
	{
		base.m_updateBeaconTimer += dt;
		if ((double)base.m_updateBeaconTimer > 1.0)
		{
			base.m_updateBeaconTimer = 0f;
			Beacon beacon = FindClosestBeaconInRange(m_character.transform.position);
			if (beacon != base.m_beacon)
			{
				base.m_beacon = beacon;
				if (base.m_beacon != null)
				{
					base.m_lastDistance = Utils.DistanceXZ(m_character.transform.position, base.m_beacon.transform.position);
					base.m_pingTimer = 0f;
				}
			}
		}
		if (base.m_beacon == null)
		{
			return;
		}
		float num = Utils.DistanceXZ(m_character.transform.position, base.m_beacon.transform.position);
		float num2 = Mathf.Clamp01(num / base.m_beacon.m_range);
		float num3 = Mathf.Lerp(m_closeFrequency, m_distantFrequency, num2);
		base.m_pingTimer += dt;
		if (!(base.m_pingTimer <= num3))
		{
			base.m_pingTimer = 0f;
			if (num2 < 0.2f)
			{
				m_pingEffectNear.Create(m_character.transform.position, m_character.transform.rotation, m_character.transform);
			}
			else if (num2 < 0.6f)
			{
				m_pingEffectMed.Create(m_character.transform.position, m_character.transform.rotation, m_character.transform);
			}
			else
			{
				m_pingEffectFar.Create(m_character.transform.position, m_character.transform.rotation, m_character.transform);
			}
			base.m_lastDistance = num;
		}
	}

	public Beacon FindClosestBeaconInRange(Vector3 point)
	{
		Beacon beacon = null;
		float num = float.MaxValue;
		foreach (Beacon instance in Beacon.m_instances)
		{
			bool flag = true;
			if (RequiredComponentTypes != null)
			{
				flag = false;
				foreach (Type requiredComponentType in RequiredComponentTypes)
				{
					if (instance.GetComponent(requiredComponentType) != null)
					{
						flag = true;
						break;
					}
				}
			}
			if (DisallowedComponentTypes != null)
			{
				foreach (Type disallowedComponentType in DisallowedComponentTypes)
				{
					if (instance.GetComponent(disallowedComponentType) != null)
					{
						flag = false;
						break;
					}
				}
			}
			if (flag)
			{
				float num2 = Vector3.Distance(point, instance.transform.position);
				if (num2 < instance.m_range && (beacon == null || num2 < num))
				{
					beacon = instance;
					num = num2;
				}
			}
		}
		return beacon;
	}
}
