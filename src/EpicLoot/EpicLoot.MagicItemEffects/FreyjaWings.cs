using System;
using System.Collections.Generic;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class FreyjaWings : MonoBehaviour
{
	private struct FeatherDef
	{
		public int Segment;

		public float Along;

		public float Length;

		public float Width;

		public float Lift;

		public float Lead;

		public float Spread;

		public float Fold;

		public float Tuck;
	}

	private struct SegmentPose
	{
		public Quaternion Fold;

		public Quaternion Spread;

		public Quaternion Tuck;
	}

	private class Wing
	{
		public Transform[] Segments;

		public Transform[] Feathers;

		public SkinnedMeshRenderer Renderer;
	}

	private const float WingScale = 0.8f;

	private const float ArmLength = 0.45f;

	private const float ForearmLength = 0.55f;

	private const float HandLength = 0.5f;

	private const float RootSpacing = 0.07f;

	private static readonly Vector3 AnchorOffset = new Vector3(0f, 0.04f, -0.17f);

	private const float UnfurlTime = 0.3f;

	private const float FoldTime = 0.4f;

	private const float TuckTime = 0.12f;

	private const float UntuckTime = 0.3f;

	private const float DiveSweep = 0.5f;

	private const float AirborneHysteresis = 0.12f;

	private const float GlideRate = 0.6f;

	private const float GlideAngle = 6f;

	private const float BeatRate = 2.4f;

	private const float BeatAngle = 26f;

	private const float BeatDecay = 0.5f;

	private const float RisingSpeed = 1.5f;

	private const float JumpImpulse = 4f;

	private const float FlapSoundInterval = 0.35f;

	private const float RemoteStoopCatchUp = 360f;

	private const int Arm = 0;

	private const int Forearm = 1;

	private const int Hand = 2;

	private const int SegmentCount = 3;

	private static readonly int FallingZdoKey = 438569 + ZSyncAnimation.GetHash("falling");

	private static readonly Quaternion[] PoseFrames = new Quaternion[3];

	private static FeatherDef[] _feathers;

	private static SegmentPose[] _segmentPoses;

	private static float[] _segmentLengths;

	private static Mesh _mesh;

	private static Material _material;

	private static bool _assetsFailed;

	private static bool _boneMissingLogged;

	private static GameObject _templateRoot;

	private static Transform _templateAnchor;

	private Player _player;

	private bool _built;

	private bool _failed;

	private bool _visible;

	private Transform _anchor;

	private Transform _spine;

	private Transform _spine2;

	private Transform _neck;

	private Wing _right;

	private Wing _left;

	private bool _airborne;

	private float _airborneFlipTime;

	private float _spread;

	private float _tuck;

	private float _flapPhase;

	private float _flapAngle;

	private float _beat;

	private float _prevVelocityY;

	private float _lastFlapSound;

	private float _appliedSpread = float.NaN;

	private float _appliedTuck = float.NaN;

	private float _appliedFlap = float.NaN;

	private bool IsLocal
	{
		get
		{
			if (_player != null)
			{
				return (object)_player == Player.m_localPlayer;
			}
			return false;
		}
	}

	private void Awake()
	{
		_player = GetComponent<Player>();
	}

	private bool ShouldShow()
	{
		if (_player == null)
		{
			return false;
		}
		if (IsLocal)
		{
			if (Earthshaker.LocalPlayerHasSet)
			{
				return ELConfig.ShowOwnFalconWings?.Value ?? true;
			}
			return false;
		}
		return ((((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null)?.GetBool(Earthshaker.WingsZdoHash) ?? false;
	}

	private void Update()
	{
		bool flag = ShouldShow();
		if (flag && !_built && !_failed)
		{
			Build();
		}
		if (_built && flag != _visible)
		{
			_visible = flag;
			_right.Renderer.enabled = flag;
			_left.Renderer.enabled = flag;
			if (flag)
			{
				_airborne = IsAirborne();
				_spread = (_airborne ? 1f : 0f);
				_tuck = 0f;
				_airborneFlipTime = 0f;
			}
		}
	}

	private void LateUpdate()
	{
		if (_player == null)
		{
			return;
		}
		if (!IsLocal)
		{
			CatchUpRemoteStoop();
		}
		if (!_built || !_visible)
		{
			if (IsLocal && Earthshaker.LocalPlayerHasSet)
			{
				UpdatePose(Time.deltaTime);
			}
			return;
		}
		if (_spine2 == null)
		{
			Teardown();
			return;
		}
		UpdatePose(Time.deltaTime);
		PlaceAnchor();
		if (_right.Renderer.isVisible || _left.Renderer.isVisible)
		{
			ApplyPose();
		}
	}

	private void Teardown()
	{
		if (_anchor != null)
		{
			UnityEngine.Object.Destroy(_anchor.gameObject);
		}
		_anchor = null;
		_right = null;
		_left = null;
		_built = false;
		_visible = false;
	}

	private void CatchUpRemoteStoop()
	{
		ZDO zDO = ((((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null);
		if (zDO != null && !(((Character)_player).m_visual == null) && zDO.GetBool(Earthshaker.DivingZdoHash))
		{
			Transform transform = ((Character)_player).m_visual.transform;
			transform.localRotation = Quaternion.RotateTowards(to: zDO.GetQuaternion(ZDOVars.s_tiltrot, Quaternion.identity), from: transform.localRotation, maxDegreesDelta: 360f * Time.deltaTime);
		}
	}

	private bool IsAirborne()
	{
		ZDO zDO = ((((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null);
		if (zDO != null)
		{
			return zDO.GetInt(FallingZdoKey) != 0;
		}
		return false;
	}

	private bool IsDiving()
	{
		if (IsLocal)
		{
			return Earthshaker.IsDiving(_player);
		}
		return ((((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null)?.GetBool(Earthshaker.DivingZdoHash) ?? false;
	}

	private void UpdatePose(float dt)
	{
		bool flag = IsAirborne();
		if (flag != _airborne)
		{
			_airborneFlipTime += dt;
			if (_airborneFlipTime >= 0.12f)
			{
				_airborne = flag;
				_airborneFlipTime = 0f;
				if (flag)
				{
					PlayFlapSound();
				}
			}
		}
		else
		{
			_airborneFlipTime = 0f;
		}
		bool flag2 = IsDiving();
		float num = ((_airborne | flag2) ? 1f : 0f);
		float num2 = (flag2 ? 0.5f : 0f);
		_spread = Mathf.MoveTowards(_spread, num, dt / ((num > _spread) ? 0.3f : 0.4f));
		_tuck = Mathf.MoveTowards(_tuck, num2, dt / ((num2 > _tuck) ? 0.12f : 0.3f));
		float y = _player.GetVelocity().y;
		if (_spread > 0.5f && !flag2 && y - _prevVelocityY > 4f)
		{
			_beat = 1f;
			_flapPhase = 0.25f;
			PlayFlapSound();
		}
		_prevVelocityY = y;
		_beat = Mathf.MoveTowards(_beat, 0f, dt / 0.5f);
		float t = Mathf.Max(_beat, (y > 1.5f) ? 1f : 0f);
		float num3 = Mathf.Lerp(0.6f, 2.4f, t);
		float num4 = Mathf.Lerp(6f, 26f, t);
		_flapPhase = Mathf.Repeat(_flapPhase + dt * num3, 1f);
		float num5 = Mathf.Clamp01(_tuck / 0.5f);
		_flapAngle = num4 * Mathf.Sin(_flapPhase * UnityEngine.Mathf.PI * 2f) * _spread * (1f - num5);
	}

	private void PlayFlapSound()
	{
		if (IsLocal && !(Time.time - _lastFlapSound < 0.35f))
		{
			_lastFlapSound = Time.time;
			Earthshaker.SpawnNetworkedFx("sfx_fallenvalkyrie_wingflap", (_anchor != null) ? _anchor.position : transform.position, transform.rotation);
		}
	}

	private void PlaceAnchor()
	{
		Transform transform = ((Character)_player).m_visual.transform;
		Vector3 vector = ((_neck != null && _spine != null) ? (_neck.position - _spine.position) : transform.up);
		if (vector.sqrMagnitude < 1E-06f)
		{
			vector = transform.up;
		}
		vector.Normalize();
		Vector3 vector2 = Vector3.ProjectOnPlane(transform.forward, vector);
		if (vector2.sqrMagnitude < 1E-06f)
		{
			vector2 = transform.forward;
		}
		Quaternion quaternion = Quaternion.LookRotation(vector2.normalized, vector);
		_anchor.SetPositionAndRotation(_spine2.position + quaternion * AnchorOffset, quaternion);
	}

	private void ApplyPose()
	{
		float spread = _spread;
		float tuck = _tuck;
		if (spread != _appliedSpread || tuck != _appliedTuck || _flapAngle != _appliedFlap)
		{
			_appliedSpread = spread;
			_appliedTuck = tuck;
			_appliedFlap = _flapAngle;
			Quaternion[] poseFrames = PoseFrames;
			for (int i = 0; i < 3; i++)
			{
				SegmentPose segmentPose = _segmentPoses[i];
				poseFrames[i] = Quaternion.Slerp(Quaternion.Slerp(segmentPose.Fold, segmentPose.Spread, spread), segmentPose.Tuck, tuck);
			}
			Quaternion localRotation = Quaternion.AngleAxis(_flapAngle, Vector3.forward) * poseFrames[0];
			Quaternion localRotation2 = Quaternion.Inverse(poseFrames[0]) * Quaternion.AngleAxis(_flapAngle * 0.4f, Vector3.forward) * poseFrames[1];
			Quaternion localRotation3 = Quaternion.Inverse(poseFrames[1]) * poseFrames[2];
			_right.Segments[0].localRotation = localRotation;
			_left.Segments[0].localRotation = localRotation;
			_right.Segments[1].localRotation = localRotation2;
			_left.Segments[1].localRotation = localRotation2;
			_right.Segments[2].localRotation = localRotation3;
			_left.Segments[2].localRotation = localRotation3;
			for (int j = 0; j < _feathers.Length; j++)
			{
				FeatherDef featherDef = _feathers[j];
				float num = Mathf.Lerp(Mathf.Lerp(featherDef.Fold, featherDef.Spread, spread), featherDef.Tuck, tuck);
				Quaternion localRotation4 = Quaternion.Euler(0f, 0f - num, 0f);
				_right.Feathers[j].localRotation = localRotation4;
				_left.Feathers[j].localRotation = localRotation4;
			}
		}
	}

	private void Build()
	{
		GameObject visual = ((Character)_player).m_visual;
		if (visual == null || !EnsureTemplate())
		{
			_failed = true;
			return;
		}
		Animator animator = ((Character)_player).m_animator;
		_spine = FindBone(visual.transform, "Spine", animator, HumanBodyBones.Spine);
		_spine2 = FindBone(visual.transform, "Spine2", animator, HumanBodyBones.UpperChest) ?? FindBone(visual.transform, null, animator, HumanBodyBones.Chest);
		_neck = FindBone(visual.transform, "Neck", animator, HumanBodyBones.Neck);
		if (_spine2 == null)
		{
			if (!_boneMissingLogged)
			{
				_boneMissingLogged = true;
				EpicLoot.LogWarning("[Earthshaker] no Spine2/UpperChest bone on the player model; the wings are not shown.");
			}
			_failed = true;
			return;
		}
		_anchor = UnityEngine.Object.Instantiate(_templateAnchor.gameObject, visual.transform, worldPositionStays: false).transform;
		_anchor.name = _templateAnchor.name;
		_right = WingFrom(_anchor.Find("RightWing"));
		_left = WingFrom(_anchor.Find("LeftWing"));
		if (_right == null || _left == null)
		{
			UnityEngine.Object.Destroy(_anchor.gameObject);
			_anchor = null;
			_failed = true;
			return;
		}
		SetLayer(_anchor, visual.layer);
		_right.Renderer.enabled = false;
		_left.Renderer.enabled = false;
		_appliedSpread = float.NaN;
		_built = true;
		if (((Humanoid)_player).m_visEquipment != null)
		{
			((Humanoid)_player).m_visEquipment.UpdateLodgroup();
		}
	}

	private static Wing WingFrom(Transform root)
	{
		SkinnedMeshRenderer skinnedMeshRenderer = ((root != null) ? root.GetComponent<SkinnedMeshRenderer>() : null);
		Transform[] array = ((skinnedMeshRenderer != null) ? skinnedMeshRenderer.bones : null);
		if (array == null || array.Length != 3 + _feathers.Length)
		{
			return null;
		}
		Wing wing = new Wing
		{
			Segments = new Transform[3],
			Feathers = new Transform[_feathers.Length],
			Renderer = skinnedMeshRenderer
		};
		Array.Copy(array, 0, wing.Segments, 0, 3);
		Array.Copy(array, 3, wing.Feathers, 0, _feathers.Length);
		return wing;
	}

	internal static void Prewarm()
	{
		EnsureTemplate();
	}

	private static bool EnsureTemplate()
	{
		if (_templateAnchor != null)
		{
			return true;
		}
		if (!EnsureAssets())
		{
			return false;
		}
		if (_templateRoot == null)
		{
			_templateRoot = new GameObject("EL_FalconWingsTemplate");
			_templateRoot.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_templateRoot);
		}
		_templateAnchor = new GameObject("EL_FalconWings").transform;
		_templateAnchor.SetParent(_templateRoot.transform, worldPositionStays: false);
		BuildWing(_templateAnchor, 1f);
		BuildWing(_templateAnchor, -1f);
		return true;
	}

	private static Transform FindBone(Transform visual, string name, Animator animator, HumanBodyBones fallback)
	{
		Transform transform = ((name != null) ? Utils.FindChild(visual, name) : null);
		if (transform == null && animator != null && animator.isHuman)
		{
			transform = animator.GetBoneTransform(fallback);
		}
		return transform;
	}

	private static void SetLayer(Transform t, int layer)
	{
		t.gameObject.layer = layer;
		for (int i = 0; i < t.childCount; i++)
		{
			SetLayer(t.GetChild(i), layer);
		}
	}

	private static void BuildWing(Transform anchor, float side)
	{
		Transform transform = new GameObject((side > 0f) ? "RightWing" : "LeftWing").transform;
		Transform[] array = new Transform[3];
		Transform[] array2 = new Transform[_feathers.Length];
		transform.SetParent(anchor, worldPositionStays: false);
		transform.localPosition = new Vector3(0.07f * side, 0f, 0f);
		transform.localScale = new Vector3(0.8f * side, 0.8f, 0.8f);
		Transform parent = transform;
		float x = 0f;
		for (int i = 0; i < 3; i++)
		{
			Transform transform2 = new GameObject(i switch
			{
				1 => "Forearm",
				0 => "Arm",
				_ => "Hand",
			}).transform;
			transform2.SetParent(parent, worldPositionStays: false);
			transform2.localPosition = new Vector3(x, 0f, 0f);
			array[i] = transform2;
			parent = transform2;
			x = _segmentLengths[i];
		}
		for (int j = 0; j < _feathers.Length; j++)
		{
			FeatherDef featherDef = _feathers[j];
			Transform transform3 = new GameObject("Feather" + j).transform;
			transform3.SetParent(array[featherDef.Segment], worldPositionStays: false);
			transform3.localPosition = new Vector3(featherDef.Along * _segmentLengths[featherDef.Segment], featherDef.Lift, featherDef.Lead);
			array2[j] = transform3;
		}
		Transform[] array3 = new Transform[3 + _feathers.Length];
		array.CopyTo(array3, 0);
		array2.CopyTo(array3, 3);
		SkinnedMeshRenderer skinnedMeshRenderer = transform.gameObject.AddComponent<SkinnedMeshRenderer>();
		skinnedMeshRenderer.sharedMesh = _mesh;
		skinnedMeshRenderer.sharedMaterial = _material;
		skinnedMeshRenderer.bones = array3;
		skinnedMeshRenderer.rootBone = transform;
		skinnedMeshRenderer.quality = SkinQuality.Bone1;
		skinnedMeshRenderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 7f);
		skinnedMeshRenderer.updateWhenOffscreen = false;
	}

	private static bool EnsureAssets()
	{
		if (_mesh != null && _material != null)
		{
			return true;
		}
		if (_assetsFailed)
		{
			return false;
		}
		_feathers = BuildFeatherTable();
		_segmentLengths = new float[3] { 0.45f, 0.55f, 0.5f };
		_segmentPoses = BuildSegmentPoses();
		_material = BuildMaterial();
		if (_material == null)
		{
			_assetsFailed = true;
			EpicLoot.LogWarning("[Earthshaker] no creature shader found for the wings; they are not shown.");
			return false;
		}
		SetTexture(_material, "_MainTex", BuildFeatherTexture());
		_mesh = BuildMesh(_feathers);
		return true;
	}

	private static Quaternion Frame(Vector3 bone, Vector3 trailing)
	{
		Vector3 normalized = bone.normalized;
		Vector3 vector = -Vector3.ProjectOnPlane(trailing, normalized).normalized;
		Vector3 upwards = Vector3.Cross(vector, normalized);
		return Quaternion.LookRotation(vector, upwards);
	}

	private static SegmentPose[] BuildSegmentPoses()
	{
		return new SegmentPose[3]
		{
			new SegmentPose
			{
				Fold = Frame(new Vector3(0.22f, -0.97f, 0f), new Vector3(-1f, 0f, 0f)),
				Spread = Frame(new Vector3(0.82f, 0.52f, -0.22f), new Vector3(0f, -0.55f, -0.85f)),
				Tuck = Frame(new Vector3(0.5f, -0.6f, -0.62f), new Vector3(-1f, 0f, 0f))
			},
			new SegmentPose
			{
				Fold = Frame(new Vector3(-0.12f, 0.99f, -0.02f), new Vector3(-1f, 0f, 0f)),
				Spread = Frame(new Vector3(0.92f, 0.33f, -0.2f), new Vector3(0.05f, -0.5f, -0.85f)),
				Tuck = Frame(new Vector3(0.25f, -0.9f, -0.35f), new Vector3(-1f, 0f, 0f))
			},
			new SegmentPose
			{
				Fold = Frame(new Vector3(0.06f, -1f, 0f), new Vector3(-1f, 0f, 0f)),
				Spread = Frame(new Vector3(0.9f, 0.1f, -0.42f), new Vector3(0.3f, -0.45f, -0.85f)),
				Tuck = Frame(new Vector3(0.1f, -0.9f, -0.42f), new Vector3(-1f, 0f, 0f))
			}
		};
	}

	private static FeatherDef[] BuildFeatherTable()
	{
		List<FeatherDef> list = new List<FeatherDef>();
		Row(2, 9, 0.08f, 0.92f, 0.58f, 0.85f, 0.11f, 0, 12f, 80f, 70f, 84f, 76f, 86f);
		Row(1, 10, 0.04f, 0.96f, 0.52f, 0.48f, 0.13f, 0, -6f, 8f, -72f, -62f, 84f, 78f);
		Row(0, 4, 0.5f, 0.95f, 0.36f, 0.46f, 0.14f, 0, -18f, -6f, 60f, 70f, 55f, 65f);
		Row(1, 8, 0.06f, 0.94f, 0.27f, 0.27f, 0.12f, 1, -4f, 6f, -72f, -64f, 82f, 76f, 0.02f);
		Row(2, 5, 0.06f, 0.6f, 0.3f, 0.3f, 0.1f, 1, 8f, 45f, 76f, 80f, 80f, 80f, 0.02f);
		Row(0, 6, 0.1f, 0.95f, 0.26f, 0.26f, 0.13f, 1, -10f, -10f, 66f, 66f, 58f, 58f, 0.02f);
		Row(1, 7, 0.05f, 0.9f, 0.15f, 0.15f, 0.1f, 2, 0f, 0f, -70f, -70f, 80f, 80f, 0.03f);
		return list.ToArray();
		void Row(int segment, int count, float alongFrom, float alongTo, float lengthFrom, float lengthTo, float width, int layer, float spreadFrom, float spreadTo, float foldFrom, float foldTo, float tuckFrom, float tuckTo, float lead = 0f)
		{
			for (int i = 0; i < count; i++)
			{
				float t = ((count > 1) ? ((float)i / (float)(count - 1)) : 0f);
				list.Add(new FeatherDef
				{
					Segment = segment,
					Along = Mathf.Lerp(alongFrom, alongTo, t),
					Length = Mathf.Lerp(lengthFrom, lengthTo, t),
					Width = width,
					Lift = (float)layer * 0.012f + (float)(i % 3) * 0.002f,
					Lead = lead,
					Spread = Mathf.Lerp(spreadFrom, spreadTo, t),
					Fold = Mathf.Lerp(foldFrom, foldTo, t),
					Tuck = Mathf.Lerp(tuckFrom, tuckTo, t)
				});
			}
		}
	}

	private static Mesh BuildMesh(FeatherDef[] feathers)
	{
		int num = 3 + feathers.Length;
		List<Vector3> list = new List<Vector3>();
		List<Vector3> list2 = new List<Vector3>();
		List<Vector2> list3 = new List<Vector2>();
		List<BoneWeight> list4 = new List<BoneWeight>();
		List<int> list5 = new List<int>();
		for (int i = 0; i < feathers.Length; i++)
		{
			FeatherDef featherDef = feathers[i];
			int boneIndex = 3 + i;
			int count = list.Count;
			for (int j = 0; j < 3; j++)
			{
				float num2 = (float)j * 0.5f;
				float z = (0f - num2) * featherDef.Length;
				float y = -0.05f * featherDef.Length * num2 * num2;
				list.Add(new Vector3((0f - featherDef.Width) * 0.5f, y, z));
				list.Add(new Vector3(featherDef.Width * 0.5f, y, z));
				list3.Add(new Vector2(0f, num2));
				list3.Add(new Vector2(1f, num2));
				list2.Add(Vector3.up);
				list2.Add(Vector3.up);
				list4.Add(new BoneWeight
				{
					boneIndex0 = boneIndex,
					weight0 = 1f
				});
				list4.Add(new BoneWeight
				{
					boneIndex0 = boneIndex,
					weight0 = 1f
				});
			}
			for (int k = 0; k < 2; k++)
			{
				int num3 = count + k * 2;
				list5.Add(num3);
				list5.Add(num3 + 2);
				list5.Add(num3 + 1);
				list5.Add(num3 + 1);
				list5.Add(num3 + 2);
				list5.Add(num3 + 3);
			}
		}
		Matrix4x4[] array = new Matrix4x4[num];
		for (int l = 0; l < num; l++)
		{
			array[l] = Matrix4x4.identity;
		}
		Mesh mesh = new Mesh();
		mesh.name = "EL_FalconWing";
		mesh.SetVertices(list);
		mesh.SetNormals(list2);
		mesh.SetUVs(0, list3);
		mesh.SetTriangles(list5, 0);
		mesh.boneWeights = list4.ToArray();
		mesh.bindposes = array;
		mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 7f);
		return mesh;
	}

	private static Material BuildMaterial()
	{
		Material material = null;
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("FallenValkyrie") : null);
		if (gameObject != null)
		{
			SkinnedMeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material sharedMaterial = componentsInChildren[i].sharedMaterial;
				if (sharedMaterial != null && sharedMaterial.shader != null && sharedMaterial.shader.name == "Custom/Creature")
				{
					material = sharedMaterial;
					break;
				}
			}
		}
		Material material2;
		if (material != null)
		{
			material2 = new Material(material);
		}
		else
		{
			Shader shader = Shader.Find("Custom/Creature");
			if (shader == null)
			{
				return null;
			}
			material2 = new Material(shader);
			material2.EnableKeyword("_ALPHATEST_ON");
		}
		material2.name = "EL_FalconWings";
		SetTexture(material2, "_BumpMap", null);
		SetTexture(material2, "_EmissionMap", null);
		SetTexture(material2, "_MetallicGlossMap", null);
		material2.DisableKeyword("_NORMALMAP");
		material2.DisableKeyword("_EMISSION");
		material2.DisableKeyword("_METALLICGLOSSMAP");
		SetColor(material2, "_Color", Color.white);
		SetColor(material2, "_EmissionColor", Color.black);
		SetFloat(material2, "_Metallic", 0f);
		SetFloat(material2, "_Glossiness", 0.3f);
		SetFloat(material2, "_Cutoff", 0.5f);
		SetFloat(material2, "_Cull", 0f);
		SetFloat(material2, "_TwoSidedNormals", 1f);
		material2.EnableKeyword("_TWOSIDEDNORMALS_ON");
		return material2;
	}

	private static void SetTexture(Material material, string name, Texture texture)
	{
		if (material.HasProperty(name))
		{
			material.SetTexture(name, texture);
		}
	}

	private static void SetColor(Material material, string name, Color color)
	{
		if (material.HasProperty(name))
		{
			material.SetColor(name, color);
		}
	}

	private static void SetFloat(Material material, string name, float value)
	{
		if (material.HasProperty(name))
		{
			material.SetFloat(name, value);
		}
	}

	private static Texture2D BuildFeatherTexture()
	{
		Vector3[] array = new Vector3[3]
		{
			new Vector3(0.42f, -1f, 0.55f),
			new Vector3(0.63f, 1f, 0.7f),
			new Vector3(0.78f, -1f, 0.4f)
		};
		Color a = new Color(0.03f, 0.03f, 0.04f);
		Color b = new Color(0.13f, 0.11f, 0.2f);
		Color a2 = new Color(0.24f, 0.23f, 0.26f);
		Color b2 = new Color(0.12f, 0.11f, 0.14f);
		Color32[] array2 = new Color32[65536];
		for (int i = 0; i < 512; i++)
		{
			float num = ((float)i + 0.5f) / 512f;
			float num2 = Mathf.Clamp01((num - 0.08f) / 0.92f);
			float num3 = 0.46f * Mathf.Sqrt(Mathf.Min(1f, num2 * 4f)) * Mathf.Sqrt(Mathf.Max(0f, 1f - num2 * num2 * num2 * num2));
			float num4 = Mathf.Lerp(0.022f, 0.006f, num);
			for (int j = 0; j < 128; j++)
			{
				float num5 = ((float)j + 0.5f) / 128f - 0.5f;
				float num6 = Mathf.Abs(num5);
				float num7 = ((num5 < 0f) ? (-1f) : 1f);
				float num8 = ((num7 > 0f) ? (num3 * 0.72f) : num3);
				float num9 = num * 150f - num6 * 55f;
				float num10 = 0.5f + 0.5f * Mathf.Sin(num9 * UnityEngine.Mathf.PI * 2f);
				float num11 = num8 * (0.94f + 0.06f * Mathf.Sin(num9 * UnityEngine.Mathf.PI));
				float num12 = ((num < 0.08f) ? 0f : Mathf.Clamp01((num11 - num6) * 128f / 1.5f));
				Vector3[] array3 = array;
				for (int k = 0; k < array3.Length; k++)
				{
					Vector3 vector = array3[k];
					if (num7 == vector.y && num6 > num11 * (1f - vector.z) && Mathf.Abs(num9 - vector.x * 150f) < 0.6f)
					{
						num12 = 0f;
					}
				}
				if (num < 0.2f && Hash(j, i) < (0.2f - num) / 0.12f * 0.8f)
				{
					num12 = 0f;
				}
				float num13 = ((num8 > 0.001f) ? Mathf.Clamp01(num6 / num8) : 0f);
				Color color = Color.Lerp(a, b, Mathf.Pow(num, 1.6f) * (0.55f + 0.45f * num13));
				color *= (0.8f + 0.25f * num10) * (0.95f + 0.1f * Hash(j + 17, i + 31));
				if (num6 < num4)
				{
					color = Color.Lerp(a2, b2, num);
					num12 = ((num < 0.995f) ? 1f : num12);
				}
				color.a = num12;
				array2[i * 128 + j] = color;
			}
		}
		Texture2D texture2D = new Texture2D(128, 512, TextureFormat.RGBA32, mipChain: true);
		texture2D.name = "EL_FalconFeather";
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Trilinear;
		texture2D.anisoLevel = 4;
		texture2D.SetPixels32(array2);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	private static float Hash(int x, int y)
	{
		int num = x * 374761393 + y * 668265263;
		return (float)(uint)(((num ^ (num >>> 13)) * 1274126177) & 0xFFFF) / 65535f;
	}
}
