using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreadRifts.Runtime;

internal sealed class ArenaStartSide : MonoBehaviour
{
	private Material blackout;
	public static ArenaPortals Create(Transform arena, Vector3 groundOrigin)
	{
		Shader shader = Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
		if (!shader)
		{
			throw new InvalidOperationException("⟦dr_error_127⟧");
		}
		int num = LayerMask.NameToLayer("piece");
		if (num < 0)
		{
			throw new InvalidOperationException("⟦dr_error_128⟧");
		}
		GameObject gameObject = new GameObject("DreadRifts Arch Backings");
		gameObject.transform.SetParent(arena, worldPositionStays: false);
		gameObject.transform.position = groundOrigin;
		ArenaStartSide arenaStartSide = gameObject.AddComponent<ArenaStartSide>();
		arenaStartSide.blackout = new Material(shader)
		{
			name = "DreadRifts opaque black arch backing",
			color = Color.black,
			hideFlags = HideFlags.DontSave
		};
		if (arenaStartSide.blackout.HasProperty("_MainTex"))
		{
			arenaStartSide.blackout.SetTexture("_MainTex", Texture2D.whiteTexture);
		}
		for (int i = 0; i < 4; i++)
		{
			float f = (33.75f - (float)i * 22.5f) * ((float)Math.PI / 180f);
			Backing(gameObject.transform, new Vector3(Mathf.Sin(f), 0f, 0f - Mathf.Cos(f)), arenaStartSide.blackout, num, "DreadRifts Start Arch " + (i + 1));
		}
		return ArenaPortals.Create(gameObject.transform, arenaStartSide.blackout, num);
	}

	internal static MeshRenderer Backing(Transform parent, Vector3 outward, Material material, int layer, string name)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
		gameObject.name = name;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = outward * 30.4f + Vector3.up * 3f;
		gameObject.transform.localRotation = Quaternion.LookRotation(outward, Vector3.up);
		gameObject.transform.localScale = new Vector3(7.2f, 10f, 0.8f);
		gameObject.layer = layer;
		gameObject.GetComponent<BoxCollider>().isTrigger = false;
		MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
		component.sharedMaterial = material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.lightProbeUsage = LightProbeUsage.Off;
		component.reflectionProbeUsage = ReflectionProbeUsage.Off;
		return component;
	}

	private void OnDestroy()
	{
		if ((bool)blackout)
		{
			UnityEngine.Object.Destroy(blackout);
		}
	}
}
