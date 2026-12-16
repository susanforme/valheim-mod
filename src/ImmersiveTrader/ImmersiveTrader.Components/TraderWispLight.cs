using System;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderWispLight : MonoBehaviour
{
	private const string DecorationName = "ImmersiveTrader_ActiveWisplight";

	private float _nextAttempt;

	private Transform? _orb;

	private float _phase;

	private void Update()
	{
		if (_orb != null)
		{
			float num = Time.time * 0.85f + _phase;
			_orb.localPosition = new Vector3(0.4f + Mathf.Sin(num) * 0.45f, 1.8f + Mathf.Sin(num * 1.4f) * 0.22f, 0.2f + Mathf.Cos(num * 0.8f) * 0.35f);
		}
		else
		{
			if (Time.time < _nextAttempt)
			{
				return;
			}
			_nextAttempt = Time.time + 2f;
			if (Player.m_localPlayer == null)
			{
				return;
			}
			Transform transform = base.transform.Find("ImmersiveTrader_PlayerVisual");
			if (transform == null || !transform.gameObject.activeInHierarchy)
			{
				return;
			}
			if (transform.Find("ImmersiveTrader_ActiveWisplight") != null)
			{
				_orb = transform.Find("ImmersiveTrader_ActiveWisplight");
				return;
			}
			GameObject gameObject = PrefabManager.Instance.GetPrefab("demister_ball") ?? ZNetScene.instance?.GetPrefab("demister_ball");
			if (!(gameObject == null))
			{
				GameObject gameObject2 = null;
				try
				{
					bool activeSelf = gameObject.activeSelf;
					gameObject.SetActive(value: false);
					try
					{
						gameObject2 = UnityEngine.Object.Instantiate(gameObject, transform);
					}
					finally
					{
						gameObject.SetActive(activeSelf);
					}
					gameObject2.name = "ImmersiveTrader_ActiveWisplight";
					gameObject2.transform.localPosition = new Vector3(0.35f, 1.8f, 0.2f);
					gameObject2.transform.localRotation = Quaternion.identity;
					ZSyncTransform[] componentsInChildren = gameObject2.GetComponentsInChildren<ZSyncTransform>(includeInactive: true);
					for (int i = 0; i < componentsInChildren.Length; i++)
					{
						UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
					}
					ZNetView[] componentsInChildren2 = gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true);
					for (int i = 0; i < componentsInChildren2.Length; i++)
					{
						UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
					}
					gameObject2.SetActive(value: true);
					if (gameObject2.GetComponentInChildren<Demister>(includeInactive: true) == null)
					{
						throw new MissingComponentException(Tr.T("Wisplight effect has no Demister."));
					}
					_orb = gameObject2.transform;
					_phase = UnityEngine.Random.Range(0f, 6.28f);
					Plugin.Log.LogDebug("Mistlands Wisplight active for " + GetComponent<TraderNpc>()?.TraderId + ".");
					return;
				}
				catch (Exception arg)
				{
					Plugin.Log.LogWarning($"Mistlands Wisplight could not be attached: {arg}");
					if (gameObject2 != null)
					{
						UnityEngine.Object.Destroy(gameObject2);
					}
					enabled = false;
					return;
				}
			}
			Plugin.Log.LogWarning("Mistlands Wisplight prefab demister_ball is unavailable.");
			enabled = false;
		}
	}
}
