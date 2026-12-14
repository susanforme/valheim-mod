using System;
using System.Collections.Generic;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class PondFrog
{
	internal sealed class Volume : MonoBehaviour
	{
		internal static readonly List<Volume> Active = new List<Volume>();

		private void Awake()
		{
			if (ZNetView.m_forceDisableInit)
			{
				ZSFX[] componentsInChildren = GetComponentsInChildren<ZSFX>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].enabled = false;
				}
			}
		}

		private void OnEnable()
		{
			Active.Add(this);
			Apply();
		}

		private void OnDisable()
		{
			Active.Remove(this);
		}

		internal void Apply()
		{
			ZSFX[] componentsInChildren = GetComponentsInChildren<ZSFX>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].SetVolumeModifier(LandscapeSettings.frogVolume.Value);
			}
		}
	}

	internal const string PrefabName = "mm_pond_frog";

	private const string IconName = "pond_frog";

	internal static void AddVolume(GameObject prefab)
	{
		if (!Settings.Dedicated && prefab.GetComponent<Volume>() == null)
		{
			prefab.AddComponent<Volume>();
		}
	}

	internal static void ApplyVolume()
	{
		foreach (Volume item in Volume.Active)
		{
			if (item != null)
			{
				item.Apply();
			}
		}
	}

	internal static void AddCollider(GameObject prefab)
	{
		if (prefab.GetComponentInChildren<Collider>(includeInactive: true) != null)
		{
			return;
		}
		Bounds bounds = new Bounds(new Vector3(0f, 0.12f, 0f), new Vector3(0.4f, 0.25f, 0.4f));
		bool flag = false;
		SkinnedMeshRenderer[] componentsInChildren = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
		{
			if (skinnedMeshRenderer.sharedMesh == null)
			{
				continue;
			}
			Bounds bounds2 = skinnedMeshRenderer.sharedMesh.bounds;
			for (int j = 0; j < 8; j++)
			{
				Vector3 position = bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
				Vector3 vector = prefab.transform.InverseTransformPoint(skinnedMeshRenderer.transform.TransformPoint(position));
				if (flag)
				{
					bounds.Encapsulate(vector);
					continue;
				}
				bounds = new Bounds(vector, Vector3.zero);
				flag = true;
			}
		}
		BoxCollider boxCollider = prefab.AddComponent<BoxCollider>();
		boxCollider.center = bounds.center;
		boxCollider.size = Vector3.Max(bounds.size, Vector3.one * 0.1f);
	}

	internal static Sprite Icon(GameObject prefab)
	{
		Sprite sprite = LandscapeTools.LoadBundleIcon("pond_frog");
		if (sprite != null || Settings.Dedicated)
		{
			return sprite;
		}
		try
		{
			sprite = RenderManager.Instance.Render(new RenderManager.RenderRequest(prefab)
			{
				Rotation = RenderManager.IsometricRotation,
				UseCache = true
			});
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("Could not render an icon for the frog: " + ex.Message);
		}
		if (sprite == null)
		{
			GameObject gameObject = LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_place_pond_01");
			sprite = ((gameObject != null) ? gameObject.GetComponent<Piece>().m_icon : null);
		}
		return sprite;
	}
}
