using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using HypnoCode;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Chains;

internal sealed class TrophyChainVisual : MonoBehaviour
{
	private sealed class Hanging
	{
		internal string Item = string.Empty;

		internal Transform Trophy;

		internal LineRenderer Chain;

		internal Vector3 Anchor;

		internal Vector3 End;

		internal Vector3 Velocity;

		internal Vector3 Belt;

		internal float Length;

		internal float Depth;

		internal bool Started;
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	internal static class PlayerAwakePatch
	{
		private static void Postfix(Player __instance)
		{
			if (__instance.GetComponent<TrophyChainVisual>() == null)
			{
				__instance.gameObject.AddComponent<TrophyChainVisual>();
			}
		}
	}

	private const string Key = "it_trophychains";

	private const float ChainShown = 0.15f;

	private const float ChainWidth = 0.048f;

	private const float Left = 0.215f;

	private const float Up = 0.05f;

	private static readonly float[] Forward = new float[1];

	private const float TorsoRadius = 0.165f;

	private const float ThighRadius = 0.095f;

	private const int Segments = 5;

	private const float Jolt = 2f;

	private const float Damping = 4f;

	private const float Evening = 0.04f;

	private const float LargestChange = 15f;

	private Player player;

	private ZNetView view;

	private VisEquipment visual;

	private SkinnedMeshRenderer? body;

	private Transform? hips;

	private Transform? spine;

	private Transform? upLeg;

	private Transform? leg;

	private readonly Vector3[] anchors = new Vector3[1];

	private readonly Hanging?[] hanging = new Hanging[1];

	private string shown = string.Empty;

	private float nextWrite;

	private float nextFit;

	private ChainFit.Frame frame;

	private Matrix4x4 hipsPose;

	private Vector3 restHips;

	private Vector3 restLeft;

	private Vector3 restUp;

	private Vector3 restForward;

	private float restUnits;

	private bool posed;

	private string fitted = string.Empty;

	private float side;

	private static Material? chainMaterial;

	private static Quaternion? standTurn;

	private void Awake()
	{
		player = GetComponent<Player>();
		view = GetComponent<ZNetView>();
		visual = GetComponent<VisEquipment>();
	}

	private void OnDestroy()
	{
		Clear();
	}

	private void Clear()
	{
		for (int i = 0; i < this.hanging.Length; i++)
		{
			Hanging hanging = this.hanging[i];
			if (hanging != null)
			{
				if (hanging.Trophy != null)
				{
					UnityEngine.Object.Destroy(hanging.Trophy.gameObject);
				}
				if (hanging.Chain != null)
				{
					UnityEngine.Object.Destroy(hanging.Chain.gameObject);
				}
				this.hanging[i] = null;
			}
		}
		shown = string.Empty;
	}

	private void LateUpdate()
	{
		if (player == null || view == null || !view.IsValid())
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		if (view.IsOwner() && Time.time >= nextWrite)
		{
			nextWrite = Time.time + 0.25f;
			if (Keychains.Of(player) != null)
			{
				Keychains.Sweep(player);
				string[] array = Keychains.Worn(player);
				string text = (array.All(string.IsNullOrEmpty) ? string.Empty : string.Join("|", array));
				if (zDO.GetString("it_trophychains", string.Empty) != text)
				{
					zDO.Set("it_trophychains", text);
				}
				ChainBonus.Keep(player, array[0]);
			}
		}
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		string text2 = zDO.GetString("it_trophychains", string.Empty);
		if (player.IsDead())
		{
			text2 = string.Empty;
		}
		if (visual == null || visual.m_bodyModel == null || (visual.m_bodyModel != body && !Bones()))
		{
			return;
		}
		if (text2 != shown)
		{
			Build(text2);
		}
		if (shown.Length == 0)
		{
			return;
		}
		if (posed && Time.time >= nextFit)
		{
			nextFit = Time.time + 1f;
			Fit();
		}
		float num = Mathf.Min(Time.deltaTime, 0.05f);
		if (num <= 0f)
		{
			return;
		}
		for (int i = 0; i < this.hanging.Length; i++)
		{
			Hanging hanging = this.hanging[i];
			if (hanging != null)
			{
				Follow(hanging, hips.TransformPoint(anchors[i]), Time.deltaTime);
			}
		}
		float dt = num / 3f;
		Hanging[] array2;
		for (int j = 0; j < 3; j++)
		{
			array2 = this.hanging;
			foreach (Hanging hanging2 in array2)
			{
				if (hanging2 != null)
				{
					Swing(hanging2, dt);
				}
			}
			array2 = this.hanging;
			foreach (Hanging hanging3 in array2)
			{
				if (hanging3 != null)
				{
					Hold(hanging3);
				}
			}
		}
		array2 = this.hanging;
		foreach (Hanging hanging4 in array2)
		{
			if (hanging4 != null)
			{
				Draw(hanging4, num);
			}
		}
	}

