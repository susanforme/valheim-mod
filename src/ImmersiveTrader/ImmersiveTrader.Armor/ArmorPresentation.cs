using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Armor;

internal static class ArmorPresentation
{
	internal enum GroundStyle
	{
		Plate,
		Leather,
		Robe,
		Mage
	}

	private static readonly Vector3 Clothing = new Vector3(0.607f, 0.286f, 0.627f);

	private static readonly Vector3 Robe = new Vector3(0.763f, 0.286f, 0.685f);

	private static readonly Vector3 Helmet = new Vector3(0.46f, 0.35f, 0.46f);

	private static readonly Vector3 Boots = new Vector3(0.49f, 0.37f, 0.45f);

	private const float SurfaceClearance = 0.008f;

	private const int IconCanvas = 64;

	private const int IconGutter = 2;

	private const int IconStride = 68;

	private const int IconColumns = 8;

	private static Dictionary<string, Sprite> icons;

	internal static void Apply(GameObject prefab, Transform ground, GroundStyle style)
	{
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
		FitGround(prefab, ground, shared.m_itemType, style);
		component.m_autoPickup = true;
		component.m_autoDestroy = true;
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
		{
			if (icons == null)
			{
				LoadIcons();
			}
			if (icons.TryGetValue(prefab.name, out Sprite value))
			{
				shared.m_icons = new Sprite[1] { value };
			}
		}
	}

	internal static void FitGround(GameObject prefab, Transform ground, ItemDrop.ItemData.ItemType slot, GroundStyle style)
	{
		bool flag = slot == ItemDrop.ItemData.ItemType.Helmet;
		bool flag2 = slot == ItemDrop.ItemData.ItemType.Chest;
		bool flag3 = style == GroundStyle.Robe || style == GroundStyle.Mage;
		Mesh sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
		Rigidbody component = prefab.GetComponent<Rigidbody>();
		float x;
		if (flag)
		{
			x = -38f;
		}
		else
		{
			x = ((style == GroundStyle.Plate) ? 0f : (-90f));
		}
		Vector3 vector;
		if (flag)
		{
			vector = Helmet;
		}
		else if (flag2)
		{
			vector = (flag3 ? Robe : Clothing);
		}
		else
		{
			vector = ((style == GroundStyle.Plate) ? Clothing : Boots);
		}
		Quaternion quaternion = Quaternion.Euler(x, 0f, 0f);
		Bounds bounds = RotatedBounds(sharedMesh, quaternion);
		Vector3 size = bounds.size;
		float num = Mathf.Min(vector.x / size.x, Mathf.Min(vector.y / size.y, vector.z / size.z));
		ground.SetParent(prefab.transform, worldPositionStays: false);
		ground.localRotation = quaternion;
		ground.localScale = Vector3.one * num;
		ground.localPosition = -bounds.center * num;
		ground.gameObject.layer = prefab.layer;
		Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			Transform transform = collider.transform;
			while (transform != prefab.transform && transform.parent != prefab.transform)
			{
				transform = transform.parent;
			}
			if (transform == prefab.transform || !transform.name.StartsWith("attach", StringComparison.Ordinal))
			{
				UnityEngine.Object.DestroyImmediate(collider);
			}
		}
		prefab.AddComponent<BoxCollider>().size = size * num + Vector3.one * 0.016f;
		component.mass = (flag ? 1f : 10f);
		component.linearDamping = (flag ? 0f : 0.1f);
		component.angularDamping = 0.05f;
		component.useGravity = true;
		component.isKinematic = false;
		component.interpolation = RigidbodyInterpolation.None;
		component.constraints = RigidbodyConstraints.None;
		component.collisionDetectionMode = CollisionDetectionMode.Continuous;
		component.ResetCenterOfMass();
		component.ResetInertiaTensor();
	}

	private static Bounds RotatedBounds(Mesh mesh, Quaternion rotation)
	{
		if (mesh.isReadable)
		{
			Vector3[] vertices = mesh.vertices;
			Bounds result = new Bounds(rotation * vertices[0], Vector3.zero);
			for (int i = 1; i < vertices.Length; i++)
			{
				result.Encapsulate(rotation * vertices[i]);
			}
			return result;
		}
		Bounds bounds = mesh.bounds;
		Bounds result2 = new Bounds(rotation * bounds.center, Vector3.zero);
		for (int j = -1; j <= 1; j += 2)
		{
			for (int k = -1; k <= 1; k += 2)
			{
				for (int l = -1; l <= 1; l += 2)
				{
					result2.Encapsulate(rotation * (bounds.center + Vector3.Scale(bounds.extents, new Vector3(j, k, l))));
				}
			}
		}
		return result2;
	}

	private static void LoadIcons()
	{
		icons = new Dictionary<string, Sprite>(StringComparer.Ordinal);
		Assembly assembly = typeof(ArmorPresentation).Assembly;
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
		{
			name = "ImmersiveTrader armor inventory",
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp
		};
		try
		{
			using (Stream stream = assembly.GetManifestResourceStream("ImmersiveTrader.Armor.assets.armor_inventory.png"))
			{
				using MemoryStream memoryStream = new MemoryStream();
				stream.CopyTo(memoryStream);
				if (!texture2D.LoadImage(memoryStream.ToArray(), markNonReadable: true))
				{
					throw new InvalidDataException("Cannot read armor icon atlas.");
				}
			}
			using Stream stream2 = assembly.GetManifestResourceStream("ImmersiveTrader.Armor.assets.armor_inventory.ids");
			using StreamReader streamReader = new StreamReader(stream2);
			int num = 0;
			string text;
			while ((text = streamReader.ReadLine()) != null)
			{
				int num2 = num % 8 * 68 + 2;
				int num3 = texture2D.height - (num / 8 + 1) * 68 + 2;
				Rect rect = new Rect(num2, num3, 64f, 64f);
				Sprite sprite = Sprite.Create(texture2D, rect, Vector2.one * 0.5f, 100f, 0u, SpriteMeshType.FullRect);
				sprite.name = text + "_inventory";
				icons.Add(ArmorIds.Prefab(text), sprite);
				num++;
			}
		}
		catch (Exception ex)
		{
			foreach (Sprite value in icons.Values)
			{
				UnityEngine.Object.Destroy(value);
			}
			icons.Clear();
			UnityEngine.Object.Destroy(texture2D);
			Plugin.Log.LogError("Armor inventory: " + ex);
		}
	}
}
