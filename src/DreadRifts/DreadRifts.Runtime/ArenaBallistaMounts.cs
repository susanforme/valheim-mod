using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaBallistaMounts : MonoBehaviour
{
	internal readonly Vector3[] Points = new Vector3[6];
	internal readonly Quaternion[] Rotations = new Quaternion[6];
	private readonly List<Material> materials = new List<Material>();
	private static readonly float[] angles = new float[6] { -123.75f, -78.75f, -33.75f, 123.75f, 78.75f, 33.75f };
	internal static ArenaBallistaMounts Create(ArenaRuntime arena)
	{
		GameObject gameObject = new GameObject("DreadRifts six ballista platforms");
		gameObject.transform.SetParent(arena.Geometry.Root.transform, worldPositionStays: false);
		ArenaBallistaMounts arenaBallistaMounts = gameObject.AddComponent<ArenaBallistaMounts>();
		for (int i = 0; i < 6; i++)
		{
			float f = angles[i] * ((float)Math.PI / 180f);
			Vector3 vector = new Vector3(Mathf.Sin(f), 0f, 0f - Mathf.Cos(f));
			Vector3 wall = arena.Geometry.GroundOrigin + vector * 29f;
			float y = (from h in Physics.RaycastAll(wall + Vector3.up * 24f, Vector3.down, 23f, -1, QueryTriggerInteraction.Ignore)
				where h.collider.transform.IsChildOf(arena.Geometry.Root.transform) && h.normal.y > 0.7f && h.point.y > wall.y + 7f && h.point.y < wall.y + 15f
				select h.point.y).DefaultIfEmpty(wall.y + 10f).Max();
			Quaternion quaternion = Quaternion.LookRotation(-vector, Vector3.up);
			Vector3 vector2 = new Vector3(wall.x, y, wall.z) - vector * 1.3f;
			arenaBallistaMounts.Points[i] = vector2 + Vector3.up * 0.18f;
			arenaBallistaMounts.Rotations[i] = quaternion;
			GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
			deck.name = "DreadRifts ballista mount " + (i + 1);
			deck.transform.SetParent(gameObject.transform, worldPositionStays: false);
			deck.transform.position = vector2 - Vector3.up * 0.2f;
			deck.transform.rotation = quaternion;
			deck.transform.localScale = new Vector3(3.2f, 0.4f, 3.4f);
			deck.layer = LayerMask.NameToLayer("piece");
			if (!GUIManager.IsHeadless())
			{
				MeshRenderer meshRenderer = arena.Geometry.Root.GetComponentsInChildren<MeshRenderer>().FirstOrDefault((MeshRenderer r) => r != deck.GetComponent<MeshRenderer>() && (bool)r.sharedMaterial && r.sharedMaterial.HasProperty("_MainTex"));
				if ((bool)meshRenderer)
				{
					deck.GetComponent<MeshRenderer>().sharedMaterial = meshRenderer.sharedMaterial;
					continue;
				}
				Material material = new Material(Shader.Find("Standard"))
				{
					color = new Color(0.22f, 0.24f, 0.26f)
				};
				arenaBallistaMounts.materials.Add(material);
				deck.GetComponent<MeshRenderer>().sharedMaterial = material;
			}
		}
		return arenaBallistaMounts;
	}

	private void OnDestroy()
	{
		foreach (Material material in materials)
		{
			if ((bool)material)
			{
				UnityEngine.Object.Destroy(material);
			}
		}
	}
}