	private bool Bones()
	{
		SkinnedMeshRenderer bodyModel = visual.m_bodyModel;
		Transform[] bones = bodyModel.bones;
		hips = Bone("Hips");
		spine = Bone("Spine");
		upLeg = Bone("LeftUpLeg");
		leg = Bone("LeftLeg");
		Transform transform = Bone("RightUpLeg");
		Transform transform2 = Bone("LeftFoot");
		Transform transform3 = Bone("LeftToeBase");
		if (hips == null || spine == null || upLeg == null || leg == null || transform == null || transform2 == null || transform3 == null)
		{
			return false;
		}
		Mesh sharedMesh = bodyModel.sharedMesh;
		Matrix4x4[] poses = null;
		try
		{
			poses = ((sharedMesh != null) ? sharedMesh.bindposes : null);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Trophy chains: the body's rest pose cannot be read, the hip is taken as it stands now: " + ex.Message);
		}
		for (int i = 0; i < anchors.Length; i++)
		{
			if (poses != null && poses.Length == bones.Length)
			{
				Vector3 vector = Rest(hips);
				Vector3 vector2 = Rest(upLeg);
				Vector3 vector3 = Rest(transform);
				Vector3 normalized = (vector2 - vector3).normalized;
				Vector3 normalized2 = Vector3.ProjectOnPlane(Rest(spine) - vector, normalized).normalized;
				Vector3 vector4 = Vector3.Cross(-normalized, normalized2).normalized;
				if (Vector3.Dot(Rest(transform3) - Rest(transform2), vector4) < 0f)
				{
					vector4 = -vector4;
				}
				restUnits = (vector2 - vector3).magnitude / Mathf.Max(0.01f, Vector3.Distance(upLeg.position, transform.position));
				restHips = vector;
				restLeft = normalized;
				restUp = normalized2;
				restForward = vector4;
				hipsPose = poses[Array.IndexOf(bones, hips)];
				Place(i, 0.215f);
			}
			else
			{
				Transform transform4 = player.transform;
				anchors[i] = hips.InverseTransformPoint(hips.position - transform4.right * 0.215f + transform4.up * 0.05f + transform4.forward * Forward[i]);
			}
		}
		body = bodyModel;
		posed = poses != null && poses.Length == bones.Length;
		if (posed)
		{
			frame = new ChainFit.Frame
			{
				Left = hipsPose.MultiplyVector(restLeft).normalized,
				Up = hipsPose.MultiplyVector(restUp).normalized,
				Forward = hipsPose.MultiplyVector(restForward).normalized,
				Metre = hips.TransformVector(Vector3.right).magnitude
			};
		}
		fitted = string.Empty;
		side = 0f;
		Clear();
		return true;
		Transform? Bone(string name)
		{
			return bones.FirstOrDefault((Transform b) => b != null && b.name == name);
		}
		Vector3 Rest(Transform bone)
		{
			return poses[Array.IndexOf(bones, bone)].inverse.MultiplyPoint3x4(Vector3.zero);
		}
	}

	private void Place(int i, float lateral)
	{
		anchors[i] = hipsPose.MultiplyPoint3x4(restHips + (restLeft * lateral + restUp * 0.05f + restForward * Forward[i]) * restUnits);
	}

	private void Fit()
	{
		try
		{
			List<ChainFit.Part> parts = ChainFit.Parts(visual);
			string text = ChainFit.Signature(parts);
			if (!(text == fitted))
			{
				fitted = text;
				ChainFit.Measure(parts, hips, frame, hipsPose, 0.05f, 0.39f, out var belt, out side);
				for (int i = 0; i < anchors.Length; i++)
				{
					Place(i, Mathf.Max(0.215f, belt + 0.024f));
				}
			}
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Plugin.Log, "chain.fit", "Keychain fit failed: " + ex);
		}
	}

	private void Build(string wanted)
	{
		Clear();
		if (wanted.Length == 0 || ChainMaterial() == null)
		{
			return;
		}
		string[] array = wanted.Split('|');
		for (int i = 0; i < hanging.Length && i < array.Length; i++)
		{
			if (array[i].Length != 0)
			{
				try
				{
					hanging[i] = Make(array[i]);
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("Trophy chain " + array[i] + " could not be drawn: " + ex.Message);
				}
			}
		}
		shown = wanted;
		Plugin.Log.LogInfo("Keychain drawn: " + wanted + (posed ? "" : " (not fitted: the body's rest pose cannot be read)"));
	}

