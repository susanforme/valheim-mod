using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Corridor
{
	private static Material iron;

	private static Material abyss;

	internal static bool Make(string kind, Transform root, Vector3 position, Quaternion rotation, Vector3 scale, Dictionary<string, string> info)
	{
		switch (kind)
		{
		case "ironwall":
			IronWall(root, position, rotation, scale);
			return true;
		case "grate":
			Grate(root, position, rotation, scale);
			return true;
		case "rain":
			GreenRain.Make(root, position, scale);
			return true;
		case "number":
			WallNumber.Make(root, position, rotation, info);
			return true;
		case "halo":
			Halo.Make(root, position, info);
			return true;
		case "wisps":
			WispSwarm.Make(root, position, info);
			return true;
		case "abyss":
			Abyss(root, position, scale);
			return true;
		case "lava":
			LavaSurface.Make(root, position, scale);
			return true;
		case "kill":
		{
			GameObject gameObject = new GameObject("KillZone");
			gameObject.transform.SetParent(root, worldPositionStays: false);
			gameObject.transform.localPosition = position;
			gameObject.transform.localRotation = rotation;
			gameObject.AddComponent<KillZone>().Half = scale * 0.5f;
			return true;
		}
		case "barrier":
			Scenery.Body("Barrier", root, position, scale, "piece").transform.localRotation = rotation;
			return true;
		default:
			return false;
		}
	}

	private static Material Iron()
	{
		if (iron != null)
		{
			return iron;
		}
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("iron_wall_1x1") : null);
		if (gameObject != null)
		{
			MeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			foreach (MeshRenderer meshRenderer in componentsInChildren)
			{
				if (meshRenderer.sharedMaterial != null && meshRenderer.sharedMaterial.name.ToLowerInvariant().Contains("iron"))
				{
					iron = meshRenderer.sharedMaterial;
					break;
				}
			}
		}
		if (iron == null && gameObject != null)
		{
			MeshRenderer componentInChildren = gameObject.GetComponentInChildren<MeshRenderer>(includeInactive: true);
			if (componentInChildren != null)
			{
				iron = componentInChildren.sharedMaterial;
			}
		}
		if (iron == null)
		{
			Host.Log.LogWarning("IT dung corridor: no iron material found, using dark stone.");
			iron = Dark(Scenery.Stone(), 0.25f);
		}
		return iron;
	}

	private static Material Dark(Material source, float grey)
	{
		if (source == null)
		{
			return null;
		}
		Material material = new Material(source);
		if (material.HasProperty("_Color"))
		{
			material.color = new Color(grey, grey, grey, 1f);
		}
		return material;
	}

	private static GameObject Cube(string name, Transform parent, Vector3 centre, Vector3 size, Material material)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
		gameObject.name = name;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = centre;
		gameObject.transform.localScale = size;
		Collider component = gameObject.GetComponent<Collider>();
		if (component != null)
		{
			UnityEngine.Object.Destroy(component);
		}
		if (material != null)
		{
			gameObject.GetComponent<MeshRenderer>().sharedMaterial = material;
		}
		return gameObject;
	}

	private static void IronWall(Transform root, Vector3 centre, Quaternion rotation, Vector3 size)
	{
		Transform transform = new GameObject("IronWall").transform;
		transform.SetParent(root, worldPositionStays: false);
		transform.localPosition = centre;
		transform.localRotation = rotation;
		int num = Mathf.Max(1, Mathf.CeilToInt(size.x / 2f));
		int num2 = Mathf.Max(1, Mathf.CeilToInt(size.y / 2f));
		float num3 = size.x / (float)num;
		float num4 = size.y / (float)num2;
		Material material = Iron();
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				Cube("Plate", transform, new Vector3((0f - size.x) / 2f + num3 * ((float)i + 0.5f), (0f - size.y) / 2f + num4 * ((float)j + 0.5f), 0f), new Vector3(num3, num4, size.z), material);
			}
		}
		Scenery.Body("IronWallBody", transform, Vector3.zero, size, "piece");
	}

	private static void Grate(Transform root, Vector3 centre, Quaternion rotation, Vector3 size)
	{
		Transform transform = new GameObject("Grate").transform;
		transform.SetParent(root, worldPositionStays: false);
		transform.localPosition = centre;
		transform.localRotation = rotation;
		Material material = Iron();
		int num = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.5f));
		for (int i = 0; i <= num; i++)
		{
			Cube("Bar", transform, new Vector3((0f - size.x) / 2f + size.x * (float)i / (float)num, 0f, 0f), new Vector3(0.11f, size.y, 0.11f), material);
		}
		for (int j = 0; j < 3; j++)
		{
			Cube("Rail", transform, new Vector3(0f, (0f - size.y) / 2f + size.y * ((float)j + 0.5f) / 3f, 0f), new Vector3(size.x, 0.2f, 0.2f), material);
		}
		Cube("Foot", transform, new Vector3(0f, (0f - size.y) / 2f + 0.15f, 0f), new Vector3(size.x, 0.3f, 0.3f), material);
		Scenery.Body("GrateBody", transform, Vector3.zero, size, "piece");
	}

	private static void Abyss(Transform root, Vector3 centre, Vector3 size)
	{
		Transform transform = new GameObject("Abyss").transform;
		transform.SetParent(root, worldPositionStays: false);
		transform.localPosition = centre;
		if (abyss == null)
		{
			abyss = Dark(Scenery.Stone(), 0.42f);
		}
		int num = Mathf.Max(1, Mathf.CeilToInt(size.z / 8f));
		int num2 = Mathf.Max(1, Mathf.CeilToInt(size.y / 8f));
		int num3 = Mathf.Max(1, Mathf.CeilToInt(size.x / 8f));
		float num4 = size.z / (float)num;
		float num5 = size.y / (float)num2;
		float num6 = size.x / (float)num3;
		float[] array = new float[2] { -1f, 1f };
		foreach (float num7 in array)
		{
			for (int j = 0; j < num; j++)
			{
				for (int k = 0; k < num2; k++)
				{
					Cube("Side", transform, new Vector3(num7 * (size.x / 2f + 0.5f), (0f - size.y) / 2f + num5 * ((float)k + 0.5f), (0f - size.z) / 2f + num4 * ((float)j + 0.5f)), new Vector3(1f, num5, num4), abyss);
				}
			}
			Scenery.Body("SideBody", transform, new Vector3(num7 * (size.x / 2f + 0.5f), 0f, 0f), new Vector3(1f, size.y, size.z), "static_solid");
			for (int l = 0; l < num3; l++)
			{
				for (int m = 0; m < num2; m++)
				{
					Cube("End", transform, new Vector3((0f - size.x) / 2f + num6 * ((float)l + 0.5f), (0f - size.y) / 2f + num5 * ((float)m + 0.5f), num7 * (size.z / 2f + 0.5f)), new Vector3(num6, num5, 1f), abyss);
				}
			}
			Scenery.Body("EndBody", transform, new Vector3(0f, 0f, num7 * (size.z / 2f + 0.5f)), new Vector3(size.x, size.y, 1f), "static_solid");
		}
		Cube("Bottom", transform, new Vector3(0f, (0f - size.y) / 2f - 0.5f, 0f), new Vector3(size.x + 2f, 1f, size.z + 2f), abyss);
		Scenery.Body("BottomBody", transform, new Vector3(0f, (0f - size.y) / 2f - 0.5f, 0f), new Vector3(size.x + 2f, 1f, size.z + 2f), "static_solid");
	}

	internal static void Link(Transform root, List<TemplateObject> markers)
	{
		if (markers.Count == 0)
		{
			return;
		}
		TpRoom tpRoom = new GameObject("Teleports").AddComponent<TpRoom>();
		tpRoom.transform.SetParent(root, worldPositionStays: false);
		foreach (TemplateObject marker in markers)
		{
			Dictionary<string, string> d = Info.Parse(marker.Info);
			string text = Info.Str(d, "id");
			if (text.Length != 0)
			{
				Vector3 vector = (marker.Prefab.EndsWith("tp", StringComparison.OrdinalIgnoreCase) ? (marker.Position + marker.Rotation * Vector3.forward * Info.Num(d, "out", 1.3f)) : marker.Position);
				tpRoom.Spots[text] = new KeyValuePair<Vector3, Quaternion>(vector + Vector3.up * 0.3f, marker.Rotation);
			}
		}
		foreach (TemplateObject marker2 in markers)
		{
			if (marker2.Prefab.EndsWith("tp", StringComparison.OrdinalIgnoreCase))
			{
				Dictionary<string, string> d2 = Info.Parse(marker2.Info);
				string text2 = Info.Str(d2, "to");
				if (text2.Length == 0 || !tpRoom.Spots.ContainsKey(text2))
				{
					Host.Log.LogWarning("IT dung corridor: portal " + Info.Str(d2, "id") + " has no target \"" + text2 + "\".");
				}
				else
				{
					GameObject gameObject = new GameObject("Portal_" + Info.Str(d2, "id"));
					gameObject.transform.SetParent(tpRoom.transform, worldPositionStays: false);
					gameObject.transform.localPosition = marker2.Position;
					gameObject.transform.localRotation = marker2.Rotation;
					TpPortal tpPortal = gameObject.AddComponent<TpPortal>();
					tpPortal.Net = tpRoom;
					tpPortal.To = text2;
					Frame(gameObject.transform);
				}
			}
		}
	}

	private static void Frame(Transform portal)
	{
		if (!ExitDoor.ThornGate(portal, 3.2f))
		{
			Material material = Dark(Scenery.Stone(), 0.5f);
			Cube("PostL", portal, new Vector3(-1.45f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.6f), material);
			Cube("PostR", portal, new Vector3(1.45f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.6f), material);
			Cube("Lintel", portal, new Vector3(0f, 3.35f, 0f), new Vector3(3.4f, 0.4f, 0.6f), material);
			ExitDoor.Swirl(portal, 1.25f);
		}
		Light light = new GameObject("PortalLight").AddComponent<Light>();
		light.transform.SetParent(portal, worldPositionStays: false);
		light.transform.localPosition = new Vector3(0f, 1.6f, -0.8f);
		light.type = LightType.Point;
		light.range = 9f;
		light.intensity = 1.3f;
		light.color = new Color(1f, 0.25f, 0.2f);
		light.shadows = LightShadows.None;
	}
}
