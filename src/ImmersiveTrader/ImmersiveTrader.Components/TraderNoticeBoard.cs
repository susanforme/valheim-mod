using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Components;

public sealed class TraderNoticeBoard : MonoBehaviour, Hoverable, Interactable
{
	private sealed class BoardHeaderRange : MonoBehaviour
	{
		public float Range = 28f;

		private Renderer[]? _renderers;

		private float _next;

		private void Update()
		{
			if (Time.unscaledTime < _next)
			{
				return;
			}
			_next = Time.unscaledTime + 0.3f;
			Camera mainCamera = Utils.GetMainCamera();
			if (mainCamera == null)
			{
				return;
			}
			if (_renderers == null)
			{
				_renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
			}
			bool flag = (mainCamera.transform.position - transform.position).sqrMagnitude < Range * Range;
			Renderer[] renderers = _renderers;
			foreach (Renderer renderer in renderers)
			{
				if (renderer != null)
				{
					renderer.enabled = flag;
				}
			}
		}
	}

	public string TraderId = string.Empty;

	public bool HasCustomSpot;

	public Vector3 CustomOffset;

	public float CustomRotationY;

	private bool _started;

	public bool ExactHeight;

	private Vector3? _chosen;

	private Vector3 _chosenFor;

	private static readonly List<TraderNoticeBoard> Active = new List<TraderNoticeBoard>();

	private static bool _verbose;

	private GameObject? _visual;

	private GameObject? _pad;

	private float _signFront = float.MinValue;

	private const float GroundSearch = 16f;

	private const float DeepWater = 1f;

	private static readonly Vector3[] Footprint = new Vector3[4]
	{
		Vector3.zero,
		new Vector3(-1.75f, 0f, 0f),
		new Vector3(1.75f, 0f, 0f),
		new Vector3(0f, 0f, 1.7f)
	};

	private static bool _loggedTub;

	private static bool _loggedTubParts;

	private const float SheetsFieldWidth = 3.1f;

	private const float SheetsFieldHeight = 1.1f;

	private static readonly (float X, float Y, float Height, float Tilt)[] SheetLayout = new (float, float, float, float)[5]
	{
		(-1.2f, 0.05f, 0.7f, 4f),
		(-0.6f, -0.07f, 0.76f, -3f),
		(0f, 0.06f, 0.82f, 2f),
		(0.6f, -0.08f, 0.72f, -5f),
		(1.2f, 0.04f, 0.7f, 3f)
	};

	private static Mesh? _sheetsMesh;

	private const float SignsBase = 0.13f;

	private const float ThanksSignHeight = 0.28f;

	private const float CreditSignHeight = 0.4f;

	private const float SignGap = 0.03f;

	private const float SheetsFrom = 0.96f;

