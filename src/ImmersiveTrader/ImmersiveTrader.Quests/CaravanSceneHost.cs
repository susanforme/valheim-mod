using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class CaravanSceneHost : MonoBehaviour
{
	internal const string PrefabName = "IT_CaravanScene";

	internal const string KeyTorches = "it_cv_torches";

	internal const string KeyFlicker = "it_cv_flk";

	internal const string KeyFog = "it_cv_fog";

	internal static readonly List<CaravanSceneHost> All = new List<CaravanSceneHost>();

	private ZNetView view;

	private readonly List<CaravanTorch> torches = new List<CaravanTorch>();

	private float appliedFog;

	private bool built;

	internal static void Register()
	{
		GameObject gameObject = PrefabManager.Instance.CreateEmptyPrefab("IT_CaravanScene");
		ZNetView component = gameObject.GetComponent<ZNetView>();
		component.m_persistent = false;
		component.m_distant = false;
		gameObject.AddComponent<CaravanSceneHost>();
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
	}

	internal static CaravanSceneHost Near(Vector3 at, float radius)
	{
		foreach (CaravanSceneHost item in All)
		{
			if ((bool)item)
			{
				Vector3 vector = item.transform.position - at;
				vector.y = 0f;
				if (vector.magnitude <= radius)
				{
					return item;
				}
			}
		}
		return null;
	}

	internal static GameObject Create(Vector3 spot, float yaw, List<Vector3> torchSpots)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("IT_CaravanScene") : null);
		if (!gameObject)
		{
			return null;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, spot, Quaternion.Euler(0f, yaw, 0f));
		ZNetView component = gameObject2.GetComponent<ZNetView>();
		ZDO zDO = ((component != null) ? component.GetZDO() : null);
		if (zDO == null)
		{
			return gameObject2;
		}
		CultureInfo inv = CultureInfo.InvariantCulture;
		zDO.Persistent = false;
		zDO.Set("it_cv_torches", string.Join("|", torchSpots.Select((Vector3 p) => p.x.ToString("R", inv) + ";" + p.y.ToString("R", inv) + ";" + p.z.ToString("R", inv))));
		return gameObject2;
	}

	internal void SetEffects(float fog, bool flicker)
	{
		if (!(view == null) && view.IsValid())
		{
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			ZDO zDO = view.GetZDO();
			zDO.Set("it_cv_fog", fog);
			zDO.Set("it_cv_flk", flicker);
		}
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		All.Add(this);
	}

	private void OnDestroy()
	{
		All.Remove(this);
		if (appliedFog > 0f)
		{
			QuestSites.FogOff();
		}
	}

	private IEnumerator Start()
	{
		yield return null;
		if (view == null || !view.IsValid() || (ZNet.instance != null && ZNet.instance.IsDedicated()))
		{
			yield break;
		}
		try
		{
			GameObject gameObject = QuestVisuals.Build("caravanwagon", transform.position);
			gameObject.transform.rotation = transform.rotation;
			gameObject.transform.SetParent(transform, worldPositionStays: true);
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			string[] array = view.GetZDO().GetString("it_cv_torches").Split('|');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(';');
				if (array2.Length == 3 && float.TryParse(array2[0], NumberStyles.Float, invariantCulture, out var result) && float.TryParse(array2[1], NumberStyles.Float, invariantCulture, out var result2) && float.TryParse(array2[2], NumberStyles.Float, invariantCulture, out var result3))
				{
					GameObject gameObject2 = QuestVisuals.Build("misttorch", new Vector3(result, result2, result3));
					gameObject2.transform.SetParent(transform, worldPositionStays: true);
					CaravanTorch component = gameObject2.GetComponent<CaravanTorch>();
					if ((bool)component)
					{
						torches.Add(component);
					}
				}
			}
			built = true;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Caravan scene could not be built here: " + ex);
		}
	}

	private void Update()
	{
		if (!built || view == null || !view.IsValid())
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		bool flickering = zDO.GetBool("it_cv_flk");
		foreach (CaravanTorch torch in torches)
		{
			if ((bool)torch)
			{
				torch.Flickering = flickering;
			}
		}
		Player localPlayer = Player.m_localPlayer;
		float num = 0f;
		if (localPlayer != null)
		{
			Vector3 vector = localPlayer.transform.position - transform.position;
			vector.y = 0f;
			if (vector.magnitude <= 90f)
			{
				num = zDO.GetFloat("it_cv_fog");
			}
		}
		if (!Mathf.Approximately(num, appliedFog))
		{
			if (num > 0f)
			{
				QuestSites.FogLevel(num);
			}
			else
			{
				QuestSites.FogOff();
			}
			appliedFog = num;
		}
	}
}
