using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class RoomEnvironment : MonoBehaviour
{
	private EnvZone zone;

	private static readonly FieldInfo triggered = AccessTools.Field(typeof(EnvZone), "s_triggered");

	private static string Thin(string environment, float factor)
	{
		if (factor >= 0.99f || EnvMan.instance == null)
		{
			return environment;
		}
		string text = environment + "_td_fog" + Mathf.RoundToInt(factor * 100f);
		List<EnvSetup> environments = EnvMan.instance.m_environments;
		foreach (EnvSetup item in environments)
		{
			if (item != null && item.m_name == text)
			{
				return text;
			}
		}
		EnvSetup envSetup = null;
		foreach (EnvSetup item2 in environments)
		{
			if (item2 != null && item2.m_name == environment)
			{
				envSetup = item2;
				break;
			}
		}
		if (envSetup == null)
		{
			return environment;
		}
		EnvSetup envSetup2 = envSetup.Clone();
		envSetup2.m_name = text;
		envSetup2.m_fogDensityDay *= factor;
		envSetup2.m_fogDensityNight *= factor;
		envSetup2.m_fogDensityMorning *= factor;
		envSetup2.m_fogDensityEvening *= factor;
		EnvMan.instance.AppendEnvironment(envSetup2);
		return text;
	}

	internal static void Make(Transform root, Vector3 centre, Vector3 size, string environment, bool quiet = false, float fog = 1f)
	{
		environment = Thin(environment, fog);
		GameObject gameObject = new GameObject("Environment");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = centre;
		int num = LayerMask.NameToLayer("character_trigger");
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.isTrigger = true;
		boxCollider.size = size;
		EnvZone envZone = gameObject.AddComponent<EnvZone>();
		envZone.m_environment = environment;
		envZone.m_force = true;
		gameObject.AddComponent<RoomEnvironment>().zone = envZone;
	}

	private void OnDestroy()
	{
		try
		{
			if (triggered != null && triggered.GetValue(null) == zone)
			{
				triggered.SetValue(null, null);
				if (EnvMan.instance != null)
				{
					EnvMan.instance.SetForceEnvironment("");
				}
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung room environment: " + ex.Message);
		}
	}
}