	private static readonly Dictionary<string, string> BuildingCreators = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["midka"] = "Sheepshank",
		["troldad"] = "Arty",
		["grimvald"] = "Stormwind",
		["rudy_warg"] = "Brueplint",
		["mokra_dzika"] = "Fluffy-n-Dana",
		["encek"] = "Пипкин",
		["hrothgar"] = "Black Viking",
		["ylva_frost"] = "Sheepshank",
		["bjarki_goldtooth"] = "Hakkara",
		["ragnar_turnipson"] = "Sheepshank",
		["cmok"] = "Brueplint",
		["grelka"] = "Bri Games",
		["spalony_zenek"] = "Mint",
		["skjold_cinderborn"] = "Sheepshank"
	};

	private static readonly Dictionary<string, string> CreatorTransliterations = new Dictionary<string, string>(StringComparer.Ordinal) { ["Пипкин"] = "Pipkin" };

	private static readonly (string Credit, string Thanks)[] CreditTexts = new (string, string)[3]
	{
		(Tr.N("This building was created by {0}. It is the author's own work, shared for download on Valheimians."), Tr.N("If not for you, this mod would not exist. Thank you!")),
		(Tr.N("This building is the work and property of {0}, shared for download on Valheimians."), Tr.N("Without you, this mod would not exist. Thank you!")),
		(Tr.N("Built and owned by {0}, who kindly shared this building for download on Valheimians."), Tr.N("This mod would not exist without you. Thank you!"))
	};

	private const string AuthorColour = "FFC233";

	private static readonly Color ThanksColour = new Color(0.65f, 0.88f, 0.48f);

	private float Lowered => NoticeBoardConfig.Lower(TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId)?.Biome ?? string.Empty);

	internal void StandAgain()
	{
		_chosen = null;
		if (_started && _visual != null && !MultiplayerNetwork.IsDedicatedServer)
		{
			Build();
		}
	}

	internal void Relocate(Vector3 localPosition, float rotationY, bool exactHeight = false)
	{
		ExactHeight = exactHeight;
		HasCustomSpot = true;
		CustomOffset = localPosition;
		CustomRotationY = rotationY;
		_chosen = null;
		if (_started && _visual != null && !MultiplayerNetwork.IsDedicatedServer)
		{
			Build();
		}
	}

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
		if (!(TraderId != "mokra_dzika"))
		{
			MokraGround mokraGround = MokraGround.Of(gameObject);
			if (mokraGround.Empty)
			{
				mokraGround.Heap(Vector3.zero, 3f, 2.5f);
				mokraGround.Heap(new Vector3(-2.4f, 0f, -0.6f), 2.5f);
				mokraGround.Heap(new Vector3(2.4f, 0f, -0.6f), 2.5f);
				mokraGround.Heap(new Vector3(0f, 0f, -1.5f), 2.5f);
				mokraGround.Heap(MokraSwampDecor.TorchSpot, 1.2f);
			}
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	private void Start()
	{
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			_started = true;
			StartCoroutine(BuildWhenTerrainSettled());
		}
	}

	private IEnumerator BuildWhenTerrainSettled()
	{
		yield return CampGroundPad.WaitForGround(transform);
		if (PlaceOnGround())
		{
			yield return new WaitForSeconds(1.5f);
		}
		Build();
		StartCoroutine(KeepOnGround());
	}

	private IEnumerator KeepOnGround()
	{
		int pass = 0;
		while (true)
		{
			yield return new WaitForSeconds((pass < 40) ? 3f : 20f);
			if (!(_visual == null) && !(_pad != null) && !(ZoneSystem.instance == null) && !(ZNetScene.instance == null) && !(Player.m_localPlayer == null))
			{
				Vector3 position = transform.position;
				if (!((Player.m_localPlayer.transform.position - position).sqrMagnitude > 6400f) && ZNetScene.instance.IsAreaReady(position))
				{
					float num = position.y - SurfaceBelow(position, position.y + 1f);
					if (!(num <= 0.6f))
					{
						Plugin.Log.LogInfo($"Notice board {TraderId}: the ground under it is gone ({num:0.0} m), it is built again on the ground that is there now.");
						Build();
					}
				}
			}
			pass++;
		}
	}

	internal static TraderNoticeBoard? Standing(string traderId)
	{
		return Active.FirstOrDefault((TraderNoticeBoard b) => b != null && b.TraderId == traderId);
	}

	internal static TraderNoticeBoard? Find(string traderId)
	{
		return Active.FirstOrDefault((TraderNoticeBoard b) => b != null && b._visual != null && b.TraderId == traderId);
	}

	internal static int RebuildAll()
	{
		NoticeBoardConfig.Reload();
		int num = 0;
		_verbose = true;
		try
		{
			foreach (TraderNoticeBoard item in Active.ToList())
			{
				if (item != null)
				{
					item.Build();
					num++;
				}
			}
			return num;
		}
		finally
		{
			_verbose = false;
		}
	}

	private bool PlaceOnGround()
	{
		transform.localPosition = (HasCustomSpot ? CustomOffset : NoticeBoardConfig.Offset);
		transform.localRotation = Quaternion.Euler(0f, HasCustomSpot ? CustomRotationY : NoticeBoardConfig.RotationY, 0f);
		ZoneSystem instance = ZoneSystem.instance;
		Vector3 position = transform.position;
		if (TraderId == "mokra_dzika")
		{
			if (_pad != null)
			{
				UnityEngine.Object.Destroy(_pad);
				_pad = null;
			}
			position.y = MokraGround.Stand(position);
			transform.position = position;
			return true;
		}
		if (instance == null || !CampGroundPad.TryGround(position, out var _))
		{
			return false;
		}
		bool flag = !_chosen.HasValue || (_chosenFor - position).sqrMagnitude > 0.01f;
		if (flag)
		{
			if (TraderId != "mokra_dzika" && TraderId != "encek")
			{
				CampGroundPad.RepairPit(position, 8f);
			}
			Vector3? vector = NearestSpot(position, (TraderId == "encek") ? new Func<Vector3, bool>(FreeGround) : new Func<Vector3, bool>(OpenGround));
			Vector3 vector2 = vector ?? position;
			CampGroundPad.TryGround(vector2, out var height2);
			vector2.y = Mathf.Max(height2, instance.m_waterLevel + 0.4f);
			if (!vector.HasValue)
			{
				Plugin.Log.LogInfo($"Notice board {TraderId}: no place within {16f:0} m, the ground under its planned spot is levelled.");
			}
			else
			{
				Plugin.Log.LogInfo($"Notice board {TraderId}: stands {Vector2.Distance(new Vector2(vector2.x, vector2.z), new Vector2(position.x, position.z)):0.0} m from its planned spot.");
			}
			_chosen = vector2;
			_chosenFor = position;
		}
		transform.position = _chosen.Value;
		if (TraderId == "encek")
		{
			if (_pad != null)
			{
				UnityEngine.Object.Destroy(_pad);
				_pad = null;
			}
			EncekGround.Disc(gameObject, transform.TransformPoint(new Vector3(0f, 0f, 0.8f)), 3.4f, _chosen.Value.y, board: true);
			return true;
		}
		if (!flag && _pad != null)
		{
			return true;
		}
		_pad = CampGroundPad.Level(transform, _pad, transform.TransformPoint(new Vector3(0f, 0f, 0.8f)), _chosen.Value.y, 3.4f, 0f);
		return _pad != null;
	}

	private Vector3? NearestSpot(Vector3 planned, Func<Vector3, bool> good)
	{
		Physics.SyncTransforms();
		if (good(planned))
		{
			return planned;
		}
		for (float num = 1.5f; num <= 16f; num += 1.5f)
		{
			for (int i = 0; i < 16; i++)
			{
				float f = (float)i * MathF.PI * 2f / 16f;
				Vector3 vector = planned + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
				if (good(vector))
				{
					return vector;
				}
			}
		}
		return null;
	}

	private bool OpenGround(Vector3 at)
	{
		Vector3[] footprint = Footprint;
		foreach (Vector3 vector in footprint)
		{
			if (!CampGroundPad.TryGround(at + transform.rotation * vector, out var height) || height < ZoneSystem.instance.m_waterLevel - 1f)
			{
				return false;
			}
		}
		if (!CampGroundPad.TryGround(at, out var height2))
		{
			return false;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
		return !Physics.OverlapBox(new Vector3(at.x, height2 + 2.25f, at.z) + transform.rotation * new Vector3(0f, 0f, 0.7f), new Vector3(1.9f, 2.75f, 1.2f), transform.rotation, mask, QueryTriggerInteraction.Ignore).Any((Collider c) => !c.transform.IsChildOf(transform) && (c.GetComponentInParent<TraderCampBlueprint>() != null || c.GetComponentInParent<WearNTear>() != null));
	}

	private bool FreeGround(Vector3 at)
	{
		float num = float.MaxValue;
		float num2 = float.MinValue;
		foreach (Vector3 item in new Vector3[4]
		{
			Vector3.zero,
			new Vector3(-1.75f, 0f, 0f),
			new Vector3(1.75f, 0f, 0f),
			new Vector3(0f, 0f, 1.7f)
		}.Concat(BoardPlants.Room))
		{
			Vector3 p = at + transform.rotation * item;
			if (!CampGroundPad.TryGround(p, out var height) || height < ZoneSystem.instance.m_waterLevel + 0.4f)
			{
				return false;
			}
			if (SurfaceBelow(new Vector3(p.x, height, p.z), height + 5f, transform) - height > 0.1f)
			{
				return false;
			}
			num = Mathf.Min(num, height);
			num2 = Mathf.Max(num2, height);
		}
		if (num2 - num > 1f)
		{
			return false;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
		return !Physics.OverlapSphere(new Vector3(at.x, num2 + 1.8f, at.z), 1.5f, mask, QueryTriggerInteraction.Ignore).Any((Collider c) => !c.transform.IsChildOf(transform));
	}

	private void Build()
	{
		if (_visual != null)
		{
			UnityEngine.Object.Destroy(_visual);
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId);
		if (traderDefinition == null)
		{
			return;
		}
		PlaceOnGround();
		_visual = new GameObject("ImmersiveTrader_NoticeBoardVisual");
		_visual.transform.SetParent(transform, worldPositionStays: false);
		int num = 0;
		foreach (NoticeBoardConfig.Part item in NoticeBoardConfig.For(traderDefinition.Biome))
		{
			if (MokraSwampDecor.ReplacesBoardPlant(item.Prefab))
			{
				continue;
			}
			GameObject gameObject = null;
			string[] array = item.Prefab.Split('|');
			foreach (string text in array)
			{
				if ((gameObject = SpawnVisual(text.Trim(), _visual.transform, (TraderId == "mokra_dzika" && !text.Trim().StartsWith("wood_pole_log", StringComparison.OrdinalIgnoreCase)) ? ((num & 1) + 1) : 0)) != null)
				{
					break;
				}
			}
			if (gameObject == null)
			{
				Plugin.Log.LogWarning("Notice board (" + traderDefinition.Biome + "): prefab '" + item.Prefab + "' not found - skipped. Use 'it board prefabs <text>'.");
			}
			else
			{
				PlacePart(gameObject, item, traderDefinition.Biome);
				num++;
			}
		}
		if (num == 0)
		{
			Plugin.Log.LogWarning("Notice board for " + TraderId + " (" + traderDefinition.Biome + ") has no parts; check " + NoticeBoardConfig.FilePath + ".");
		}
		_signFront = float.MinValue;
		PinBuildingCredit();
		PinNotes();
		WriteHeader();
		AddInteractionVolume();
		if (TraderId == "mokra_dzika")
		{
			MokraSwampDecor.BuildBoard(_visual.transform);
		}
		StartCoroutine(PlantWhenCampStands(_visual, traderDefinition.Biome));
	}

	private IEnumerator PlantWhenCampStands(GameObject visual, string biome)
	{
		yield return new WaitForSeconds(8f);
		if (visual != null && visual == _visual)
		{
			BoardPlants.Build(transform, visual.transform, TraderId, biome);
		}
	}

	private void PlacePart(GameObject go, NoticeBoardConfig.Part part, string biome)
	{
		Transform transform = go.transform;
		transform.localPosition = Vector3.zero;
		transform.localRotation = Quaternion.Euler(0f, part.RotationY, 0f);
		transform.localScale = Vector3.Scale(transform.localScale, part.Scale);
		if (part.Size != Vector3.zero)
		{
			Matrix4x4 inverse = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
			if (TryBounds(go, inverse, out var bounds))
			{
				Vector3 localScale = transform.localScale;
				for (int i = 0; i < 3; i++)
				{
					if (part.Size[i] > 0f && bounds.size[i] > 0.001f)
					{
						localScale[i] *= part.Size[i] / bounds.size[i];
					}
				}
				transform.localScale = localScale;
			}
		}
		if (!TryBounds(go, base.transform.worldToLocalMatrix, out var bounds2))
		{
			bounds2 = new Bounds(Vector3.zero, Vector3.zero);
		}
		Vector3 position = part.Position;
		if (position.y > 0.001f)
		{
			position.y -= NoticeBoardConfig.Lower(biome);
		}
		float num = position.y;
		if (position.y <= 0.001f && ZoneSystem.instance != null)
		{
			Vector3 p = base.transform.TransformPoint(new Vector3(position.x, 0f, position.z));
			num = ZoneSystem.instance.GetGroundHeight(p) - base.transform.position.y - 0.1f + position.y;
		}
		transform.localPosition += new Vector3(position.x - bounds2.center.x, num - bounds2.min.y, position.z - bounds2.center.z);
		if (_verbose)
		{
			Plugin.Log.LogDebug($"Notice board ({biome}) {part.Prefab}: {bounds2.size.x:0.00} x {bounds2.size.y:0.00} x {bounds2.size.z:0.00} m");
		}
	}

	private static bool TryBounds(GameObject root, Matrix4x4 worldToFrame, out Bounds bounds)
	{
		bounds = default;
		bool flag = false;
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			Bounds bounds2;
			if (renderer is SkinnedMeshRenderer skinnedMeshRenderer && skinnedMeshRenderer.sharedMesh != null)
			{
				bounds2 = skinnedMeshRenderer.sharedMesh.bounds;
			}
			else
			{
				if (!(renderer is MeshRenderer) || !renderer.TryGetComponent<MeshFilter>(out var component) || !(component.sharedMesh != null))
				{
					continue;
				}
				bounds2 = component.sharedMesh.bounds;
			}
			Matrix4x4 matrix4x = worldToFrame * renderer.transform.localToWorldMatrix;
			Vector3 center = bounds2.center;
			Vector3 extents = bounds2.extents;
			for (int j = 0; j < 8; j++)
			{
				Vector3 vector = matrix4x.MultiplyPoint3x4(center + new Vector3(((j & 1) == 0) ? (0f - extents.x) : extents.x, ((j & 2) == 0) ? (0f - extents.y) : extents.y, ((j & 4) == 0) ? (0f - extents.z) : extents.z));
				if (!flag)
				{
					bounds = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					bounds.Encapsulate(vector);
				}
			}
		}
		return flag;
	}

	private float SurfaceBelow(Vector3 world, float fromY)
	{
		return SurfaceBelow(world, fromY, transform);
	}

	internal static float SurfaceBelow(Vector3 world, float fromY, Transform? ignore)
	{
		float num = ((ZoneSystem.instance != null) ? ZoneSystem.instance.GetGroundHeight(world) : world.y);
		int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece", "Default_small");
		foreach (RaycastHit item in from h in Physics.RaycastAll(new Vector3(world.x, Mathf.Max(fromY, num + 0.5f), world.z), Vector3.down, 40f, mask, QueryTriggerInteraction.Ignore)
			orderby h.distance
			select h)
		{
			if ((!(ignore != null) || !item.collider.transform.IsChildOf(ignore)) && !(item.collider.GetComponentInParent<Character>() != null))
			{
				return Mathf.Max(num, item.point.y);
			}
		}
		return num;
	}

	internal static GameObject? SpawnVisual(string prefabName, Transform parent, int damageStage = 0)
	{
		if (prefabName.Equals("piece_xmastree", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		GameObject gameObject = ZNetScene.instance?.GetPrefab(prefabName) ?? PrefabManager.Instance.GetPrefab(prefabName);
		if (gameObject == null)
		{
			return null;
		}
		bool activeSelf = gameObject.activeSelf;
		gameObject.SetActive(value: false);
		GameObject gameObject2;
		try
		{
			gameObject2 = UnityEngine.Object.Instantiate(gameObject, parent);
		}
		finally
		{
			gameObject.SetActive(activeSelf);
		}
		gameObject2.name = "ImmersiveTrader_Board_" + prefabName;
		WearNTear[] componentsInChildren = gameObject2.GetComponentsInChildren<WearNTear>(includeInactive: true);
		foreach (WearNTear wearNTear in componentsInChildren)
		{
			wearNTear.enabled = false;
			if (damageStage == 0)
			{
				continue;
			}
			GameObject gameObject3 = ((damageStage == 1) ? wearNTear.m_worn : wearNTear.m_broken);
			if (gameObject3 == null)
			{
				gameObject3 = wearNTear.m_worn;
			}
			if (gameObject3 == null)
			{
				continue;
			}
			GameObject[] array = new GameObject[3] { wearNTear.m_new, wearNTear.m_worn, wearNTear.m_broken };
			foreach (GameObject gameObject4 in array)
			{
				if (gameObject4 != null && gameObject4 != gameObject3)
				{
					gameObject4.SetActive(value: false);
				}
			}
			gameObject3.SetActive(value: true);
		}
		Fireplace[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Fireplace>(includeInactive: true);
		foreach (Fireplace fireplace in componentsInChildren2)
		{
			if (fireplace.m_enabledObject != null)
			{
				fireplace.m_enabledObject.SetActive(value: true);
			}
			if (fireplace.m_enabledObjectHigh != null)
			{
				fireplace.m_enabledObjectHigh.SetActive(value: true);
			}
			if (fireplace.m_enabledObjectLow != null)
			{
				fireplace.m_enabledObjectLow.SetActive(value: false);
			}
			if (fireplace.m_emptyObject != null)
			{
				fireplace.m_emptyObject.SetActive(value: false);
			}
			if (fireplace.m_halfObject != null)
			{
				fireplace.m_halfObject.SetActive(value: false);
			}
			if (fireplace.m_fullObject != null)
			{
				fireplace.m_fullObject.SetActive(value: true);
			}
			if (prefabName.IndexOf("bathtub", StringComparison.OrdinalIgnoreCase) >= 0 && !_loggedTub)
			{
				_loggedTub = true;
				Plugin.Log.LogDebug("Hot tub copy: enabled=" + fireplace.m_enabledObject?.name + ", high=" + fireplace.m_enabledObjectHigh?.name + ", low=" + fireplace.m_enabledObjectLow?.name + ", full=" + fireplace.m_fullObject?.name + ", half=" + fireplace.m_halfObject?.name + ", empty=" + fireplace.m_emptyObject?.name);
			}
		}
		if (prefabName.IndexOf("bathtub", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			if (!_loggedTubParts)
			{
				_loggedTubParts = true;
				Plugin.Log.LogDebug("Hot tub scripts: " + string.Join(", ", (from b in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true)
					where b != null
					select b.GetType().Name + "@" + b.name).Distinct()));
				Plugin.Log.LogDebug("Hot tub parts: " + string.Join(", ", from transform in gameObject2.GetComponentsInChildren<Transform>(includeInactive: true)
					select transform.name + (transform.gameObject.activeSelf ? "" : "(off)")));
			}
			string[] source = new string[8] { "enabled", "water", "steam", "fire", "full", "heat", "bubbles", "smoke" };
			string[] source2 = new string[3] { "disabled", "empty", "cold" };
			Transform[] componentsInChildren3 = gameObject2.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform t in componentsInChildren3)
			{
				if (!(t == gameObject2.transform))
				{
					if (source.Any((string w) => t.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
					{
						t.gameObject.SetActive(value: true);
					}
					else if (source2.Any((string w) => t.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
					{
						t.gameObject.SetActive(value: false);
					}
				}
			}
		}
		List<(GameObject, Transform, string)> seats = TraderSeatMarker.Capture(gameObject2);
		HashSet<Renderer> hashSet = new HashSet<Renderer>();
		MeshRenderer[] componentsInChildren4 = gameObject2.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		foreach (MeshRenderer meshRenderer in componentsInChildren4)
		{
			if (meshRenderer.GetComponent<Chair>() != null || meshRenderer.GetComponent<Switch>() != null || meshRenderer.GetComponent<Joint>() != null)
			{
				hashSet.Add(meshRenderer);
			}
		}
		EffectArea[] componentsInChildren5 = gameObject2.GetComponentsInChildren<EffectArea>(includeInactive: true);
		Collider[] components;
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			components = componentsInChildren5[i].GetComponents<Collider>();
			for (int j = 0; j < components.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(components[j]);
			}
		}
		components = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in components)
		{
			string text = LayerMask.LayerToName(collider.gameObject.layer);
			if (collider != null && (text == "character_trigger" || text == "effect_area"))
			{
				UnityEngine.Object.DestroyImmediate(collider);
			}
		}
		CharacterDrop[] componentsInChildren6 = gameObject2.GetComponentsInChildren<CharacterDrop>(includeInactive: true);
		for (int i = 0; i < componentsInChildren6.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren6[i]);
		}
		for (int num = 0; num < 4; num++)
		{
			bool flag = false;
			MonoBehaviour[] componentsInChildren7 = gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			foreach (MonoBehaviour monoBehaviour in componentsInChildren7)
			{
				if (!(monoBehaviour == null) && !(monoBehaviour is LightLod) && !(monoBehaviour is LightFlicker))
				{
					try
					{
						UnityEngine.Object.DestroyImmediate(monoBehaviour);
						flag = true;
					}
					catch (Exception)
					{
					}
				}
			}
			if (!flag)
			{
				break;
			}
		}
		Joint[] componentsInChildren8 = gameObject2.GetComponentsInChildren<Joint>(includeInactive: true);
		for (int i = 0; i < componentsInChildren8.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren8[i]);
		}
		Rigidbody[] componentsInChildren9 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren9.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren9[i]);
		}
		Renderer[] componentsInChildren10 = gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren10)
		{
			renderer.enabled = !hashSet.Contains(renderer);
		}
		TraderSeatMarker.Attach(prefabName, seats);
		int mask = LayerMask.GetMask("static_solid", "Default");
		components = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider2 in components)
		{
			PhysicsMaterial sharedMaterial = collider2.sharedMaterial;
			if (sharedMaterial != null && sharedMaterial.dynamicFriction <= 0f && (mask & (1 << collider2.gameObject.layer)) != 0)
			{
				collider2.sharedMaterial = null;
			}
		}
		CampEditablePiece campEditablePiece = gameObject2.AddComponent<CampEditablePiece>();
		campEditablePiece.Prefab = prefabName;
		campEditablePiece.BaseScale = gameObject2.transform.localScale;
		if (prefabName == "IT_BlacksmithTailorTable")
		{
			TraderTable.Attach(gameObject2);
		}
		gameObject2.SetActive(value: true);
		return gameObject2;
	}

	private void PinNotes()
	{
		Material material = NoticeBoardNotes.HuntingNotesMaterial();
		if (!(material == null))
		{
			Rect notesArea = NoticeBoardConfig.NotesArea;
			notesArea.y -= Lowered;
			float num = notesArea.height - 0.96f;
			if (!(num <= 0.2f))
			{
				float num2 = Mathf.Min(notesArea.width / 3.1f, num / 1.1f);
				GameObject gameObject = new GameObject("ImmersiveTrader_NoticeBoardNotes");
				gameObject.transform.SetParent(_visual.transform, worldPositionStays: false);
				float num3 = PanelFront(notesArea);
				float z = Mathf.Max(num3 + 0.03f, Mathf.Min(_signFront + 0.02f, num3 + 0.2f));
				gameObject.transform.localPosition = new Vector3(notesArea.center.x, notesArea.yMax - num * 0.5f, z);
				gameObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				gameObject.transform.localScale = new Vector3(num2, num2, 1f);
				gameObject.AddComponent<MeshFilter>().sharedMesh = _sheetsMesh ?? (_sheetsMesh = BuildSheetsMesh());
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = material;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			}
		}
	}

	private static Mesh BuildSheetsMesh()
	{
		int num = SheetLayout.Length;
		Vector3[] array = new Vector3[num * 4];
		Vector3[] array2 = new Vector3[num * 4];
		Vector2[] array3 = new Vector2[num * 4];
		int[] array4 = new int[num * 6];
		for (int i = 0; i < num; i++)
		{
			(float X, float Y, float Height, float Tilt) tuple = SheetLayout[i];
			float item = tuple.X;
			float item2 = tuple.Y;
			float item3 = tuple.Height;
			float item4 = tuple.Tilt;
			float num2 = item3 * 0.5f;
			float num3 = num2 * (49f / 62f);
			Quaternion quaternion = Quaternion.Euler(0f, 0f, item4);
			Vector3 vector = new Vector3(item, item2, -0.004f * (float)i);
			Rect rect = NoticeBoardNotes.SheetUv(i);
			for (int j = 0; j < 4; j++)
			{
				bool flag = (j & 1) != 0;
				bool flag2 = (j & 2) != 0;
				array[i * 4 + j] = vector + quaternion * new Vector3(flag ? num3 : (0f - num3), flag2 ? num2 : (0f - num2), 0f);
				array2[i * 4 + j] = Vector3.back;
				array3[i * 4 + j] = new Vector2(flag ? rect.xMax : rect.xMin, flag2 ? rect.yMax : rect.yMin);
			}
			int num4 = i * 4;
			int num5 = i * 6;
			array4[num5] = num4;
			array4[num5 + 1] = num4 + 2;
			array4[num5 + 2] = num4 + 1;
			array4[num5 + 3] = num4 + 2;
			array4[num5 + 4] = num4 + 3;
			array4[num5 + 5] = num4 + 1;
		}
		Mesh mesh = new Mesh();
		mesh.name = "ImmersiveTrader_HuntingNotes";
		mesh.vertices = array;
		mesh.normals = array2;
		mesh.uv = array3;
		mesh.triangles = array4;
		mesh.RecalculateBounds();
		return mesh;
	}

	private void PinBuildingCredit()
	{
		if (BuildingCreators.TryGetValue(TraderId, out string value))
		{
			if (!NoticeBoardNotes.SignFontHas(value) && CreatorTransliterations.TryGetValue(value, out string value2))
			{
				value = value2;
			}
			int num = Math.Max(0, TraderRegistry.Traders.ToList().FindIndex((TraderDefinition x) => x.Id == TraderId));
			(string Credit, string Thanks) tuple = CreditTexts[num % CreditTexts.Length];
			string item = tuple.Credit;
			string item2 = tuple.Thanks;
			item = Tr.T(item);
			item2 = Tr.T(item2);
			Rect notesArea = NoticeBoardConfig.NotesArea;
			notesArea.y -= Lowered;
			float panelFront = PanelFront(notesArea);
			float num2 = notesArea.yMin + 0.13f;
			WriteSign("Thanks", notesArea.center.x, num2, Mathf.Min(2.3f, notesArea.width * 0.75f), 0.28f, panelFront, item2, ThanksColour);
			WriteSign("Credit", notesArea.center.x, num2 + 0.28f + 0.03f, notesArea.width * 0.95f, 0.4f, panelFront, string.Format(item, "<color=#FFC233>" + value + "</color>"), NoticeBoardNotes.Carving);
		}
	}

	private void WriteSign(string name, float x, float bottom, float width, float height, float panelFront, string text, Color colour)
	{
		float num = panelFront + 0.005f;
		GameObject gameObject = SpawnVisual("sign", _visual.transform);
		if (gameObject != null)
		{
			PlacePart(gameObject, new NoticeBoardConfig.Part("sign", new Vector3(x, bottom, 0f), 0f, Vector3.one, new Vector3(width, height, 0f)), "credit");
			if (TryBounds(gameObject, transform.worldToLocalMatrix, out var bounds))
			{
				gameObject.transform.localPosition += new Vector3(0f, 0f, panelFront - 0.01f - bounds.min.z);
				num = panelFront - 0.01f + bounds.size.z;
				_signFront = Mathf.Max(_signFront, num);
			}
		}
		GameObject gameObject2 = new GameObject("ImmersiveTrader_BuildingCredit_" + name);
		gameObject2.transform.SetParent(_visual.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(x, bottom + height * 0.5f, num + 0.012f);
		gameObject2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		NoticeBoardNotes.Text(gameObject2.transform, text, Vector3.zero, new Vector2(width * 0.92f, height * 0.78f), 1.6f, bold: false, colour, header: false, sign: true);
	}

	private void WriteHeader()
	{
		string headerText = NoticeBoardConfig.HeaderText;
		if (!string.IsNullOrWhiteSpace(headerText))
		{
			Vector2 headerPosition = NoticeBoardConfig.HeaderPosition;
			headerPosition.y -= Lowered;
			GameObject gameObject = new GameObject("ImmersiveTrader_BoardHeader");
			gameObject.transform.SetParent(_visual.transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(headerPosition.x, headerPosition.y, BoardFaceZ(headerPosition) + 0.03f);
			gameObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
			NoticeBoardNotes.Text(gameObject.transform, headerText, Vector3.zero, new Vector2(1.2f, 0.32f), 3f, bold: true, NoticeBoardNotes.Carving, header: true);
			gameObject.AddComponent<BoardHeaderRange>().Range = 28f;
		}
	}

	private static void Quad(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
		gameObject.name = name;
		UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localScale = scale;
		gameObject.GetComponent<Renderer>().sharedMaterial = material;
	}

	private float PanelFront(Rect area)
	{
		float num = float.MinValue;
		foreach (Transform item in _visual.transform)
		{
			if (item.name.IndexOf("wall", StringComparison.OrdinalIgnoreCase) >= 0 && TryBounds(item.gameObject, transform.worldToLocalMatrix, out var bounds) && bounds.max.x > area.xMin && bounds.min.x < area.xMax && bounds.max.y > area.yMin && bounds.min.y < area.yMax)
			{
				num = Mathf.Max(num, bounds.max.z);
			}
		}
		if (!(num > float.MinValue))
		{
			return BoardFaceZ(area.center);
		}
		return num;
	}

	private float BoardFaceZ(Vector2 point)
	{
		Physics.SyncTransforms();
		Vector3 origin = transform.TransformPoint(new Vector3(point.x, point.y, 4f));
		Ray ray = new Ray(origin, -transform.forward);
		float num = float.MaxValue;
		Collider[] componentsInChildren = _visual.GetComponentsInChildren<Collider>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i].Raycast(ray, out var hitInfo, 8f) && hitInfo.distance < num)
			{
				num = hitInfo.distance;
			}
		}
		if (num < float.MaxValue)
		{
			return 4f - num;
		}
		if (!TryBounds(_visual, transform.worldToLocalMatrix, out var bounds))
		{
			return 0.1f;
		}
		return bounds.max.z;
	}

	private void AddInteractionVolume()
	{
		Renderer[] array = (from r in _visual.GetComponentsInChildren<Renderer>()
			where (r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled
			select r).ToArray();
		if (array.Length == 0)
		{
			array = (from r in _visual.GetComponentsInChildren<Renderer>()
				where r is MeshRenderer
				select r).ToArray();
		}
		Bounds bounds = ((array.Length != 0) ? array[0].bounds : new Bounds(transform.position + Vector3.up, new Vector3(2f, 2f, 0.3f)));
		Renderer[] array2 = array;
		foreach (Renderer renderer in array2)
		{
			bounds.Encapsulate(renderer.bounds);
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_NoticeBoardInteraction");
		gameObject.transform.SetParent(_visual.transform, worldPositionStays: false);
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.center = transform.InverseTransformPoint(bounds.center);
		Vector3 vector = transform.InverseTransformVector(bounds.size);
		boxCollider.size = new Vector3(Mathf.Min(Mathf.Abs(vector.x), 5f), Mathf.Min(Mathf.Abs(vector.y), 3.5f), Mathf.Clamp(Mathf.Abs(vector.z), 0.4f, 2f));
		boxCollider.isTrigger = true;
		gameObject.AddComponent<NoticeBoardProxy>().Owner = this;
	}

	public string GetHoverName()
	{
		return Tr.T("Board");
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public string GetHoverText()
	{
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId);
		string text = Tr.F("Board{0}", (traderDefinition != null) ? (" - " + Tr.T(traderDefinition.Name)) : string.Empty);
		if (traderDefinition != null && !ProgressionGate.CanAccessTrader(Player.m_localPlayer, traderDefinition))
		{
			return Tr.F("{0}\nContracts locked: defeat {1}.", text, RefusalReason.BossName(traderDefinition.BiomeTier));
		}
		return Tr.F("{0}\n[<color=yellow><b>E</b></color>] Contracts", text);
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || !(user is Player player))
		{
			return false;
		}
		TraderNpc traderNpc = (from x in TraderNpc.All()
			where x != null && x.TraderId == TraderId
			orderby (x.transform.position - transform.position).sqrMagnitude
			select x).FirstOrDefault((TraderNpc x) => (x.transform.position - transform.position).sqrMagnitude < 10000f);
		if (traderNpc == null)
		{
			user.Message(MessageHud.MessageType.Center, Tr.T("The camp is empty - its trader is away."));
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId);
		if (traderDefinition != null && !ProgressionGate.CanAccessTrader(player, traderDefinition))
		{
			player.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(Tr.T(traderDefinition.Name), RefusalReason.Progress(player, traderDefinition), Tr.F("{0}: You're not ready to deal with me yet.", Tr.T(traderDefinition.Name))));
			return true;
		}
		if (traderDefinition != null)
		{
			try
			{
				TraderActivityService.HandInFinished(player, traderDefinition.Id);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Hand-in of finished contracts failed: " + ex.Message);
			}
			MultiplayerNetwork.SendHandshake();
			if (QuestWindow.OpenContracts(traderDefinition.Id, traderDefinition.Name, transform))
			{
				return true;
			}
		}
		return traderNpc.Talk(user, hold, alt: false);
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}
}
