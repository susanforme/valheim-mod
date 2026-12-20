using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace EpicLoot.LegendarySystem;

public static class SetAura
{
	private class AuraState
	{
		public string SetID = "";

		public readonly List<GameObject> Instances = new List<GameObject>();
	}

	private const string ZdoKey = "el-aura";

	internal static readonly int ZdoHash = "el-aura".GetStableHashCode();

	private static readonly ConditionalWeakTable<Player, AuraState> States = new ConditionalWeakTable<Player, AuraState>();

	private static readonly HashSet<string> MissingLogged = new HashSet<string>();

	public static void Publish(Player player)
	{
		if (SetLooks.PublishFullSet(player, ZdoHash, HasVisuals))
		{
			Refresh(player);
		}
	}

	public static bool HasVisuals(LegendarySetInfo set)
	{
		if (set != null)
		{
			List<string> fullSetFx = set.FullSetFx;
			if ((fullSetFx == null || fullSetFx.Count <= 0) && set.WeaponGlow == null && set.HandGlow == null && set.DrawArrow == null)
			{
				return set.BodyAura != null;
			}
			return true;
		}
		return false;
	}

	public static void Refresh(Player player)
	{
		if (player == null || ((Character)player).m_nview == null)
		{
			return;
		}
		ZDO zDO = ((Character)player).m_nview.GetZDO();
		if (zDO == null)
		{
			return;
		}
		string text = zDO.GetString(ZdoHash);
		AuraState orCreateValue = States.GetOrCreateValue(player);
		if (orCreateValue.SetID == text)
		{
			return;
		}
		foreach (GameObject instance in orCreateValue.Instances)
		{
			if (instance != null)
			{
				Object.Destroy(instance);
			}
		}
		orCreateValue.Instances.Clear();
		orCreateValue.SetID = text;
		if (string.IsNullOrEmpty(text) || !UniqueLegendaryHelper.TryGetLegendarySetInfo(text, out var legendarySetInfo) || legendarySetInfo.FullSetFx == null)
		{
			return;
		}
		foreach (string item in legendarySetInfo.FullSetFx)
		{
			GameObject gameObject = Attach(player, item);
			if (gameObject != null)
			{
				orCreateValue.Instances.Add(gameObject);
			}
		}
	}

	private static GameObject Attach(Player player, string fx)
	{
		string text = fx;
		float num = 1f;
		int num2 = fx.LastIndexOf('@');
		if (num2 > 0 && float.TryParse(fx.Substring(num2 + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			text = fx.Substring(0, num2);
			num = Mathf.Clamp(result, 0.05f, 10f);
		}
		int num3 = text.IndexOf('/');
		string name = ((num3 > 0) ? text.Substring(0, num3) : text);
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		Transform transform = ((gameObject != null && num3 > 0) ? gameObject.transform.Find(text.Substring(num3 + 1)) : null);
		GameObject gameObject2 = ((num3 <= 0) ? gameObject : transform?.gameObject);
		if (gameObject2 == null)
		{
			if (MissingLogged.Add(fx))
			{
				EpicLoot.LogWarning("[SetAura] could not find '" + fx + "'; the set aura shows without it.");
			}
			return null;
		}
		ZNetView.m_forceDisableInit = true;
		GameObject gameObject3;
		try
		{
			gameObject3 = Object.Instantiate(gameObject2, player.GetCenterPoint(), player.transform.rotation, player.transform);
		}
		finally
		{
			ZNetView.m_forceDisableInit = false;
		}
		gameObject3.name = "EL_SetAura_" + fx;
		TimedDestruction[] componentsInChildren = gameObject3.GetComponentsInChildren<TimedDestruction>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.Destroy(componentsInChildren[i]);
		}
		if (!Mathf.Approximately(num, 1f))
		{
			Spread(gameObject3.transform, num);
		}
		return gameObject3;
	}

	private static void Spread(Transform root, float factor)
	{
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform != root)
			{
				transform.localPosition *= factor;
			}
		}
		ParticleSystem[] componentsInChildren2 = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			ParticleSystem.ShapeModule shape = componentsInChildren2[i].shape;
			shape.position *= factor;
			shape.scale *= factor;
			shape.radius *= factor;
		}
	}
}
