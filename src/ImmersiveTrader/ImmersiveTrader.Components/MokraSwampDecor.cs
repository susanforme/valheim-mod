using System;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal static class MokraSwampDecor
{
	private const float OnGround = 2f;

	private static readonly string[] Lies = new string[6] { "BonePileSpawner", "Spawner_DraugrPile", "Pickable_MeatPile", "crypt_skeleton_laying", "piece_asksvinskeleton", "piece_groundtorch" };

	internal static readonly Vector3 TorchSpot = new Vector3(2.15f, 0f, 0.35f);

	internal static void Ground(Transform slot, Transform clone, Vector3 fileOrigin)
	{
		MokraGround mokraGround = MokraGround.Of(slot.gameObject);
		mokraGround.Clear();
		mokraGround.Legs(new Vector2(1f - fileOrigin.x, 4f - fileOrigin.z), new Vector2(11f - fileOrigin.x, 16f - fileOrigin.z));
		mokraGround.Heap(new Vector3(-1f, 0f, 2f) - fileOrigin, 3f);
		mokraGround.Heap(new Vector3(13f, 0f, 2f) - fileOrigin, 3f);
		int num = 2;
		int num2 = 0;
		foreach (Transform item in clone)
		{
			if (item.localPosition.y > 2f)
			{
				continue;
			}
			string prefab = (item.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal) ? item.name.Substring("ImmersiveTrader_Board_".Length) : item.name);
			bool flag = false;
			if (prefab.EndsWith("_log", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			float radius;
			if (prefab.Contains("Stub"))
			{
				radius = 1.5f;
				flag = true;
			}
			else if (prefab.StartsWith("SwampTree", StringComparison.OrdinalIgnoreCase))
			{
				radius = 2.5f;
				flag = true;
			}
			else if (prefab.StartsWith("Bush", StringComparison.OrdinalIgnoreCase))
			{
				radius = 1.5f;
			}
			else
			{
				if (!Lies.Any((string l) => prefab.StartsWith(l, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				radius = 1.2f;
			}
			mokraGround.HeapAt(item.position, radius);
			num++;
			if (flag)
			{
				continue;
			}
			Renderer[] array = (from r in item.GetComponentsInChildren<Renderer>()
				where r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)
				select r).ToArray();
			float y = item.position.y;
			if (array.Length != 0)
			{
				Bounds bounds = array[0].bounds;
				foreach (Renderer item2 in array.Skip(1))
				{
					bounds.Encapsulate(item2.bounds);
				}
				y = bounds.min.y;
			}
			item.position += Vector3.up * (MokraGround.Stand(item.position) - y);
			num2++;
		}
		Plugin.Log.LogDebug($"Mokra ground: {num} heap(s) of earth for the stairs and the house's pieces on the ground, {num2} of them set on their heaps.");
	}

	internal static bool ReplacesBoardPlant(string names)
	{
		return names.Split('|').Any((string name) => new string[8] { "Bush", "shrub", "Fir", "Pine", "Beech", "Birch", "Oak", "SwampTree" }.Any((string prefix) => name.Trim().StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
	}

	internal static void BuildHouse(Transform slot, Vector3 fileOrigin)
	{
		Transform root = new GameObject("ImmersiveTrader_MokraSwampScenery").transform;
		root.SetParent(slot, worldPositionStays: false);
		MokraGround ground = MokraGround.Of(slot.gameObject);
		float[] array = new float[4] { 5.4f, 8.4f, 13.6f, 15.2f };
		foreach (float z in array)
		{
			Vine(0.78f, 5.5f, z, 270f, 2.6f);
			Vine(11.22f, 5.8f, z, 90f, 2.3f);
		}
		Vine(0.78f, 7.8f, 8.4f, 270f, 2.1f);
		Vine(11.22f, 7.8f, 13.6f, 90f, 2.2f);
		Vine(3.4f, 5.6f, 16.22f, 0f, 2.8f);
		Vine(8.4f, 6.1f, 16.22f, 0f, 2.4f);
		Vine(0.78f, 1.1f, 16f, 270f, 3.8f);
		Vine(11.22f, 1.1f, 16f, 90f, 3.8f);
		array = new float[4] { 6.5f, 10.2f, 12f, 14.5f };
		foreach (float z2 in array)
		{
			Vine(0.78f, 7.1f, z2, 270f, 2.8f);
			Vine(11.22f, 6.7f, z2, 90f, 3f);
		}
		array = new float[4] { 1.8f, 5.5f, 7f, 10.2f };
		for (int i = 0; i < array.Length; i++)
		{
			Vine(array[i], 7.2f, 16.22f, 0f, 2.6f);
		}
		WaterWood("SwampTree2_log", -4.5f, 10f, 1.6f, new Vector3(12f, 35f, 48f), 4.2f);
		WaterWood("SwampTree1_Stub", -2.5f, 17.5f, 0.65f, new Vector3(0f, 110f, 9f), 1.8f);
		WaterWood("SwampTree1", 15f, 19f, 2.2f, new Vector3(0f, 215f, -11f), 9f);
		WaterWood("SwampTree1", -6.5f, 21f, 1.6f, new Vector3(0f, 60f, 6f), 10f);
		WaterWood("SwampTree2|SwampTree1", 8f, 25f, 1.8f, new Vector3(0f, 160f, -7f), 11f);
		WaterWood("SwampTree1_Stub", 17.5f, 13.5f, 0.8f, new Vector3(0f, 45f, 5f), 2.3f);
		Vector3[] array2 = new Vector3[5]
		{
			new Vector3(-3f, 0f, 15f),
			new Vector3(-4.8f, 0f, 20f),
			new Vector3(13.8f, 0f, 17f),
			new Vector3(11f, 0f, 22f),
			new Vector3(3f, 0f, 21f)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			Vector3 vector = array2[i];
			Vector3 vector2 = root.TransformPoint(vector - fileOrigin);
			ground.HeapAt(vector2, 1.5f);
			vector2.y = MokraGround.Stand(vector2);
			Place("Bush02_en|Bush01", root, root.InverseTransformPoint(vector2), new Vector3(0f, vector.x * 17f, 0f), 1.4f, moss: true);
		}
		BuildWitchProps(root, fileOrigin, ground);
		BuildReeds(root, fileOrigin);
		Plugin.Log.LogDebug("Mokra scenery: dense reeds and attached wall/stilt vines built.");
		void Vine(float x, float y, float z3, float yaw, float height)
		{
			Place("vines", root, new Vector3(x, y, z3) - fileOrigin, new Vector3(0f, yaw, 0f), height);
		}
		void WaterWood(string prefab, float x, float z3, float depth, Vector3 rotation, float height)
		{
			Vector3 vector3 = root.TransformPoint(new Vector3(x, fileOrigin.y, z3) - fileOrigin);
			if (!prefab.EndsWith("_log"))
			{
				ground.HeapAt(vector3, (height >= 5f) ? 2.5f : 1.5f);
			}
			vector3.y = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : vector3.y) - depth;
			Place(prefab, root, root.InverseTransformPoint(vector3), rotation, height);
		}
	}

	internal static void BuildBoard(Transform board)
	{
		Transform transform = new GameObject("ImmersiveTrader_MokraBoardTorch").transform;
		transform.SetParent(board, worldPositionStays: false);
		Vector3 vector = board.TransformPoint(TorchSpot);
		vector.y = MokraGround.Stand(vector);
		Place("piece_groundtorch_green", transform, board.InverseTransformPoint(vector), Vector3.zero, 1.65f);
	}

	private static void BuildReeds(Transform parent, Vector3 origin)
	{
		GameObject gameObject = ClutterSystem.instance?.m_clutter.Select((ClutterSystem.Clutter c) => c.m_prefab).FirstOrDefault((GameObject p) => p != null && p.name == "instanced_vass");
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Mokra reeds: instanced_vass clutter unavailable.");
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, parent, worldPositionStays: false);
		gameObject2.name = "ImmersiveTrader_MokraReeds";
		InstanceRenderer component = gameObject2.GetComponent<InstanceRenderer>();
		if (component == null)
		{
			UnityEngine.Object.Destroy(gameObject2);
			return;
		}
		component.m_lodMaxDistance = 100f;
		int num = 0;
		int num2 = 22;
		for (int num3 = -1; num3 <= 1; num3 += 2)
		{
			for (int num4 = 0; num4 < num2; num4++)
			{
				for (int num5 = 0; num5 < 5; num5++)
				{
					float num6 = (float)((num4 * 7 + num5 * 11) % 13) * 0.035f;
					float x = ((num3 < 0) ? (-1.8f - (float)num5 * 0.52f) : (13.8f + (float)num5 * 0.52f));
					float z = 3f + (float)num4 * 0.7f + num6;
					Vector3 vector = parent.TransformPoint(new Vector3(x, origin.y, z) - origin);
					if (ZoneSystem.instance != null)
					{
						vector.y = Mathf.Max(ZoneSystem.instance.GetGroundHeight(vector), ZoneSystem.instance.m_waterLevel - 0.25f);
					}
					if (MokraGround.Earth(vector, out var height))
					{
						vector.y = Mathf.Max(vector.y, height);
					}
					Quaternion rot = parent.rotation * Quaternion.Euler(0f, (num4 * 53 + num5 * 97 + num3 * 31) % 360, 0f);
					component.AddInstance(vector, rot, 0.85f + (float)((num4 + num5) % 5) * 0.12f);
					num++;
				}
			}
		}
		Collider[] componentsInChildren = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int num7 = 0; num7 < componentsInChildren.Length; num7++)
		{
			componentsInChildren[num7].enabled = false;
		}
		gameObject2.SetActive(value: true);
		Plugin.Log.LogDebug($"Mokra reeds: {num} instances around house.");
	}

	private static void BuildWitchProps(Transform root, Vector3 origin, MokraGround ground)
	{
		Interior("rug_asksvin", 6f, 6.1f, 10f, 10f, 0f);
		Interior("piece_groundtorch_green", 10.5f, 6.08f, 6.6f, 30f, 1.65f);
		Interior("piece_groundtorch_green", 1.6f, 6.08f, 13.6f, 70f, 1.65f);
		Interior("piece_groundtorch_green", 10.5f, 6.08f, 14.7f, 100f, 1.65f);
		Interior("Candle_resin", 3.8f, 7.02f, 15f, 20f, 0.35f);
		Interior("Candle_resin", 4.4f, 7.02f, 15.2f, 60f, 0.28f);
		Interior("Candle_resin", 3.9f, 6.93f, 6.5f, 110f, 0.3f);
		Interior("Candle_resin", 1.4f, 6.1f, 11.8f, 0f, 0.38f);
		Interior("Candle_resin", 10.5f, 6.1f, 10.2f, 40f, 0.32f);
		Interior("Candle_resin", 8.7f, 6.1f, 14.8f, 90f, 0.35f);
		Interior("piece_magetable_ext3", 11.05f, 7.6f, 11.3f, 270f, 1.25f);
		Interior("GuckSack", 0.85f, 7.2f, 10.5f, 270f, 1.1f);
		Interior("GuckSack", 11.15f, 7.2f, 12.5f, 90f, 1.1f);
		Outside("piece_groundtorch_green", 12.8f, 2.7f, 0f, 1.65f);
		Outside("piece_groundtorch_green", 17.2f, 3.1f, 40f, 1.65f);
		Outside("piece_asksvinskeleton", 17.3f, 5.8f, 25f, 1.5f);
		Outside("BonePileSpawner", 10.5f, 2.8f, 70f, 0.9f);
		Outside("BonePileSpawner", 15.3f, 3.9f, 160f, 0.8f);
		Outside("crypt_skeleton_laying", 13.4f, 4.4f, 60f, 0.45f);
		Outside("Pickable_MeatPile", 11.8f, 3.3f, 70f, 0.65f);
		Outside("Pickable_MeatPile", 18.3f, 2.4f, 160f, 0.55f);
		Outside("Spawner_DraugrPile", -3.6f, 7f, 20f, 0.9f);
		Outside("Spawner_DraugrPile", 14.8f, 20f, 120f, 0.8f);
		Outside("Spawner_DraugrPile", 2f, 20f, 210f, 0.75f);
		Vector3[] array = new Vector3[5]
		{
			new Vector3(-3f, 0f, 4f),
			new Vector3(-4f, 0f, 12f),
			new Vector3(14f, 0f, 7f),
			new Vector3(12f, 0f, 22f),
			new Vector3(7f, 0f, 20f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			Outside("BonePileSpawner", vector.x, vector.z, vector.x * 23f, 0.65f);
		}
		Outside("crypt_skeleton_laying", -2f, 15f, 60f, 0.35f);
		Outside("crypt_skeleton_laying", 14f, 4f, 170f, 0.3f);
		Outside("Pickable_MeatPile", -2.5f, 18f, 70f, 0.45f);
		Outside("Pickable_MeatPile", 13f, 9.5f, 160f, 0.4f);
		Interior("Pickable_MeatPile", 1.5f, 6.1f, 14.8f, 50f, 0.35f);
		BuildHouseMist(root, origin);
		void Interior(string prefab, float x, float y, float z, float yaw, float height)
		{
			Place(prefab, root, new Vector3(x, y, z) - origin, new Vector3(0f, yaw, 0f), height);
		}
		void Outside(string prefab, float x, float z, float yaw, float height)
		{
			Vector3 vector2 = root.TransformPoint(new Vector3(x, origin.y, z) - origin);
			ground.HeapAt(vector2, 1.2f);
			vector2.y = MokraGround.Stand(vector2);
			Place(prefab, root, root.InverseTransformPoint(vector2), new Vector3(0f, yaw, 0f), height);
		}
	}

	private static void BuildHouseMist(Transform root, Vector3 origin)
	{
		ParticleSystem particleSystem = (ZNetScene.instance?.GetPrefab("Spawner_DraugrPile") ?? PrefabManager.Instance.GetPrefab("Spawner_DraugrPile"))?.GetComponentsInChildren<ParticleSystem>(includeInactive: true).Where((ParticleSystem p) => p.name.IndexOf("flies", StringComparison.OrdinalIgnoreCase) < 0).OrderByDescending((ParticleSystem p) => p.name.IndexOf("smoke", StringComparison.OrdinalIgnoreCase) >= 0 || p.name.IndexOf("mist", StringComparison.OrdinalIgnoreCase) >= 0)
			.FirstOrDefault();
		if (particleSystem == null)
		{
			Plugin.Log.LogWarning("Mokra house mist: no looping body-pile particle effect found.");
			return;
		}
		Vector3[] array = new Vector3[5]
		{
			new Vector3(3f, 6.2f, 7f),
			new Vector3(9f, 6.2f, 7f),
			new Vector3(3f, 6.2f, 13f),
			new Vector3(9f, 6.2f, 13f),
			new Vector3(6f, 7f, 10f)
		};
		for (int num = 0; num < array.Length; num++)
		{
			Vector3 vector = array[num];
			bool flag = num == array.Length - 1;
			GameObject gameObject = UnityEngine.Object.Instantiate(particleSystem.gameObject, root, worldPositionStays: false);
			gameObject.name = "ImmersiveTrader_MokraHouseMist";
			gameObject.transform.localPosition = vector - origin;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			MonoBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			for (int num2 = 0; num2 < componentsInChildren.Length; num2++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[num2]);
			}
			Collider[] componentsInChildren2 = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int num2 = 0; num2 < componentsInChildren2.Length; num2++)
			{
				componentsInChildren2[num2].enabled = false;
			}
			ParticleSystem component = gameObject.GetComponent<ParticleSystem>();
			component.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = component.main;
			main.loop = true;
			main.startLifetime = 7f;
			main.startSpeed = 0.12f;
			main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
			main.startColor = new Color(0.32f, 0.58f, 0.19f, 0.18f);
			main.maxParticles = (flag ? 3000 : 100);
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			ParticleSystem.EmissionModule emission = component.emission;
			emission.enabled = true;
			emission.rateOverTime = (flag ? 400f : 7f);
			ParticleSystem.ShapeModule shape = component.shape;
			shape.enabled = true;
			shape.shapeType = ((!flag) ? ParticleSystemShapeType.Box : ParticleSystemShapeType.Sphere);
			if (flag)
			{
				shape.radius = 18f;
				shape.radiusThickness = 0.65f;
				shape.scale = Vector3.one;
			}
			else
			{
				shape.scale = new Vector3(5f, 3.6f, 5f);
			}
			gameObject.SetActive(value: true);
			component.Play(withChildren: true);
		}
	}

	private static void Place(string prefabs, Transform parent, Vector3 position, Vector3 rotation, float height, bool moss = false)
	{
		GameObject gameObject = null;
		string[] array = prefabs.Split('|');
		for (int i = 0; i < array.Length; i++)
		{
			if ((gameObject = TraderNoticeBoard.SpawnVisual(array[i], parent)) != null)
			{
				break;
			}
		}
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Mokra scenery prefab unavailable: " + prefabs);
			return;
		}
		gameObject.name = "ImmersiveTrader_MokraDecor_" + prefabs.Split('|')[0];
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = Quaternion.Euler(rotation);
		Renderer[] renderers = (from r in gameObject.GetComponentsInChildren<Renderer>()
			where r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)
			select r).ToArray();
		if (renderers.Length != 0)
		{
			Bounds bounds = BoundsOf();
			if (height > 0f && bounds.size.y > 0.01f)
			{
				gameObject.transform.localScale *= height / bounds.size.y;
			}
			bounds = BoundsOf();
			Vector3 vector = parent.TransformPoint(position);
			gameObject.transform.position += new Vector3(vector.x - bounds.center.x, vector.y - bounds.min.y, vector.z - bounds.center.z);
			if (moss)
			{
				MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
				materialPropertyBlock.SetColor("_Color", new Color(0.48f, 0.57f, 0.35f, 1f));
				Renderer[] array2 = renderers;
				for (int i = 0; i < array2.Length; i++)
				{
					array2[i].SetPropertyBlock(materialPropertyBlock);
				}
			}
		}
		Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		Bounds BoundsOf()
		{
			Bounds bounds2 = renderers[0].bounds;
			foreach (Renderer item in renderers.Skip(1))
			{
				bounds2.Encapsulate(item.bounds);
			}
			return bounds2;
		}
	}
}