	private static Material? ChainMaterial()
	{
		if (chainMaterial != null)
		{
			return chainMaterial;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("GrapplingPoint") : null);
		LineRenderer lineRenderer = ((gameObject != null) ? gameObject.GetComponent<LineRenderer>() : null);
		if (lineRenderer == null || lineRenderer.sharedMaterial == null)
		{
			return null;
		}
		chainMaterial = new Material(lineRenderer.sharedMaterial)
		{
			name = "IT trophy chain"
		};
		chainMaterial.mainTextureScale = new Vector2(10f, 1f);
		return chainMaterial;
	}

	private Hanging? Make(string name)
	{
		ObjectDB instance = ObjectDB.instance;
		GameObject gameObject = ((instance != null) ? instance.GetItemPrefab(name) : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("attach") : null);
		if (transform == null)
		{
			return null;
		}
		int layer = visual.m_bodyModel.gameObject.layer;
		Transform transform2 = new GameObject("IT trophy " + name).transform;
		Transform transform3 = new GameObject("stand").transform;
		transform3.SetParent(transform2, worldPositionStays: false);
		transform3.localRotation = StandTurn();
		GameObject gameObject2 = UnityEngine.Object.Instantiate(transform.gameObject, transform3, worldPositionStays: false);
		gameObject2.SetActive(value: true);
		gameObject2.transform.localPosition = transform.localPosition;
		gameObject2.transform.localRotation = transform.localRotation * Quaternion.Euler(ItemTurn(gameObject));
		gameObject2.transform.localScale = transform.localScale;
		Collider[] componentsInChildren = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		List<Renderer> list = TrophyChains.Drawn(gameObject2.transform).ToList();
		LODGroup[] componentsInChildren2 = gameObject2.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Renderer[] componentsInChildren3 = gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren3)
		{
			if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
			{
				renderer.enabled = list.Contains(renderer);
			}
		}
		Transform[] componentsInChildren4 = transform2.GetComponentsInChildren<Transform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			componentsInChildren4[i].gameObject.layer = layer;
		}
		float num = 0.12f;
		float depth = num;
		if (TrophyChains.Bounds(transform2, transform3, out var bounds))
		{
			transform3.localPosition -= bounds.center;
			num = bounds.extents.y;
			depth = bounds.extents.z;
		}
		if (gameObject2.GetComponentInChildren<SkullFire>(includeInactive: true) != null)
		{
			transform2.gameObject.AddComponent<ChainFire>().Factor = TrophyChains.FactorOf(name);
		}
		LineRenderer lineRenderer = new GameObject("IT trophy chain line")
		{
			layer = layer
		}.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.positionCount = 6;
		lineRenderer.widthMultiplier = 0.048f;
		lineRenderer.textureMode = LineTextureMode.Tile;
		lineRenderer.alignment = LineAlignment.View;
		lineRenderer.sharedMaterial = ChainMaterial();
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		return new Hanging
		{
			Item = name,
			Trophy = transform2,
			Chain = lineRenderer,
			Length = 0.15f + num,
			Depth = depth
		};
	}

	private static Quaternion StandTurn()
	{
		if (standTurn.HasValue)
		{
			return standTurn.Value;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("itemstand") : null);
		ItemStand itemStand = ((gameObject != null) ? gameObject.GetComponent<ItemStand>() : null);
		if (itemStand == null || itemStand.m_attachOther == null)
		{
			return new Quaternion(0f, 0.7071068f, 0.7071068f, 0f);
		}
		standTurn = Quaternion.Inverse(gameObject.transform.rotation) * itemStand.m_attachOther.rotation;
		return standTurn.Value;
	}

	private static Vector3 ItemTurn(GameObject prefab)
	{
		List<ItemStand.OrientationSettings> list = prefab.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_itemStandOffsets;
		if (list != null)
		{
			foreach (ItemStand.OrientationSettings item in list)
			{
				if ((ItemStand.Orientation.Vertical & item.m_orientations) != 0)
				{
					return item.m_rotation;
				}
			}
		}
		return Vector3.zero;
	}

	private static void Follow(Hanging h, Vector3 anchor, float time)
	{
		if (!h.Started || (anchor - h.Anchor).sqrMagnitude > 2.25f)
		{
			h.Anchor = anchor;
			h.End = anchor + Vector3.down * h.Length;
			h.Velocity = (h.Belt = Vector3.zero);
			h.Started = true;
		}
		else
		{
			Vector3 vector = Vector3.Lerp(h.Belt, (anchor - h.Anchor) / time, 1f - Mathf.Exp((0f - time) / 0.04f));
			Vector3 vector2 = Vector3.ClampMagnitude(vector - h.Belt, 15f);
			h.Velocity -= new Vector3(vector2.x, vector2.y * 2f, vector2.z);
			h.End += anchor - h.Anchor;
			h.Anchor = anchor;
			h.Belt = vector;
		}
	}

	private static void Swing(Hanging h, float dt)
	{
		h.Velocity = (h.Velocity + Physics.gravity * dt) * Mathf.Exp(-4f * dt);
		h.End += h.Velocity * dt;
	}

	private void Hold(Hanging h)
	{
		Vector3 vector = h.End - h.Anchor;
		float magnitude = vector.magnitude;
		if (magnitude > h.Length)
		{
			Vector3 vector2 = vector / magnitude;
			h.End = h.Anchor + vector2 * h.Length;
			float num = Vector3.Dot(h.Velocity, vector2);
			if (num > 0f)
			{
				h.Velocity -= vector2 * num;
			}
		}
		if (h.End.y > h.Anchor.y)
		{
			h.End.y = h.Anchor.y;
			if (h.Velocity.y > 0f)
			{
				h.Velocity.y = 0f;
			}
		}
		Outside(h, hips.position, spine.position, 0.165f);
		Outside(h, upLeg.position, leg.position, 0.095f);
		if (side > 0f)
		{
			Beyond(h);
		}
	}

	private void Beyond(Hanging h)
	{
		Vector3 normalized = hips.TransformDirection(frame.Left).normalized;
		float num = side + h.Depth - Vector3.Dot(h.End - hips.position, normalized);
		if (num > 0f)
		{
			Push(h, normalized * num);
		}
	}

	private static void Push(Hanging h, Vector3 push)
	{
		h.End += push;
		Vector3 normalized = push.normalized;
		float num = Vector3.Dot(h.Velocity, normalized);
		if (num < 0f)
		{
			h.Velocity -= normalized * num;
		}
	}

	private void Outside(Hanging h, Vector3 from, Vector3 to, float radius)
	{
		Vector3 vector = to - from;
		float num = ((vector.sqrMagnitude > 1E-06f) ? Mathf.Clamp01(Vector3.Dot(h.End - from, vector) / vector.sqrMagnitude) : 0f);
		Vector3 vector2 = h.End - (from + vector * num);
		float magnitude = vector2.magnitude;
		float num2 = radius + h.Depth;
		if (!(magnitude >= num2))
		{
			Vector3 vector3 = ((magnitude > 0.0001f) ? (vector2 / magnitude) : (-player.transform.right));
			if (Vector3.Dot(vector3, -player.transform.right) < 0f)
			{
				vector3 = Vector3.Reflect(vector3, player.transform.right);
			}
			Push(h, vector3 * (num2 - magnitude));
		}
	}

	private void Draw(Hanging h, float dt)
	{
		float magnitude = (h.End - h.Anchor).magnitude;
		float num = ((magnitude < h.Length) ? Mathf.Sqrt(0.375f * Mathf.Max(magnitude, 0.02f) * (h.Length - magnitude)) : 0f);
		for (int i = 0; i <= 5; i++)
		{
			float num2 = (float)i / 5f;
			h.Chain.SetPosition(i, Vector3.Lerp(h.Anchor, h.End, num2) + Vector3.down * (num * 4f * num2 * (1f - num2)));
		}
		Vector3 vector = Vector3.ProjectOnPlane(-player.transform.right, Vector3.up);
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
		}
		Quaternion quaternion = Quaternion.LookRotation(vector.normalized, Vector3.up);
		h.Trophy.position = h.End;
		h.Trophy.rotation = ((Quaternion.Angle(h.Trophy.rotation, quaternion) > 90f) ? quaternion : Quaternion.Slerp(h.Trophy.rotation, quaternion, 1f - Mathf.Exp(-8f * dt)));
		bool flag = visual.m_bodyModel.gameObject.activeInHierarchy && visual.m_bodyModel.enabled;
		if (h.Trophy.gameObject.activeSelf != flag)
		{
			h.Trophy.gameObject.SetActive(flag);
			h.Chain.gameObject.SetActive(flag);
		}
	}
}
