using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ImmersiveTrader.AfkTraining;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderCampBlueprint : MonoBehaviour
{
	public string TraderId = string.Empty;

	public TraderLocationAnchor? Anchor;

	public TraderNoticeBoard? Board;

	public TraderCaravan? Caravan;

	public TraderWagon? Wagon;

	public DummySpot? Dummy;

	private static readonly List<TraderCampBlueprint> Active = new List<TraderCampBlueprint>();

	private GameObject? _built;

	private Coroutine? _assembly;

	private GameObject? _unfinished;

	private bool _everBuilt;

	private const float AtCamp = 10f;

	private Transform? _mainSlot;

	private CampLayout.Placement? _mainPlacement;

	private CampEditablePiece[]? _pieces;

	private TraderSeatMarker[]? _seats;

	private static readonly string[] NatureProps = new string[10] { "Beech", "Oak", "Fir", "Pine", "Birch", "Bush", "shrub", "Rock", "Pickable", "Tree" };

	private static readonly string[] GroundProps = new string[20]
	{
		"smelter", "charcoal_kiln", "blastfurnace", "piece_oven", "windmill", "spinningwheel", "eitrrefinery", "piece_cauldron", "forge", "fermenter",
		"piece_beehive", "piece_artisanstation", "piece_stonecutter", "piece_workbench", "blackforge", "piece_magetable", "fire_pit", "bonfire", "piece_brazierfloor", "coal_pile"
	};

	private Stack<IEnumerator>? _running;

	private readonly List<(Vector3 At, float Radius)> _footprint = new List<(Vector3, float)>();

	private bool _hurry;

	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	internal bool Busy { get; private set; }

	internal GameObject? Buildings => _built;

	internal static bool StillBuilding(Transform thing)
	{
		return Active.Any((TraderCampBlueprint c) => c != null && c.Busy && c.transform.parent != null && thing.IsChildOf(c.transform.parent));
	}

	internal CampEditablePiece[] Pieces()
	{
		return Own(ref _pieces);
	}

	internal TraderSeatMarker[] Seats()
	{
		return Own(ref _seats);
	}

	private T[] Own<T>(ref T[]? kept) where T : Component
	{
		if (kept != null)
		{
			T[] array = kept;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] == null)
				{
					kept = null;
					break;
				}
			}
		}
		if (kept != null)
		{
			return kept;
		}
		T[] componentsInChildren = ((transform.parent != null) ? transform.parent : transform).GetComponentsInChildren<T>(includeInactive: true);
		if (!Busy && componentsInChildren.Length != 0)
		{
			kept = componentsInChildren;
		}
		return componentsInChildren;
	}

	internal static TraderCampBlueprint? Of(string traderId, Vector3 point)
	{
		return (from c in Active
			where c != null && string.Equals(c.TraderId, traderId, StringComparison.OrdinalIgnoreCase) && Vector3.Distance(c.transform.position, point) <= 100f
			orderby (c.transform.position - point).sqrMagnitude
			select c).FirstOrDefault();
	}

	internal static IEnumerable<TraderCampBlueprint> Loaded()
	{
		return Active.Where((TraderCampBlueprint c) => c != null);
	}

	internal bool InDome(Vector3 point)
	{
		Transform parent = base.transform.parent;
		Transform transform = ((parent != null) ? parent.Find("ImmersiveTrader_SafeZone") : null);
		TraderSafeZone traderSafeZone = ((transform != null) ? transform.GetComponent<TraderSafeZone>() : null);
		if (traderSafeZone == null || traderSafeZone.Radius < 2f)
		{
			return false;
		}
		Vector3 vector = point - traderSafeZone.transform.position;
		if (vector.y > traderSafeZone.Up || vector.y < 0f - traderSafeZone.Down)
		{
			return false;
		}
		vector.y = 0f;
		return vector.sqrMagnitude <= traderSafeZone.Radius * traderSafeZone.Radius;
	}

	internal static TraderCampBlueprint? Nearest(Vector3 point, float range)
	{
		return (from c in Active
			where c != null && c._mainSlot != null
			orderby (c.transform.position - point).sqrMagnitude
			select c).FirstOrDefault((TraderCampBlueprint c) => Vector3.Distance(c.transform.position, point) <= range);
	}

	internal bool ToFile(Vector3 world, float worldYaw, out CampLayout.Placement placement, out Vector3 file, out float fileYaw)
	{
		placement = _mainPlacement;
		file = Vector3.zero;
		fileYaw = 0f;
		if (_mainSlot == null || _mainPlacement == null)
		{
			return false;
		}
		file = _mainPlacement.Blueprint.Origin + _mainSlot.InverseTransformPoint(world);
		fileYaw = Mathf.Repeat(worldYaw - _mainSlot.eulerAngles.y, 360f);
		return true;
	}

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
		if (Busy)
		{
			Build();
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	private void OnDestroy()
	{
		if (_unfinished != null)
		{
			UnityEngine.Object.Destroy(_unfinished);
		}
	}

	private void Start()
	{
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			Build();
		}
	}

	internal static int RebuildAll()
	{
		CampEdits.Reload();
		CampBlueprintConfig.Reload();
		BlueprintLibrary.ClearParsed();
		BlueprintLibrary.ClearTemplates();
		int num = 0;
		foreach (TraderCampBlueprint item in Active.ToList())
		{
			if (item != null)
			{
				item.Build();
				num++;
			}
		}
		return num;
	}

	private void RestHandCart(Transform building, Transform cart)
	{
		List<Renderer> list = (from r in cart.GetComponentsInChildren<Renderer>()
			where r.enabled && !(r is ParticleSystemRenderer)
			select r).ToList();
		if (list.Count == 0 || ZoneSystem.instance == null)
		{
			return;
		}
		Bounds bounds = list[0].bounds;
		foreach (Renderer item in list)
		{
			bounds.Encapsulate(item.bounds);
		}
		bounds.Expand(new Vector3(0.3f, 0.6f, 0.3f));
		List<Transform> list2 = new List<Transform>();
		Transform[] componentsInChildren = building.GetComponentsInChildren<Transform>(includeInactive: true);
		Renderer[] array;
		foreach (Transform transform in componentsInChildren)
		{
			if (transform == cart || !transform.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal) || transform.IsChildOf(cart) || cart.IsChildOf(transform))
			{
				continue;
			}
			string goods = transform.name.Substring("ImmersiveTrader_Board_".Length);
			if (!new string[8] { "crate", "barrel", "box", "chest", "sack", "bucket", "basket", "bag" }.Any((string g) => goods.IndexOf(g, StringComparison.OrdinalIgnoreCase) >= 0))
			{
				continue;
			}
			Renderer[] componentsInChildren2 = transform.GetComponentsInChildren<Renderer>();
			if (componentsInChildren2.Length != 0)
			{
				Bounds bounds2 = componentsInChildren2[0].bounds;
				array = componentsInChildren2;
				foreach (Renderer renderer in array)
				{
					bounds2.Encapsulate(renderer.bounds);
				}
				if (bounds.Contains(bounds2.center))
				{
					list2.Add(transform);
				}
			}
		}
		Matrix4x4 localToWorldMatrix = cart.localToWorldMatrix;
		Vector3 vector = Vector3.ProjectOnPlane(cart.forward, Vector3.up);
		if (vector.sqrMagnitude > 0.01f)
		{
			cart.rotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
		}
		Physics.SyncTransforms();
		float num3 = float.MaxValue;
		array = cart.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer2 in array)
		{
			if (renderer2.enabled && !(renderer2 is ParticleSystemRenderer))
			{
				Bounds bounds3 = renderer2.bounds;
				if (CampGroundPad.TryGround(new Vector3(bounds3.center.x, 0f, bounds3.center.z), out var height))
				{
					num3 = Mathf.Min(num3, bounds3.min.y - height);
				}
			}
		}
		if (num3 != float.MaxValue && Mathf.Abs(num3) >= 0.03f && Mathf.Abs(num3) <= 2f)
		{
			cart.position += Vector3.down * num3;
		}
		else
		{
			num3 = 0f;
		}
		Matrix4x4 matrix4x = cart.localToWorldMatrix * localToWorldMatrix.inverse;
		foreach (Transform item2 in list2)
		{
			item2.position = matrix4x.MultiplyPoint3x4(item2.position);
			item2.rotation = matrix4x.rotation * item2.rotation;
		}
		Plugin.Log.LogDebug($"Camp {TraderId}: the hand cart stands level now and was lowered by {num3:0.00} m ({list2.Count} piece(s) on it went with it).");
	}

	private IEnumerator SettleProps(GameObject root)
	{
		yield return new WaitForSeconds(3f);
		if (root == null || CampEditor.IsEditing(this))
		{
			yield break;
		}
		Physics.SyncTransforms();
		int num = 0;
		foreach (Transform item in root.transform)
		{
			Transform[] componentsInChildren = item.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform2 in componentsInChildren)
			{
				if (transform2.name == "ImmersiveTrader_Board_Cart")
				{
					RestHandCart(item, transform2);
				}
			}
		}
		foreach (Transform item2 in root.transform)
		{
			Transform[] componentsInChildren = item2.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform4 in componentsInChildren)
			{
				string text = transform4.name;
				if (!text.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
				{
					continue;
				}
				string prefab = text.Substring("ImmersiveTrader_Board_".Length);
				if (((item2.GetComponent<CampEditSlot>()?.Saved ?? false) && !prefab.StartsWith("coal_pile", StringComparison.OrdinalIgnoreCase)) || prefab.IndexOf("_ext", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					continue;
				}
				bool flag = NatureProps.Any((string g) => prefab.IndexOf(g, StringComparison.OrdinalIgnoreCase) >= 0);
				if (!flag && !GroundProps.Any((string g) => prefab.StartsWith(g, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				Renderer[] componentsInChildren2 = transform4.GetComponentsInChildren<Renderer>();
				if (componentsInChildren2.Length == 0)
				{
					continue;
				}
				Bounds bounds = componentsInChildren2[0].bounds;
				Renderer[] array = componentsInChildren2;
				foreach (Renderer renderer in array)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + 0.3f, bounds.center.z);
				float num3 = float.MaxValue;
				RaycastHit[] array2 = Physics.RaycastAll(origin, Vector3.down, 4f, -1, QueryTriggerInteraction.Ignore);
				for (int num2 = 0; num2 < array2.Length; num2++)
				{
					RaycastHit raycastHit = array2[num2];
					if (!raycastHit.collider.transform.IsChildOf(transform4) && raycastHit.distance < num3)
					{
						num3 = raycastHit.distance;
					}
				}
				float num4 = num3 - 0.3f;
				if (num3 != float.MaxValue && !(num4 < 0.05f) && !(num4 > (flag ? 4f : 1.5f)))
				{
					transform4.position += Vector3.down * num4;
					num++;
				}
			}
		}
		if (num > 0)
		{
			Plugin.Log.LogDebug($"Camp {TraderId}: {num} workshop prop(s) lowered onto the ground.");
		}
		AuditColliders();
	}

	private void AuditDecor()
	{
		if (_built == null || ZoneSystem.instance == null)
		{
			return;
		}
		Vector3 p = ((transform.parent != null) ? transform.parent.position : transform.position);
		float groundHeight = ZoneSystem.instance.GetGroundHeight(p);
		string[] watched = new string[5] { "dvergr_lantern_pole", "Rock_4", "Bush0", "FirTree_small", "Beech_small" };
		List<Transform> list = (from t in _built.GetComponentsInChildren<Transform>(includeInactive: true)
			where t.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal) && watched.Any((string w) => t.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)
			select t).ToList();
		if (list.Count == 0)
		{
			return;
		}
		List<float> source = list.Select((Transform t) => t.position.y - ZoneSystem.instance.GetGroundHeight(t.position)).ToList();
		Plugin.Log.LogDebug($"Camp {TraderId}: {list.Count} lamps/decor, camp root y={p.y:0.00}, ground at centre {groundHeight:0.00}; " + $"height above ground min {source.Min():0.00} / avg {source.Average():0.00} / max {source.Max():0.00}; " + $"first at {list[0].name.Substring(22)} {list[0].position.x:0},{list[0].position.y:0.0},{list[0].position.z:0}, " + $"active {Enumerable.Count(list, (Transform t) => t.gameObject.activeInHierarchy)}, with renderers {Enumerable.Count(list, (Transform t) => t.GetComponentsInChildren<Renderer>().Any((Renderer r) => r.enabled))}");
	}

	private void AuditColliders()
	{
		AuditDecor();
		Vector3 vector = ((transform.parent != null) ? transform.parent.position : transform.position);
		int num = 0;
		List<string> list = new List<string>();
		Collider[] array = Physics.OverlapSphere(vector, 30f, -1, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (collider == null || !collider.enabled || collider.GetComponentInParent<Heightmap>() != null || collider.GetComponentInParent<Character>() != null)
			{
				continue;
			}
			Vector3 size = collider.bounds.size;
			float num2 = Mathf.Max(size.x, size.y, size.z);
			bool flag;
			if (collider is SphereCollider)
			{
				flag = num2 > 3f;
			}
			else if (collider is CapsuleCollider)
			{
				flag = num2 > 4f;
			}
			else
			{
				flag = ((collider is BoxCollider) ? (num2 > 8f) : (collider is MeshCollider meshCollider && meshCollider.convex && num2 > 5f));
			}
			if (flag)
			{
				string text = collider.transform.name;
				Transform parent = collider.transform.parent;
				while (parent != null && text.Length < 160)
				{
					text = parent.name + "/" + text;
					parent = parent.parent;
				}
				if (list.Count < 3)
				{
					list.Add($"{collider.GetType().Name} {size.x:0.#}x{size.y:0.#}x{size.z:0.#} m, layer {LayerMask.LayerToName(collider.gameObject.layer)}, " + $"{Vector3.Distance(collider.bounds.center, vector):0} m from the centre: {text}");
				}
				if (++num >= 15)
				{
					break;
				}
			}
		}
		if (num > 0)
		{
			Plugin.Log.LogDebug(string.Format("Camp {0}: {1} large solid collider(s) near the camp, e.g. {2}", TraderId, num, string.Join(" | ", list)));
		}
	}

	private void FitProtection(CampLayout.Plan plan)
	{
		Transform parent = base.transform.parent;
		if (parent == null || plan.Buildings.Count == 0)
		{
			return;
		}
		Vector2 c = new Vector2(plan.TraderPosition.x, plan.TraderPosition.z);
		float r = 12f;
		foreach (CampLayout.Placement building in plan.Buildings)
		{
			EnclosingCircle(ref c, ref r, new Vector2(building.Position.x, building.Position.z), building.Radius + 4f);
		}
		if (plan.BoardPosition.HasValue)
		{
			EnclosingCircle(ref c, ref r, new Vector2(plan.BoardPosition.Value.x, plan.BoardPosition.Value.z), 8f);
		}
		if (plan.CaravanPosition.HasValue)
		{
			EnclosingCircle(ref c, ref r, new Vector2(plan.CaravanPosition.Value.x, plan.CaravanPosition.Value.z), 10f);
		}
		if (plan.WagonPosition.HasValue)
		{
			EnclosingCircle(ref c, ref r, new Vector2(plan.WagonPosition.Value.x, plan.WagonPosition.Value.z), 8f);
		}
		if (plan.DummyPosition.HasValue)
		{
			EnclosingCircle(ref c, ref r, new Vector2(plan.DummyPosition.Value.x, plan.DummyPosition.Value.z), 6f);
		}
		r = Mathf.Max(r, 14f);
		Transform transform = parent.Find("ImmersiveTrader_HaldorProtection");
		if (transform != null)
		{
			SphereCollider component = transform.GetComponent<SphereCollider>();
			if (component != null)
			{
				float num = component.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
				if (num > 0.1f)
				{
					transform.localScale *= r / num;
				}
			}
			transform.localPosition = new Vector3(c.x, transform.localPosition.y, c.y);
		}
		CampDome.Fit(parent, c, r);
		if (Anchor != null)
		{
			TraderSafeZone component2 = Anchor.GetComponent<TraderSafeZone>();
			if (component2 != null)
			{
				component2.Radius = 0f;
			}
		}
		Transform transform2 = parent.Find("ImmersiveTrader_SafeZone");
		if (transform2 == null)
		{
			GameObject gameObject = new GameObject("ImmersiveTrader_SafeZone");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			transform2 = gameObject.transform;
		}
		transform2.localPosition = new Vector3(c.x, 0f, c.y);
		(transform2.GetComponent<TraderSafeZone>() ?? transform2.gameObject.AddComponent<TraderSafeZone>()).Radius = r;
		Transform transform3 = parent.Find("ImmersiveTrader_VegetationClearing_" + TraderId);
		if (transform3 != null)
		{
			transform3.localPosition = new Vector3(c.x, 0f, c.y);
			CampVegetationClearing component3 = transform3.GetComponent<CampVegetationClearing>();
			if (component3 != null)
			{
				component3.Radius = r + 2f;
			}
		}
		Plugin.Log.LogDebug($"Camp {TraderId}: protection fitted to the buildings: centre ({c.x:0.#}, {c.y:0.#}), radius {r:0.#} m.");
	}

	private static void EnclosingCircle(ref Vector2 c1, ref float r1, Vector2 c2, float r2)
	{
		float magnitude = (c2 - c1).magnitude;
		if (!(magnitude + r2 <= r1))
		{
			if (magnitude + r1 <= r2)
			{
				c1 = c2;
				r1 = r2;
			}
			else
			{
				float num = (magnitude + r1 + r2) * 0.5f;
				c1 += (c2 - c1).normalized * (num - r1);
				r1 = num;
			}
		}
	}

	private IEnumerator RefitToBuildings()
	{
		yield return new WaitForSeconds(1f);
		GameObject built = _built;
		Transform parent = base.transform.parent;
		if (built == null || parent == null)
		{
			yield break;
		}
		Physics.SyncTransforms();
		(GetComponent<CampFootprint>() ?? gameObject.AddComponent<CampFootprint>()).Take(built, TraderId);
		List<Vector2> list = new List<Vector2>();
		List<Vector3> list2 = new List<Vector3>();
		float num = float.MaxValue;
		float a = float.MinValue;
		Collider[] componentsInChildren = built.GetComponentsInChildren<Collider>(includeInactive: false);
		foreach (Collider collider in componentsInChildren)
		{
			if (!(collider == null) && collider.enabled && !collider.isTrigger)
			{
				Bounds bounds = collider.bounds;
				if (!(bounds.size.x > 150f) && !(bounds.size.z > 150f))
				{
					list.Add(new Vector2(bounds.min.x, bounds.min.z));
					list.Add(new Vector2(bounds.min.x, bounds.max.z));
					list.Add(new Vector2(bounds.max.x, bounds.min.z));
					list.Add(new Vector2(bounds.max.x, bounds.max.z));
					num = Mathf.Min(num, bounds.min.y);
					a = Mathf.Max(a, bounds.max.y);
					list2.Add(new Vector3(bounds.min.x, bounds.max.y, bounds.min.z));
					list2.Add(new Vector3(bounds.min.x, bounds.max.y, bounds.max.z));
					list2.Add(new Vector3(bounds.max.x, bounds.max.y, bounds.min.z));
					list2.Add(new Vector3(bounds.max.x, bounds.max.y, bounds.max.z));
				}
			}
		}
		if (list.Count < 4)
		{
			yield break;
		}
		Vector2 c = SmallestCircle(list, out var radius);
		radius += 4f;
		if (Board != null)
		{
			EnclosingCircle(ref c, ref radius, new Vector2(Board.transform.position.x, Board.transform.position.z), 8f);
		}
		if (Caravan != null)
		{
			EnclosingCircle(ref c, ref radius, new Vector2(Caravan.transform.position.x, Caravan.transform.position.z), 10f);
		}
		if (Wagon != null)
		{
			EnclosingCircle(ref c, ref radius, new Vector2(Wagon.transform.position.x, Wagon.transform.position.z), 8f);
		}
		if (Dummy != null)
		{
			EnclosingCircle(ref c, ref radius, new Vector2(Dummy.transform.position.x, Dummy.transform.position.z), 6f);
		}
		radius = Mathf.Max(radius, 14f);
		Vector3 vector = parent.InverseTransformPoint(new Vector3(c.x, 0f, c.y));
		Transform transform = parent.Find("ImmersiveTrader_HaldorProtection");
		if (transform != null)
		{
			SphereCollider component = transform.GetComponent<SphereCollider>();
			if (component != null)
			{
				float num2 = component.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
				if (num2 > 0.1f)
				{
					transform.localScale *= radius / num2;
				}
			}
			transform.localPosition = new Vector3(vector.x, transform.localPosition.y, vector.z);
		}
		Transform transform2 = parent.Find("ImmersiveTrader_SafeZone");
		TraderSafeZone traderSafeZone = ((transform2 != null) ? transform2.GetComponent<TraderSafeZone>() : null);
		float num3 = num;
		foreach (Vector3 item in list2)
		{
			float num4 = Mathf.Min(new Vector2(item.x - c.x, item.z - c.y).magnitude, radius);
			num3 = Mathf.Max(num3, item.y - Mathf.Sqrt(Mathf.Max(0f, radius * radius - num4 * num4)));
		}
		a = num3 + radius;
		if (traderSafeZone != null)
		{
			transform2.localPosition = new Vector3(vector.x, 0f, vector.z);
			traderSafeZone.Radius = radius;
			traderSafeZone.Up = a - transform2.position.y;
			traderSafeZone.Down = transform2.position.y - (num - radius);
		}
		Transform transform3 = parent.Find("ImmersiveTrader_VegetationClearing_" + TraderId);
		if (transform3 != null)
		{
			transform3.localPosition = new Vector3(vector.x, 0f, vector.z);
			CampVegetationClearing component2 = transform3.GetComponent<CampVegetationClearing>();
			if (component2 != null)
			{
				component2.Radius = radius + 2f;
			}
		}
		CampDome.Shape(parent, c, radius, num, a, TraderId);
	}

	private static Vector2 SmallestCircle(List<Vector2> input, out float radius)
	{
		List<Vector2> list = new List<Vector2>(input);
		System.Random random = new System.Random(12345);
		for (int num = list.Count - 1; num > 0; num--)
		{
			int num2 = random.Next(num + 1);
			List<Vector2> list2 = list;
			int index = num;
			int index2 = num2;
			Vector2 value = list[num2];
			Vector2 value2 = list[num];
			list2[index] = value;
			list[index2] = value2;
		}
		Vector2 vector = list[0];
		float num3 = 0f;
		for (int i = 1; i < list.Count; i++)
		{
			if ((list[i] - vector).magnitude <= num3 + 0.001f)
			{
				continue;
			}
			vector = list[i];
			num3 = 0f;
			for (int j = 0; j < i; j++)
			{
				if ((list[j] - vector).magnitude <= num3 + 0.001f)
				{
					continue;
				}
				vector = (list[i] + list[j]) * 0.5f;
				num3 = (list[i] - list[j]).magnitude * 0.5f;
				for (int k = 0; k < j; k++)
				{
					if ((list[k] - vector).magnitude <= num3 + 0.001f)
					{
						continue;
					}
					Vector2 vector2 = list[i];
					Vector2 vector3 = list[j];
					Vector2 vector4 = list[k];
					float num4 = 2f * (vector2.x * (vector3.y - vector4.y) + vector3.x * (vector4.y - vector2.y) + vector4.x * (vector2.y - vector3.y));
					if (Mathf.Abs(num4) < 1E-06f)
					{
						float magnitude = (vector2 - vector3).magnitude;
						float magnitude2 = (vector2 - vector4).magnitude;
						float magnitude3 = (vector3 - vector4).magnitude;
						if (magnitude >= magnitude2 && magnitude >= magnitude3)
						{
							vector = (vector2 + vector3) * 0.5f;
							num3 = magnitude * 0.5f;
						}
						else if (magnitude2 >= magnitude3)
						{
							vector = (vector2 + vector4) * 0.5f;
							num3 = magnitude2 * 0.5f;
						}
						else
						{
							vector = (vector3 + vector4) * 0.5f;
							num3 = magnitude3 * 0.5f;
						}
					}
					else
					{
						float sqrMagnitude = vector2.sqrMagnitude;
						float sqrMagnitude2 = vector3.sqrMagnitude;
						float sqrMagnitude3 = vector4.sqrMagnitude;
						vector = new Vector2((sqrMagnitude * (vector3.y - vector4.y) + sqrMagnitude2 * (vector4.y - vector2.y) + sqrMagnitude3 * (vector2.y - vector3.y)) / num4, (sqrMagnitude * (vector4.x - vector3.x) + sqrMagnitude2 * (vector2.x - vector4.x) + sqrMagnitude3 * (vector3.x - vector2.x)) / num4);
						num3 = (vector2 - vector).magnitude;
					}
				}
			}
		}
		radius = num3;
		return vector;
	}

	private IEnumerator LevelFortress(Transform clone, Transform slot)
	{
		yield return new WaitForSeconds(1f);
		if (!(clone == null) && !(slot == null))
		{
			Physics.SyncTransforms();
			if (Board != null)
			{
				EncekGround.Drop(Board.gameObject);
			}
			CampGroundPad.ObjectGround(clone, slot, slot.position.y);
			yield return new WaitForSeconds(1f);
			if (Board != null)
			{
				Board.StandAgain();
			}
		}
	}

	private void Build()
	{
		if (CampEditor.IsEditing(this))
		{
			return;
		}
		StopAssembly();
		if (_built != null)
		{
			UnityEngine.Object.Destroy(_built);
		}
		_pieces = null;
		_seats = null;
		_mainSlot = null;
		_mainPlacement = null;
		_built = new GameObject("ImmersiveTrader_CampBuildings");
		_built.transform.SetParent(transform, worldPositionStays: false);
		CampLayout.Plan plan = CampLayout.PlanFor(TraderId, (CampBlueprintConfig.Building building, BlueprintLibrary.Blueprint blueprint2) => CampLayout.FaceWater(building, blueprint2, transform));
		if (plan == null)
		{
			return;
		}
		_footprint.Clear();
		foreach (CampLayout.Placement building in plan.Buildings)
		{
			_footprint.Add((transform.TransformPoint(building.Position), building.Radius));
		}
		bool flag = _everBuilt || PlayerThere(plan) || SomethingThere();
		_everBuilt = true;
		List<(CampLayout.Placement, Transform, BlueprintLibrary.Blueprint, IReadOnlyCollection<string>)> list = new List<(CampLayout.Placement, Transform, BlueprintLibrary.Blueprint, IReadOnlyCollection<string>)>();
		int num = 0;
		float num2 = 0f;
		foreach (CampLayout.Placement building2 in plan.Buildings)
		{
			GameObject gameObject = new GameObject("ImmersiveTrader_CampBuilding_" + building2.Building.Blueprint);
			gameObject.transform.SetParent(_built.transform, worldPositionStays: false);
			gameObject.transform.localPosition = building2.Position;
			if (TraderId == "encek" && num == 0 && ZoneSystem.instance != null)
			{
				num2 = Mathf.Max(0f, ZoneSystem.instance.m_waterLevel + 0.3f - gameObject.transform.position.y);
				Plugin.Log.LogDebug($"Camp encek: ground {gameObject.transform.position.y:0.00} m, water {ZoneSystem.instance.m_waterLevel:0.00} m, the camp is lifted by {num2:0.00} m.");
			}
			gameObject.transform.localPosition = building2.Position + Vector3.up * num2;
			gameObject.transform.localRotation = Quaternion.Euler(0f, building2.RotationY, 0f);
			CampEditSlot campEditSlot = gameObject.AddComponent<CampEditSlot>();
			campEditSlot.Index = num++;
			campEditSlot.Source = building2.Building.Blueprint;
			campEditSlot.Origin = building2.Blueprint.Origin;
			if (_mainSlot == null)
			{
				_mainSlot = gameObject.transform;
				_mainPlacement = building2;
			}
			if (building2.Building.FaceWater && !building2.Building.Levels && building2.Radius <= 20f && !CoastalCampPlacement.IsWaterCamp(TraderId))
			{
				CampGroundPad.Level(gameObject.transform, null, gameObject.transform.position, gameObject.transform.position.y - 0.1f, building2.Radius + 1f, building2.Radius);
			}
			BlueprintLibrary.Blueprint blueprint = CampEdits.For(TraderId, campEditSlot.Index, campEditSlot.Source, building2.Blueprint);
			campEditSlot.Saved = blueprint != null;
			list.Add((building2, gameObject.transform, blueprint ?? building2.Blueprint, (blueprint == null) ? CampBlueprintConfig.SkipFor(TraderId) : null));
		}
		FitProtection(plan);
		if (flag)
		{
			IEnumerator enumerator2 = Assemble(list, inParts: false);
			while (enumerator2.MoveNext())
			{
			}
			Place(plan, num2);
		}
		else
		{
			Place(plan, num2);
			Busy = true;
			_running = new Stack<IEnumerator>();
			_running.Push(Assemble(list, inParts: true));
			_assembly = StartCoroutine(Run(_running));
		}
	}

	private bool PlayerThere(CampLayout.Plan plan)
	{
		Player player = Player.m_localPlayer;
		if (player == null || player.IsTeleporting())
		{
			return true;
		}
		return plan.Buildings.Any((CampLayout.Placement p) => Utils.DistanceXZ(transform.TransformPoint(p.Position), player.transform.position) < p.Radius + 10f);
	}

	private void StopAssembly()
	{
		if (_assembly != null)
		{
			StopCoroutine(_assembly);
		}
		_assembly = null;
		_running = null;
		_hurry = false;
		if (_unfinished != null)
		{
			UnityEngine.Object.Destroy(_unfinished);
		}
		_unfinished = null;
		Busy = false;
	}

	private IEnumerator Run(Stack<IEnumerator> steps)
	{
		while (Step(steps))
		{
			yield return null;
		}
	}

	private bool Step(Stack<IEnumerator> steps)
	{
		while (steps.Count > 0)
		{
			try
			{
				IEnumerator enumerator = steps.Peek();
				if (!enumerator.MoveNext())
				{
					steps.Pop();
					continue;
				}
				if (enumerator.Current is IEnumerator item)
				{
					steps.Push(item);
					continue;
				}
				return true;
			}
			catch (Exception arg)
			{
				Plugin.Log.LogError($"Camp {TraderId}: building it failed: {arg}");
				Busy = false;
				steps.Clear();
			}
		}
		return false;
	}

	private static bool CanFall(ZNetView view)
	{
		if (!view.TryGetComponent<NpcStayOnLand>(out var component) || !component.HoldAtHome)
		{
			if (!view.TryGetComponent<Rigidbody>(out var _))
			{
				if (view.TryGetComponent<StaticPhysics>(out var component3))
				{
					return component3.m_fall;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private bool Under(ZNetView view)
	{
		Vector3 position = view.transform.position;
		foreach (var item in _footprint)
		{
			if (Utils.DistanceXZ(item.At, position) <= item.Radius)
			{
				return true;
			}
		}
		return false;
	}

	private bool SomethingThere()
	{
		if (ZNetScene.instance == null)
		{
			return false;
		}
		foreach (ZNetView value in Instances(ZNetScene.instance).Values)
		{
			if (value != null && Under(value) && CanFall(value))
			{
				return true;
			}
		}
		return false;
	}

	internal static void Appeared(ZNetView view)
	{
		foreach (TraderCampBlueprint item in Active)
		{
			if (item != null && item.Busy && !item._hurry && item.Under(view) && CanFall(view))
			{
				item._hurry = true;
			}
		}
	}

	private void LateUpdate()
	{
		if (!_hurry)
		{
			return;
		}
		_hurry = false;
		if (Busy && _running != null)
		{
			Stack<IEnumerator> running = _running;
			if (_assembly != null)
			{
				StopCoroutine(_assembly);
			}
			_assembly = null;
			_running = null;
			while (Step(running))
			{
			}
			Plugin.Log.Check("Camp " + TraderId + ": finished at once, something that can fall is there.");
		}
	}

	private IEnumerator Assemble(List<(CampLayout.Placement Placement, Transform Slot, BlueprintLibrary.Blueprint Blueprint, IReadOnlyCollection<string>? Skip)> slots, bool inParts)
	{
		foreach (var slot2 in slots)
		{
			CampLayout.Placement placement = slot2.Placement;
			Transform slot = slot2.Slot;
			BlueprintLibrary.Blueprint item = slot2.Blueprint;
			IReadOnlyCollection<string> item2 = slot2.Skip;
			GameObject clone = null;
			string report = string.Empty;
			if (inParts)
			{
				yield return BlueprintLibrary.InstantiateInParts(item, slot, item2, (GameObject? root) =>
				{
					_unfinished = root;
				}, (GameObject? made, string text) =>
				{
					clone = made;
					report = text;
				});
			}
			else
			{
				clone = BlueprintLibrary.Instantiate(item, slot, out report, item2);
			}
			if (clone == null)
			{
				Plugin.Log.LogWarning("Camp " + TraderId + ": blueprint '" + placement.Building.Blueprint + "' not built - " + report);
			}
			else
			{
				Plugin.Log.LogDebug("Camp " + TraderId + ": blueprint '" + placement.Building.Blueprint + "' built (" + report + "), " + $"at x={placement.Position.x:0.#}, z={placement.Position.z:0.#}, rot={placement.RotationY:0}.");
			}
			if (clone != null && TraderId == "encek")
			{
				StartCoroutine(LevelFortress(clone.transform, slot));
			}
			if (clone != null && TraderId == "mokra_dzika" && placement.Building.Blueprint == "home-on-stilts-dock")
			{
				MokraSwampDecor.Ground(slot, clone.transform, placement.Blueprint.Origin);
				MokraSwampDecor.BuildHouse(slot, placement.Blueprint.Origin);
			}
		}
		Busy = false;
		StartCoroutine(SettleProps(_built));
		StartCoroutine(RefitToBuildings());
	}

	private void Place(CampLayout.Plan plan, float lift)
	{
		if (Anchor != null)
		{
			Anchor.transform.localPosition = plan.TraderPosition + Vector3.up * lift;
			Anchor.transform.localRotation = Quaternion.Euler(0f, plan.TraderRotationY, 0f);
			Anchor.FindFloor = plan.FindFloor;
			Anchor.Indoor = plan.Indoor;
			Anchor.SeatPrefab = plan.Seat;
			Anchor.SeatPull = plan.SeatPull;
			Anchor.RefreshHome();
		}
		if (Board != null && plan.BoardPosition.HasValue)
		{
			Vector3 localPosition = plan.BoardPosition.Value + Vector3.up * lift;
			if (TraderId == "encek" && _mainSlot != null)
			{
				localPosition.y = _mainSlot.localPosition.y;
			}
			Board.Relocate(localPosition, plan.BoardRotationY, plan.BoardExact);
		}
		if (Caravan != null && plan.CaravanPosition.HasValue)
		{
			Caravan.Relocate(plan.CaravanPosition.Value + Vector3.up * lift, plan.CaravanRotationY);
		}
		if (Wagon != null && plan.WagonPosition.HasValue)
		{
			Wagon.Relocate(plan.WagonPosition.Value + Vector3.up * lift, plan.WagonRotationY);
		}
		if (Dummy != null && plan.DummyPosition.HasValue)
		{
			Dummy.Relocate(plan.DummyPosition.Value + Vector3.up * lift, plan.DummyRotationY);
		}
	}
}
