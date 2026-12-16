using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Pack;

public sealed class PackCart : MonoBehaviour, Hoverable, Interactable
{
	public Vector3 Anchor;

	public Vector3 Connected;

	public float Extend;

	public float Threshold;

	public float BaseMass = 50f;

	public float WeightFactor = 0.1f;

	public float Spring = 5000f;

	public float Damping = 1000f;

	public GameObject[] LoadShown;

	public float[] LoadFrom;

	public ZSFX[] WheelSounds;

	public Rigidbody[] Wheels;

	public float MinPitch = 0.9f;

	public float MaxPitch = 1.1f;

	public float MaxPitchSpeed = 7f;

	public float MaxVolume = 0.3f;

	public float MaxVolumeSpeed = 7f;

	public float AudioSpeed = 2f;

	internal static readonly List<PackCart> All = new List<PackCart>();

	private const string IdKey = "td_juki_id";

	private ZNetView nview;

	private Rigidbody body;

	private Rigidbody[] bodies;

	private ConfigurableJoint joint;

	private PackBeast wolf;

	private PackBeast ignored;

	private float massCheck;

	private float loadCheck;

	private static readonly Dictionary<Mesh, Mesh> stretched = new Dictionary<Mesh, Mesh>();

	internal Collider[] Colliders { get; private set; }

	internal long Id
	{
		get
		{
			if (!(nview != null) || !nview.IsValid())
			{
				return 0L;
			}
			return nview.GetZDO().GetLong("td_juki_id", 0L);
		}
	}

