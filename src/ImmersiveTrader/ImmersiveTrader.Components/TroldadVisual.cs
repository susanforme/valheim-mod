using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TroldadVisual : MonoBehaviour
{
	internal const float Scale = 0.42f;

	private const int Level = 3;

	private const string ModelName = "Visual";

	private Transform? _model;

	private Animator? _animator;

	private bool _hasSpeed;

	private bool _hasGround;

	private Vector3 _last;

	private float _speed;

	private static Material? _twoStars;

	private void Start()
	{
		List<GameObject> list = new List<GameObject>();
		foreach (Transform item in base.transform)
		{
			if (item.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true) != null)
			{
				list.Add(item.gameObject);
			}
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("Troll");
		Transform transform2 = ((prefab != null) ? prefab.transform.Find("Visual") : null);
		if (transform2 == null)
		{
			Plugin.Log.LogWarning("Troldad: the Troll's model was not found, he keeps the plain trader body.");
			return;
		}
		GameObject gameObject = null;
		try
		{
			bool activeSelf = transform2.gameObject.activeSelf;
			transform2.gameObject.SetActive(value: false);
			try
			{
				gameObject = UnityEngine.Object.Instantiate(transform2.gameObject, transform);
			}
			finally
			{
				transform2.gameObject.SetActive(activeSelf);
			}
			gameObject.name = "Visual_Troll";
			gameObject.transform.localPosition = transform2.localPosition * 0.42f;
			gameObject.transform.localRotation = transform2.localRotation;
			gameObject.transform.localScale = transform2.localScale * 0.42f;
			TwoStars(gameObject);
			Component[] componentsInChildren = gameObject.GetComponentsInChildren<Component>(includeInactive: true);
			foreach (Component component in componentsInChildren)
			{
				if (!(component is Transform) && !(component is Animator) && !(component is Renderer) && !(component is MeshFilter) && !(component is LODGroup))
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
			}
			foreach (GameObject item2 in list)
			{
				item2.SetActive(value: false);
			}
			foreach (GameObject item3 in list)
			{
				if (item3.name == "Visual")
				{
					item3.name = "ShellVisual";
				}
			}
			gameObject.name = "Visual";
			gameObject.SetActive(value: true);
			_model = gameObject.transform;
			_animator = gameObject.GetComponentInChildren<Animator>(includeInactive: true);
			if (_animator != null)
			{
				_animator.applyRootMotion = false;
				_animator.fireEvents = false;
				AnimatorControllerParameter[] parameters = _animator.parameters;
				foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
				{
					if (animatorControllerParameter.name == "forward_speed")
					{
						_hasSpeed = true;
					}
					else if (animatorControllerParameter.name == "onGround")
					{
						_hasGround = true;
					}
				}
				if (_hasGround)
				{
					_animator.SetBool("onGround", value: true);
				}
			}
			_last = transform.position;
		}
		catch (Exception arg)
		{
			Plugin.Log.LogWarning($"Troldad: the Troll look failed, he keeps the plain trader body: {arg}");
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			foreach (GameObject item4 in list)
			{
				item4.SetActive(value: true);
			}
		}
	}

	private static void TwoStars(GameObject copy)
	{
		LevelEffects componentInChildren = copy.GetComponentInChildren<LevelEffects>(includeInactive: true);
		if (componentInChildren == null || componentInChildren.m_levelSetups.Count < 2)
		{
			return;
		}
		LevelEffects.LevelSetup levelSetup = componentInChildren.m_levelSetups[1];
		componentInChildren.transform.localScale *= levelSetup.m_scale;
		Renderer mainRender = componentInChildren.m_mainRender;
		if (mainRender != null)
		{
			Material[] sharedMaterials = mainRender.sharedMaterials;
			if (_twoStars == null)
			{
				_twoStars = new Material(sharedMaterials[0]);
				_twoStars.SetFloat("_Hue", levelSetup.m_hue);
				_twoStars.SetFloat("_Saturation", levelSetup.m_saturation);
				_twoStars.SetFloat("_Value", levelSetup.m_value);
				if (levelSetup.m_setEmissiveColor)
				{
					_twoStars.SetColor("_EmissionColor", levelSetup.m_emissiveColor);
				}
			}
			sharedMaterials[0] = _twoStars;
			mainRender.sharedMaterials = sharedMaterials;
		}
		if (componentInChildren.m_baseEnableObject != null)
		{
			componentInChildren.m_baseEnableObject.SetActive(value: false);
		}
		if (levelSetup.m_enableObject != null)
		{
			levelSetup.m_enableObject.SetActive(value: true);
		}
	}

	private void Update()
	{
		if (!(_model == null) && !(_animator == null) && !(Time.deltaTime <= 0f))
		{
			Vector3 vector = transform.position - _last;
			_last = transform.position;
			vector.y = 0f;
			float b = ((vector.magnitude > 1f) ? 0f : (vector.magnitude / Time.deltaTime));
			_speed = Mathf.Lerp(_speed, b, Mathf.Clamp01(Time.deltaTime * 8f));
			if (_hasSpeed)
			{
				_animator.SetFloat("forward_speed", _speed);
			}
			if (_hasGround)
			{
				_animator.SetBool("onGround", value: true);
			}
		}
	}

	internal static void ShapeShell(GameObject shell)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Troll");
		CapsuleCollider capsuleCollider = ((prefab != null) ? prefab.GetComponent<CapsuleCollider>() : null);
		CapsuleCollider component = shell.GetComponent<CapsuleCollider>();
		if (capsuleCollider != null && component != null)
		{
			component.radius = capsuleCollider.radius * 0.42f;
			component.height = capsuleCollider.height * 0.42f;
			component.center = capsuleCollider.center * 0.42f;
			Collider[] componentsInChildren = shell.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren)
			{
				if (collider != component)
				{
					collider.enabled = false;
				}
			}
		}
		else
		{
			Plugin.Log.LogWarning("Troldad: the body shape could not be set, he keeps the plain trader's.");
		}
		if (shell.GetComponent<ZSyncTransform>() == null)
		{
			shell.AddComponent<ZSyncTransform>();
		}
	}
}