	private void Awake()
	{
		nview = GetComponent<ZNetView>();
		if (nview == null || nview.GetZDO() == null)
		{
			enabled = false;
			return;
		}
		body = GetComponent<Rigidbody>();
		bodies = GetComponentsInChildren<Rigidbody>();
		Rigidbody[] array = bodies;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].maxDepenetrationVelocity = 2f;
		}
		Colliders = GetComponentsInChildren<Collider>();
		All.Add(this);
	}

	private void Start()
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		try
		{
			Stretch();
		}
		catch (Exception ex)
		{
			Host.Log.LogError("[juki] the cart's shafts could not be lengthened: " + ex);
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	internal static PackCart Spawn(PackBeast owner)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("TD_Juki_Cart");
		if (prefab == null)
		{
			return null;
		}
		PackCart component = prefab.GetComponent<PackCart>();
		Quaternion quaternion = Quaternion.Euler(0f, owner.transform.eulerAngles.y, 0f);
		Vector3 position = owner.transform.TransformPoint(component.Connected) - quaternion * Vector3.Scale(prefab.transform.localScale, component.Anchor);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, quaternion);
		gameObject.GetComponent<ZNetView>().GetZDO().Set("td_juki_id", owner.Id);
		Host.Log.LogInfo("[juki] cart made for " + owner.name);
		return gameObject.GetComponent<PackCart>();
	}

	internal void Claim()
	{
		if (nview != null && nview.IsValid() && !nview.IsOwner())
		{
			nview.ClaimOwnership();
		}
	}

	internal void Remove()
	{
		if (!(nview == null) && nview.IsValid())
		{
			Detach();
			All.Remove(this);
			nview.ClaimOwnership();
			ZNetScene.instance.Destroy(gameObject);
		}
	}

	private PackBeast Wolf()
	{
		long id = Id;
		if (wolf != null && wolf.Id == id)
		{
			return wolf;
		}
		wolf = null;
		foreach (PackBeast item in PackBeast.All)
		{
			if (item != null && item.Id == id && id != 0L)
			{
				wolf = item;
				break;
			}
		}
		return wolf;
	}

	private void FixedUpdate()
	{
		if (nview == null || !nview.IsValid())
		{
			return;
		}
		PackBeast packBeast = Wolf();
		if (packBeast != null && packBeast != ignored)
		{
			Collider[] colliders = Colliders;
			foreach (Collider collider in colliders)
			{
				Collider[] colliders2 = packBeast.Colliders;
				foreach (Collider collider2 in colliders2)
				{
					if (collider != null && collider2 != null)
					{
						Physics.IgnoreCollision(collider, collider2, ignore: true);
					}
				}
			}
			ignored = packBeast;
		}
		if (!nview.IsOwner() || packBeast == null || !packBeast.View.IsOwner() || packBeast.Body.IsDead())
		{
			Detach();
			return;
		}
		Vector3 vector = packBeast.transform.TransformPoint(Connected);
		if (Vector3.Distance(transform.TransformPoint(Anchor), vector) > 3f)
		{
			Detach();
			Quaternion quaternion = Quaternion.Euler(0f, packBeast.transform.eulerAngles.y, 0f);
			Vector3 vector2 = vector - quaternion * Vector3.Scale(transform.localScale, Anchor);
			Vector3 position = transform.position;
			Quaternion quaternion2 = quaternion * Quaternion.Inverse(transform.rotation);
			Vector3[] array = new Vector3[bodies.Length];
			Quaternion[] array2 = new Quaternion[bodies.Length];
			for (int k = 0; k < bodies.Length; k++)
			{
				array[k] = vector2 + quaternion2 * (bodies[k].position - position);
				array2[k] = quaternion2 * bodies[k].rotation;
			}
			transform.SetPositionAndRotation(vector2, quaternion);
			for (int l = 0; l < bodies.Length; l++)
			{
				bodies[l].transform.SetPositionAndRotation(array[l], array2[l]);
				bodies[l].position = array[l];
				bodies[l].rotation = array2[l];
				bodies[l].linearVelocity = Vector3.zero;
				bodies[l].angularVelocity = Vector3.zero;
			}
			Physics.SyncTransforms();
		}
		if (joint == null)
		{
			Attach(packBeast);
		}
	}

	private void Attach(PackBeast owner)
	{
		joint = gameObject.AddComponent<ConfigurableJoint>();
		joint.autoConfigureConnectedAnchor = false;
		joint.anchor = Anchor;
		joint.connectedAnchor = Connected;
		joint.breakForce = float.PositiveInfinity;
		joint.xMotion = ConfigurableJointMotion.Limited;
		joint.yMotion = ConfigurableJointMotion.Limited;
		joint.zMotion = ConfigurableJointMotion.Locked;
		joint.linearLimit = new SoftJointLimit
		{
			limit = 0.001f
		};
		joint.linearLimitSpring = new SoftJointLimitSpring
		{
			spring = Spring,
			damper = Damping
		};
		joint.connectedBody = owner.GetComponent<Rigidbody>();
		body.WakeUp();
	}

	private void Detach()
	{
		if (!(joint == null))
		{
			UnityEngine.Object.Destroy(joint);
			joint = null;
			body.WakeUp();
		}
	}

	private void Update()
	{
		if (nview == null || !nview.IsValid())
		{
			return;
		}
		Sound(Time.deltaTime);
		PackBeast packBeast = Wolf();
		Inventory inventory = ((packBeast != null && packBeast.Eq != null) ? packBeast.Eq.GetInventory() : null);
		if (inventory == null)
		{
			return;
		}
		massCheck -= Time.deltaTime;
		if (massCheck <= 0f && nview.IsOwner())
		{
			massCheck = 5f;
			float mass = (BaseMass + PackStore.Carried(inventory) * WeightFactor) / (float)bodies.Length;
			Rigidbody[] array = bodies;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].mass = mass;
			}
		}
		loadCheck -= Time.deltaTime;
		if (!(loadCheck <= 0f) || LoadShown == null)
		{
			return;
		}
		loadCheck = 3f;
		float num = inventory.SlotsUsedPercentage();
		for (int j = 0; j < LoadShown.Length; j++)
		{
			if (LoadShown[j] != null)
			{
				LoadShown[j].SetActive(num >= LoadFrom[j]);
			}
		}
	}

	private void Sound(float dt)
	{
		if (Wheels == null || Wheels.Length == 0 || WheelSounds == null)
		{
			return;
		}
		float num = 0f;
		Rigidbody[] wheels = Wheels;
		foreach (Rigidbody rigidbody in wheels)
		{
			if (rigidbody != null)
			{
				num += rigidbody.angularVelocity.magnitude;
			}
		}
		num /= (float)Wheels.Length;
		float target = Mathf.Lerp(MinPitch, MaxPitch, Mathf.Clamp01(num / MaxPitchSpeed));
		float target2 = MaxVolume * Mathf.Clamp01(num / MaxVolumeSpeed);
		ZSFX[] wheelSounds = WheelSounds;
		foreach (ZSFX zSFX in wheelSounds)
		{
			if (!(zSFX == null))
			{
				zSFX.SetVolumeModifier(Mathf.MoveTowards(zSFX.GetVolumeModifier(), target2, AudioSpeed * dt));
				zSFX.SetPitchModifier(Mathf.MoveTowards(zSFX.GetPitchModifier(), target, AudioSpeed * dt));
			}
		}
	}

	public string GetHoverName()
	{
		PackBeast packBeast = Wolf();
		if (!(packBeast != null))
		{
			return "$tool_cart";
		}
		return packBeast.Body.GetHoverName();
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public string GetHoverText()
	{
		if (Wolf() == null)
		{
			return "";
		}
		return Localization.instance.Localize("$tool_cart\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] $piece_container_open");
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || !alt)
		{
			return false;
		}
		PackBeast packBeast = Wolf();
		if (packBeast == null)
		{
			return false;
		}
		packBeast.Open(user);
		return true;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	internal static void Release()
	{
		stretched.Clear();
	}

	private void Stretch()
	{
		Transform transform = base.transform.Find("Vagon");
		if (transform == null)
		{
			Host.Log.LogWarning("[juki] cart: no 'Vagon' child, shafts stay short");
			return;
		}
		MeshFilter[] componentsInChildren = transform.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (!(sharedMesh == null) && !stretched.ContainsValue(sharedMesh))
			{
				if (!stretched.TryGetValue(sharedMesh, out var value) || value == null)
				{
					Matrix4x4 toCart = base.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
					value = Copy(sharedMesh, toCart);
					stretched[sharedMesh] = value;
				}
				meshFilter.sharedMesh = value;
			}
		}
	}

	private Mesh Copy(Mesh source, Matrix4x4 toCart)
	{
		Matrix4x4 inverse = toCart.inverse;
		VertexAttributeDescriptor[] vertexAttributes = source.GetVertexAttributes();
		Mesh mesh = new Mesh
		{
			name = source.name + "_juki"
		};
		mesh.SetVertexBufferParams(source.vertexCount, vertexAttributes);
		int num = 0;
		for (int i = 0; i < source.vertexBufferCount; i++)
		{
			int vertexBufferStride = source.GetVertexBufferStride(i);
			byte[] array = new byte[vertexBufferStride * source.vertexCount];
			using (GraphicsBuffer graphicsBuffer = source.GetVertexBuffer(i))
			{
				graphicsBuffer.GetData(array);
			}
			if (source.GetVertexAttributeStream(VertexAttribute.Position) == i)
			{
				if (source.GetVertexAttributeFormat(VertexAttribute.Position) != VertexAttributeFormat.Float32)
				{
					throw new InvalidOperationException("positions are not 32-bit floats");
				}
				int vertexAttributeOffset = source.GetVertexAttributeOffset(VertexAttribute.Position);
				for (int j = 0; j < source.vertexCount; j++)
				{
					int num2 = j * vertexBufferStride + vertexAttributeOffset;
					Vector3 point = new Vector3(BitConverter.ToSingle(array, num2), BitConverter.ToSingle(array, num2 + 4), BitConverter.ToSingle(array, num2 + 8));
					Vector3 point2 = toCart.MultiplyPoint3x4(point);
					if (!(point2.z <= Threshold))
					{
						point2.z += Extend;
						point = inverse.MultiplyPoint3x4(point2);
						Buffer.BlockCopy(BitConverter.GetBytes(point.x), 0, array, num2, 4);
						Buffer.BlockCopy(BitConverter.GetBytes(point.y), 0, array, num2 + 4, 4);
						Buffer.BlockCopy(BitConverter.GetBytes(point.z), 0, array, num2 + 8, 4);
						num++;
					}
				}
			}
			mesh.SetVertexBufferData(array, 0, 0, array.Length, i);
		}
		using (GraphicsBuffer graphicsBuffer2 = source.GetIndexBuffer())
		{
			byte[] array2 = new byte[graphicsBuffer2.stride * graphicsBuffer2.count];
			graphicsBuffer2.GetData(array2);
			mesh.SetIndexBufferParams(graphicsBuffer2.count, source.indexFormat);
			mesh.SetIndexBufferData(array2, 0, 0, array2.Length);
		}
		mesh.subMeshCount = source.subMeshCount;
		for (int k = 0; k < source.subMeshCount; k++)
		{
			mesh.SetSubMesh(k, source.GetSubMesh(k), MeshUpdateFlags.DontRecalculateBounds);
		}
		Bounds bounds = source.bounds;
		Vector3 vector = inverse.MultiplyVector(new Vector3(0f, 0f, Extend));
		bounds.Encapsulate(bounds.min + vector);
		bounds.Encapsulate(bounds.max + vector);
		mesh.bounds = bounds;
		Host.Log.LogInfo("[juki] cart shafts: " + num + " vertices of " + source.name + " moved forward");
		return mesh;
	}
}
