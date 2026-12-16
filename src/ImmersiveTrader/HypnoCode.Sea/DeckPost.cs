using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class DeckPost : MonoBehaviour
{
	private enum Place
	{
		Post,
		Helm,
		Brawl
	}

	private enum Landing
	{
		Deck,
		Slot,
		Edge
	}

	private static readonly HashSet<Character> Held = new HashSet<Character>();

	private static readonly Dictionary<ZSyncAnimation, DeckPost> HeldAnimations = new Dictionary<ZSyncAnimation, DeckPost>();

	private static readonly Dictionary<Character, DeckPost> Posts = new Dictionary<Character, DeckPost>();

	private static readonly AccessTools.FieldRef<Character, Vector3> CurrentVelocity = AccessTools.FieldRefAccess<Character, Vector3>("m_currentVel");

	private bool gunwale;

	private bool onEdge;

	private Landing landing;

	private float stillUntil;

	private ZNetView view;

	private Rigidbody body;

	private Character character;

	private ZSyncAnimation zanim;

	private MonsterAI mind;

	private Transform hull;

	private Rigidbody hullBody;

	private ZDOID hullId;

	private Vector3 seat;

	private Vector3 helm;

	private Vector3 local;

	private int index;

	private Vector3 railEnd;

	private bool towardRailEnd = true;

	private float born;

	private float nextLook;

	private float nextRole;

	private bool helmsman;

	private bool sitting;

	private bool helmKnown;

	private bool jumped;

	private bool hullSeen;

	private bool localSet;

	private bool decided;

	private Ship hullShip;

	private Place place;

	private DeckGrid grid;

	private Transform helmPoint;

	private string helmAnimation = "attach_chair";

	private Transform deck;

	private Rigidbody deckBody;

	private Ship deckShip;

	private bool away;

	private bool airborne;

	private Transform leapFrom;

	private Vector3 leapFromLocal;

	private Vector3 leapToLocal;

	private Vector3 leapFromWorld;

	private Ship leapShip;

	private DeckGrid leapGrid;

	private float leapStart;

	private float leapTime;

	private float leapHeight;

	private float nextPath;

	private float nextIgnore;

	private float nextGrid;

	private readonly HashSet<int> ignoredShips = new HashSet<int>();

	private static readonly AccessTools.FieldRef<Character, float> GroundTouch = AccessTools.FieldRefAccess<Character, float>("m_lastGroundTouch");

	private static readonly AccessTools.FieldRef<Character, float> AirHeight = AccessTools.FieldRefAccess<Character, float>("m_maxAirAltitude");

	private bool wandering;

	private bool wanderLogged;

	private Vector3 wanderTo;

	private Vector3 wanderDir;

	private float wanderUntil;

	private SeaCorsair corsair;

	private bool walkingToHelm;

	private bool leg;

	private float helmWalkUntil;

	private float shotSeen;

	private int pathAt;

	private float restUntil;

	private readonly List<Vector2> path = new List<Vector2>();

	private float knockedUntil;

	private bool OnRail
	{
		get
		{
			if (!away && railEnd != Vector3.zero)
			{
				return !view.GetZDO().GetBool(SeaNames.Key("leftRail"));
			}
			return false;
		}
	}

	internal static DeckPost OfAnimation(ZSyncAnimation z)
	{
		if (!(z != null) || !HeldAnimations.TryGetValue(z, out var value))
		{
			return null;
		}
		return value;
	}

	internal void Animate(bool forward, bool sideway, ref float value)
	{
		if (place == Place.Helm && !wandering)
		{
			value = 0f;
		}
		else if (forward || sideway)
		{
			Vector3 lhs = ((character != null) ? CurrentVelocity(character) : Vector3.zero);
			lhs.y = 0f;
			Vector3 vector = (forward ? transform.forward : transform.right);
			vector.y = 0f;
			value = ((vector.sqrMagnitude > 0.0001f) ? Vector3.Dot(lhs, vector.normalized) : 0f);
		}
	}

	internal static bool Steers(Character c, Vector3 requested, out Vector3 dir)
	{
		dir = Vector3.zero;
		DeckPost deckPost = Of(c);
		if (deckPost == null || !deckPost.enabled || deckPost.jumped || !deckPost.decided)
		{
			return false;
		}
		if (deckPost.wandering)
		{
			dir = deckPost.wanderDir;
		}
		else if (deckPost.place == Place.Brawl && !deckPost.airborne)
		{
			dir = deckPost.FightWay();
		}
		return true;
	}

	private bool OnMyDeck(Character target)
	{
		if (target == null || deck == null || grid == null || !grid.Ready)
		{
			return false;
		}
		Vector3 vector = deck.InverseTransformPoint(target.transform.position);
		if (grid.NearestWalkable(vector.x, vector.z, out var _, out var _, out var ry, out var dist) && dist < 1.8f)
		{
			return Mathf.Abs(vector.y - ry) < 2.5f;
		}
		return false;
	}

	private Vector3 FightWay()
	{
		if (mind == null || character == null || deck == null || grid == null || !grid.Ready || !localSet)
		{
			return Vector3.zero;
		}
		if (corsair != null && (corsair.Role == CorsairRole.Archer || corsair.Role == CorsairRole.Mage))
		{
			return Vector3.zero;
		}
		Character targetCreature = mind.GetTargetCreature();
		if (targetCreature == null || targetCreature.IsDead() || !OnMyDeck(targetCreature) || character.IsBlocking())
		{
			return Vector3.zero;
		}
		Vector3 want = targetCreature.transform.position - body.position;
		want.y = 0f;
		Humanoid humanoid = character as Humanoid;
		ItemDrop.ItemData itemData = ((humanoid != null) ? humanoid.GetCurrentWeapon() : null);
		float num = ((itemData != null) ? Mathf.Max(1.2f, itemData.m_shared.m_aiAttackRange * 0.8f) : 1.5f);
		if (want.magnitude <= num)
		{
			return Vector3.zero;
		}
		if (!BlockedAhead(want))
		{
			path.Clear();
			return want.normalized;
		}
		if (Time.time >= nextPath || pathAt >= path.Count)
		{
			nextPath = Time.time + 0.5f;
			pathAt = 0;
			Vector3 vector = deck.InverseTransformPoint(targetCreature.transform.position);
			if (!grid.Path(local.x, local.z, vector.x, vector.z, path))
			{
				path.Clear();
			}
		}
		while (pathAt < path.Count && Mathf.Sqrt((path[pathAt].x - local.x) * (path[pathAt].x - local.x) + (path[pathAt].y - local.z) * (path[pathAt].y - local.z)) < 0.5f)
		{
			pathAt++;
		}
		if (pathAt >= path.Count)
		{
			return want.normalized;
		}
		Vector3 vector2 = deck.TransformDirection(new Vector3(path[pathAt].x - local.x, 0f, path[pathAt].y - local.z));
		vector2.y = 0f;
		if (!(vector2.sqrMagnitude > 0.0001f))
		{
			return want.normalized;
		}
		return vector2.normalized;
	}

	internal static Ship DeckOf(Character c)
	{
		DeckPost deckPost = Of(c);
		if (!(deckPost != null) || !deckPost.enabled || deckPost.jumped || deckPost.airborne || !(deckPost.deck != null))
		{
			return null;
		}
		return deckPost.deckShip;
	}

	internal static bool Walking(Character c)
	{
		DeckPost deckPost = Of(c);
		if (deckPost != null && deckPost.enabled && !deckPost.jumped)
		{
			if (!deckPost.airborne)
			{
				if (deckPost.place == Place.Post || deckPost.place == Place.Brawl)
				{
					return deckPost.wandering;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private bool BlockedAhead(Vector3 want)
	{
		want.y = 0f;
		if (grid == null || !grid.Ready || deck == null || !localSet || want.sqrMagnitude < 0.0001f)
		{
			return false;
		}
		if (!grid.Walkable(local.x, local.z))
		{
			return false;
		}
		Vector3 vector = deck.InverseTransformDirection(want.normalized) * 0.35f;
		float x = local.x + vector.x;
		float z = local.z + vector.z;
		if (!grid.Walkable(x, z) && !grid.Walkable(x, local.z))
		{
			return !grid.Walkable(local.x, z);
		}
		return false;
	}

	internal static bool Faces(Character c, out Vector3 dir)
	{
		dir = Vector3.zero;
		DeckPost deckPost = Of(c);
		if (deckPost == null || !deckPost.enabled || deckPost.jumped || !deckPost.wandering)
		{
			return false;
		}
		dir = deckPost.wanderDir;
		return true;
	}

	internal static bool IsHeld(Character c)
	{
		if (c != null)
		{
			return Held.Contains(c);
		}
		return false;
	}

	internal static DeckPost Of(Character c)
	{
		if (!(c != null) || !Posts.TryGetValue(c, out var value))
		{
			return null;
		}
		return value;
	}

	internal void HoldStill(float seconds)
	{
		stillUntil = Time.time + seconds;
		StopWandering();
	}

	internal bool ReadyToThrow(Vector3 other)
	{
		if (airborne)
		{
			return false;
		}
		if (!gunwale || hull == null || hullShip == null || view == null || !view.IsValid() || !view.IsOwner() || !localSet)
		{
			return true;
		}
		if (!OnRail)
		{
			return place != Place.Post;
		}
		float x = hull.InverseTransformPoint(other).x;
		if (!(Mathf.Abs(x) <= PirateShip.HalfBeam(hullShip)))
		{
			return Mathf.Sign(x) == Mathf.Sign(local.x);
		}
		return true;
	}

	private bool Quarry(out Vector3 at, out Ship ofShip)
	{
		at = Vector3.zero;
		ofShip = null;
		float num = 202500f;
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (!(ship == null) && !(ship == hullShip) && !PirateShip.Is(ship) && ship.HasPlayerOnboard())
			{
				float sqrMagnitude = (ship.transform.position - body.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					at = ship.transform.position;
					ofShip = ship;
				}
			}
		}
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && allPlayer.IsSwimming())
			{
				float sqrMagnitude2 = (allPlayer.transform.position - body.position).sqrMagnitude;
				if (sqrMagnitude2 < num)
				{
					num = sqrMagnitude2;
					at = allPlayer.transform.position;
					ofShip = null;
				}
			}
		}
		return num < 202500f;
	}

	private bool PlayerOnMyHull()
	{
		ZDO zDO = ZDOMan.instance.GetZDO(hullId);
		if (zDO != null && zDO.GetInt(SeaNames.Key("fightbyplayer")) == 1)
		{
			return true;
		}
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer != null && !allPlayer.IsDead() && allPlayer.GetStandingOnShip() == hullShip)
			{
				return true;
			}
		}
		return false;
	}

	private bool Boarding()
	{
		ZDO zDO = ZDOMan.instance.GetZDO(hullId);
		if (zDO != null)
		{
			return zDO.GetInt(SeaNames.Key("style")) == 1;
		}
		return false;
	}

	private void TakeSlot(Vector3 from, Vector3 to)
	{
		seat = from;
		railEnd = to;
		towardRailEnd = true;
		ZDO zDO = view.GetZDO();
		zDO.Set(SeaNames.Key("seatx"), from.x);
		zDO.Set(SeaNames.Key("seaty"), from.y);
		zDO.Set(SeaNames.Key("seatz"), from.z);
		zDO.Set(SeaNames.Key("railEnd"), to);
		BeginLeap(hullShip, grid, (from + to) * 0.5f, Landing.Slot);
	}

	private void MindTheRail()
	{
		if (!gunwale || away || airborne || sitting || !localSet || hull == null || hullShip == null || deck != hull || grid == null || !grid.Ready || Time.time < stillUntil || view.GetZDO().GetLong(SeaNames.Key("boardAt"), 0L) != 0L)
		{
			return;
		}
		bool flag = PlayerOnMyHull();
		bool flag2 = Quarry(out var at, out var ofShip);
		float f = (flag2 ? hull.InverseTransformPoint(at).x : 0f);
		Vector3 start;
		Vector3 end;
		if (OnRail)
		{
			if (flag || place == Place.Helm)
			{
				if (grid.NearestWalkable(Mathf.Sign(local.x) * 0.7f, local.z * 0.45f, out var rx, out var rz, out var ry, out var dist) && dist < 2.5f && Mathf.Abs(rx) < 2.8f)
				{
					BeginLeap(hullShip, grid, new Vector3(rx, ry, rz), Landing.Deck);
				}
				else if (place == Place.Helm)
				{
					view.GetZDO().Set(SeaNames.Key("leftRail"), value: true);
				}
			}
			else
			{
				if (!flag2 || Mathf.Abs(f) <= PirateShip.HalfBeam(hullShip) || Mathf.Sign(f) == Mathf.Sign(local.x) || !Gunwale.Slot(hullShip, index, Boarding(), Mathf.Sign(f), out start, out end))
				{
					return;
				}
				if (corsair != null && (corsair.Role == CorsairRole.Archer || corsair.Role == CorsairRole.Mage))
				{
					Vector3 vector = hull.TransformPoint((start + end) * 0.5f);
					if (Vector3.Distance((ofShip != null && ofShip.m_floatCollider != null) ? ofShip.m_floatCollider.ClosestPoint(vector) : at, vector) > corsair.RangedReach())
					{
						return;
					}
				}
				TakeSlot(start, end);
			}
		}
		else if (place == Place.Post && !flag)
		{
			float side;
			if (flag2 && Mathf.Abs(f) > PirateShip.HalfBeam(hullShip))
			{
				side = Mathf.Sign(f);
			}
			else
			{
				side = ((local.x >= 0f) ? 1f : (-1f));
			}
			if (Gunwale.Slot(hullShip, index, Boarding(), side, out start, out end))
			{
				TakeSlot(start, end);
			}
		}
	}

	internal string Where()
	{
		return place.ToString() + (jumped ? ", jumped" : "");
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		body = GetComponent<Rigidbody>();
		character = GetComponent<Character>();
		zanim = GetComponent<ZSyncAnimation>();
		mind = GetComponent<MonsterAI>();
		corsair = GetComponent<SeaCorsair>();
		born = Time.time;
		if (character != null)
		{
			Posts[character] = this;
		}
	}

	private void Start()
	{
		if (view == null || !view.IsValid())
		{
			enabled = false;
			return;
		}
		ZDO zDO = view.GetZDO();
		hullId = zDO.GetZDOID(SeaNames.Key("hull"));
		if (hullId.IsNone())
		{
			enabled = false;
			return;
		}
		seat = new Vector3(zDO.GetFloat(SeaNames.Key("seatx")), zDO.GetFloat(SeaNames.Key("seaty"), 1.5f), zDO.GetFloat(SeaNames.Key("seatz")));
		index = zDO.GetInt(SeaNames.Key("seat"));
		helm = seat;
		railEnd = zDO.GetVec3(SeaNames.Key("railEnd"), Vector3.zero);
		gunwale = zDO.GetInt(SeaNames.Key("gunwale")) == 1 || railEnd != Vector3.zero;
	}

	private void OnDestroy()
	{
		if (character != null)
		{
			Held.Remove(character);
			Posts.Remove(character);
		}
		if (zanim != null)
		{
			HeldAnimations.Remove(zanim);
		}
		wandering = false;
	}

	private void Update()
	{
		if (!(view == null) && view.IsValid() && !(mind == null))
		{
			bool flag = view.GetZDO().GetInt(SeaNames.Key("seated")) == 1;
			if (mind.enabled == flag)
			{
				mind.enabled = !flag;
			}
		}
	}

	internal void Step(float dt)
	{
		if (!enabled || view == null || !view.IsValid() || !view.IsOwner() || body == null)
		{
			return;
		}
		if (character != null && character.IsDead())
		{
			LetGo();
		}
		else
		{
			if (jumped)
			{
				return;
			}
			if (Time.time >= nextIgnore)
			{
				nextIgnore = Time.time + 1f;
				IgnoreShips();
			}
			if (airborne)
			{
				Leap();
			}
			else
			{
				if (TryJump())
				{
					return;
				}
				if (deck == null)
				{
					if (away)
					{
						Free();
						return;
					}
					if (hull == null)
					{
						LookForHull();
						if (hull == null)
						{
							return;
						}
					}
					deck = hull;
					deckBody = hullBody;
					deckShip = hullShip;
					grid = null;
					localSet = false;
					view.GetZDO().Set(SeaNames.Key("off"), 0);
					BackOnHull();
				}
				if (hull != null)
				{
					LearnHelm();
				}
				if (!decided || Time.time >= nextRole)
				{
					nextRole = Time.time + 0.3f;
					Decide();
					MindTheRail();
					if (airborne)
					{
						return;
					}
				}
				if (place == Place.Helm && !OnRail && !NeedsWalkToHelm() && Time.time >= knockedUntil)
				{
					AtHelm(dt);
				}
				else
				{
					OnDeck(dt);
				}
			}
		}
	}

	private void IgnoreShips()
	{
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (ship == null || ignoredShips.Contains(ship.GetInstanceID()))
			{
				continue;
			}
			ignoredShips.Add(ship.GetInstanceID());
			Collider[] componentsInChildren2 = ship.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren2)
			{
				if (collider == null || collider.isTrigger)
				{
					continue;
				}
				Collider[] array = componentsInChildren;
				foreach (Collider collider2 in array)
				{
					if (collider2 != null && collider2 != collider)
					{
						Physics.IgnoreCollision(collider2, collider, ignore: true);
					}
				}
			}
		}
	}

	private void CollideAgain()
	{
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (ship == null || !ignoredShips.Contains(ship.GetInstanceID()))
			{
				continue;
			}
			Collider[] componentsInChildren2 = ship.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren2)
			{
				if (collider == null || collider.isTrigger)
				{
					continue;
				}
				Collider[] array = componentsInChildren;
				foreach (Collider collider2 in array)
				{
					if (collider2 != null && collider2 != collider)
					{
						Physics.IgnoreCollision(collider2, collider, ignore: false);
					}
				}
			}
		}
		ignoredShips.Clear();
	}

	private void Grounded()
	{
		if (!(character == null))
		{
			GroundTouch(character) = 0f;
			AirHeight(character) = transform.position.y;
		}
	}

	private bool NeedsWalkToHelm()
	{
		if (sitting || grid == null || !grid.Ready || hull == null)
		{
			return false;
		}
		Vector3 vector = ((helmPoint != null) ? helmPoint.position : hull.TransformPoint(helm));
		Vector3 position = body.position;
		return Mathf.Sqrt((position.x - vector.x) * (position.x - vector.x) + (position.z - vector.z) * (position.z - vector.z)) > 0.4f;
	}

	private void EnsureGrid()
	{
		if ((grid == null || !grid.Ready) && !(deck == null) && !(deckShip == null) && !(Time.time < nextGrid))
		{
			nextGrid = Time.time + 1f;
			grid = DeckGrid.For(deckShip, deck);
		}
	}

	private void BackOnHull()
	{
		nextGrid = 0f;
		EnsureGrid();
		if (grid != null && grid.Ready)
		{
			Vector3 vector = hull.InverseTransformPoint(body.position);
			if (!grid.Inside(vector.x, vector.z))
			{
				SeaLog.Limited("sea.crew.back", "pirates: " + Utils.GetPrefabName(gameObject) + " found his ship " + Vector3.Distance(body.position, hull.TransformPoint(seat)).ToString("0") + " m from his place: he is back in it.");
				local = seat;
				localSet = true;
				body.position = hull.TransformPoint(seat);
				body.linearVelocity = ((hullBody != null) ? hullBody.GetPointVelocity(body.position) : Vector3.zero);
			}
		}
	}

	private void LookForHull()
	{
		if (Time.time < nextLook)
		{
			return;
		}
		nextLook = Time.time + 0.7f;
		GameObject gameObject = ((hullId.IsNone() || ZNetScene.instance == null) ? null : ZNetScene.instance.FindInstance(hullId));
		if (gameObject != null)
		{
			hull = gameObject.transform;
			hullBody = gameObject.GetComponent<Rigidbody>();
			hullSeen = true;
			hullShip = gameObject.GetComponent<Ship>();
			ShipControlls componentInChildren = gameObject.GetComponentInChildren<ShipControlls>();
			helmPoint = ((componentInChildren != null) ? componentInChildren.m_attachPoint : null);
			if (componentInChildren != null && !string.IsNullOrEmpty(componentInChildren.m_attachAnimation))
			{
				helmAnimation = componentInChildren.m_attachAnimation;
			}
		}
		else if (hullSeen && ZDOMan.instance.GetZDO(hullId) == null)
		{
			Free();
		}
		else if (Time.time - born > 6f && (hullId.IsNone() || ZDOMan.instance.GetZDO(hullId) == null))
		{
			ZNetScene.instance.Destroy(base.gameObject);
		}
	}

	private void LearnHelm()
	{
		if (!helmKnown)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(hullId);
			if (zDO != null)
			{
				helm = new Vector3(zDO.GetFloat(SeaNames.Key("helmx"), seat.x), zDO.GetFloat(SeaNames.Key("helmy"), seat.y), zDO.GetFloat(SeaNames.Key("helmz"), seat.z));
				helmKnown = true;
			}
		}
	}

	private void Decide()
	{
		bool flag = away || FightOn();
		if (gunwale)
		{
			ZDO zDO = view.GetZDO();
			seat = new Vector3(zDO.GetFloat(SeaNames.Key("seatx"), seat.x), zDO.GetFloat(SeaNames.Key("seaty"), seat.y), zDO.GetFloat(SeaNames.Key("seatz"), seat.z));
			railEnd = zDO.GetVec3(SeaNames.Key("railEnd"), railEnd);
		}
		helmsman = !flag && FirstAlive();
		Place place = (helmsman ? Place.Helm : (flag ? Place.Brawl : Place.Post));
		if (decided && place == this.place)
		{
			return;
		}
		if (decided && this.place == Place.Helm && place != Place.Helm)
		{
			if (sitting)
			{
				Sit(down: false);
			}
			local = deck.InverseTransformPoint(body.position);
			localSet = true;
		}
		decided = true;
		this.place = place;
		if (character != null)
		{
			if (helmsman)
			{
				Held.Add(character);
			}
			else
			{
				Held.Remove(character);
			}
		}
		if (zanim != null)
		{
			HeldAnimations[zanim] = this;
		}
		if (this.place != Place.Post)
		{
			StopWandering();
		}
		walkingToHelm = false;
		leg = false;
		if (this.place == Place.Brawl)
		{
			SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " is in the brawl on the deck.");
		}
	}

	private void OnDeck(float dt)
	{
		EnsureGrid();
		if (!localSet)
		{
			local = deck.InverseTransformPoint(body.position);
			ref float y = ref local.y;
			float num;
			if (deck == hull && (railEnd == Vector3.zero || OnRail))
			{
				num = seat.y;
			}
			else
			{
				num = ((grid != null && grid.Ready) ? grid.Height(local.x, local.z, local.y) : local.y);
			}
			y = num;
			localSet = true;
		}
		if (place == Place.Helm && !OnRail)
		{
			UpdateHelmWalk();
		}
		else
		{
			UpdateWander();
		}
		Vector3 direction = Vector3.zero;
		if (character != null)
		{
			direction = CurrentVelocity(character);
		}
		direction.y = 0f;
		if (direction.sqrMagnitude > 64f)
		{
			direction = direction.normalized * 8f;
		}
		Vector3 vector = local;
		if (direction.sqrMagnitude > 0.01f)
		{
			Vector3 vector2 = deck.InverseTransformDirection(direction) * dt;
			vector.x += vector2.x;
			vector.z += vector2.z;
		}
		Vector3 vector3 = local;
		bool onRail = OnRail;
		if (onRail)
		{
			Vector3 vector4 = railEnd - seat;
			local = seat + vector4 * Mathf.Clamp01(Vector3.Dot(vector - seat, vector4) / vector4.sqrMagnitude);
		}
		else
		{
			local = Constrain(local, vector);
		}
		bool flag = (local - vector3).sqrMagnitude > 1E-06f;
		float target = (((!onRail & flag) && grid != null && grid.Ready) ? grid.Height(local.x, local.z, local.y) : local.y);
		local.y = Mathf.MoveTowards(local.y, target, 3f * dt);
		Vector3 vector5 = deck.TransformPoint(local);
		if (flag && PlayerInTheWay(vector5, deck.TransformPoint(vector3)))
		{
			local = vector3;
			vector5 = deck.TransformPoint(local);
			direction = Vector3.zero;
			StopWandering();
		}
		Vector3 vector6 = ((deckBody != null) ? deckBody.GetPointVelocity(vector5) : Vector3.zero);
		body.position = vector5;
		body.linearVelocity = new Vector3(vector6.x + direction.x, vector6.y, vector6.z + direction.z);
		body.useGravity = false;
		Grounded();
		if (!wandering)
		{
			if (deck == hull)
			{
				FaceTheEnemy();
			}
			TurnToTarget(dt);
		}
	}

	private void UpdateHelmWalk()
	{
		if (grid == null || !grid.Ready || character == null || hull == null)
		{
			StopWandering();
			return;
		}
		Vector3 vector = hull.InverseTransformPoint((helmPoint != null) ? helmPoint.position : hull.TransformPoint(helm));
		if (!walkingToHelm)
		{
			walkingToHelm = true;
			pathAt = 0;
			if (!grid.Path(local.x, local.z, vector.x, vector.z, path))
			{
				path.Clear();
			}
			float num = Mathf.Sqrt((vector.x - local.x) * (vector.x - local.x) + (vector.z - local.z) * (vector.z - local.z));
			helmWalkUntil = Time.time + 3f * (num + 2f) / Mathf.Max(0.5f, character.m_walkSpeed);
			SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " walks to the helm (" + num.ToString("0.0") + " m, " + path.Count + " steps on the planks).");
		}
		if (Time.time > helmWalkUntil)
		{
			local = new Vector3(vector.x, local.y, vector.z);
			StopWandering();
			return;
		}
		while (pathAt < path.Count && Mathf.Sqrt((path[pathAt].x - local.x) * (path[pathAt].x - local.x) + (path[pathAt].y - local.z) * (path[pathAt].y - local.z)) < 0.5f)
		{
			pathAt++;
		}
		Vector2 vector2 = ((pathAt < path.Count) ? path[pathAt] : new Vector2(vector.x, vector.z));
		Vector3 direction = new Vector3(vector2.x - local.x, 0f, vector2.y - local.z);
		if (direction.sqrMagnitude < 0.01f)
		{
			StopWandering();
			return;
		}
		Vector3 vector3 = hull.TransformDirection(direction);
		vector3.y = 0f;
		if (!(vector3.sqrMagnitude < 0.0001f))
		{
			wanderDir = vector3.normalized;
			wandering = true;
			character.SetRun(run: false);
			character.SetMoveDir(wanderDir);
			character.SetLookDir(wanderDir);
		}
	}

	private void TurnToTarget(float dt)
	{
		if (character == null || corsair == null || mind == null || body == null || jumped)
		{
			return;
		}
		Character targetCreature = mind.GetTargetCreature();
		if (!corsair.ShipAim(out var point))
		{
			if (targetCreature == null || targetCreature.IsDead())
			{
				return;
			}
			point = targetCreature.transform.position;
		}
		Vector3 vector = point - body.position;
		vector.y = 0f;
		if (!(vector.sqrMagnitude < 0.01f))
		{
			body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(vector.normalized, Vector3.up), character.m_turnSpeed * dt);
		}
	}

	private bool PlayerInTheWay(Vector3 to, Vector3 from)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !(Mathf.Abs(allPlayer.transform.position.y - to.y) > 1.5f))
			{
				float num = ((character != null) ? character.GetRadius() : 0.5f) + allPlayer.GetRadius() + 0.1f;
				Vector3 vector = allPlayer.transform.position - to;
				vector.y = 0f;
				Vector3 vector2 = allPlayer.transform.position - from;
				vector2.y = 0f;
				if (vector.magnitude < num && vector.magnitude < vector2.magnitude)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal void Knock()
	{
		if (enabled && !jumped)
		{
			knockedUntil = Time.time + 0.5f;
			if (sitting)
			{
				Sit(down: false);
			}
			walkingToHelm = false;
			StopWandering();
		}
	}

	private void StopWandering()
	{
		if (wandering)
		{
			wandering = false;
			if (character != null)
			{
				character.SetMoveDir(Vector3.zero);
			}
		}
	}

	private void UpdateWander()
	{
		int num;
		int num2;
		if ((OnRail || (grid != null && grid.Ready)) && character != null && !character.IsDead() && !character.InAttack())
		{
			num = ((mind != null) ? 1 : 0);
			if (num != 0)
			{
				num2 = ((place == Place.Post || OnRail) ? 1 : 0);
				goto IL_006b;
			}
		}
		else
		{
			num = 0;
		}
		num2 = 0;
		goto IL_006b;
		IL_006b:
		bool flag = (byte)num2 != 0;
		bool flag2 = false;
		if (num != 0 && corsair != null && (corsair.Role == CorsairRole.Archer || corsair.Role == CorsairRole.Mage) && (place == Place.Post || place == Place.Brawl))
		{
			Character targetCreature = mind.GetTargetCreature();
			if (targetCreature != null && !targetCreature.IsDead())
			{
				if (corsair.LastAction > shotSeen)
				{
					shotSeen = corsair.LastAction;
					leg = true;
				}
				flag2 = true;
				flag = leg;
			}
			else
			{
				leg = false;
				flag = place == Place.Post || OnRail;
			}
		}
		if (!flag || Time.time < stillUntil)
		{
			StopWandering();
			return;
		}
		Vector3 direction = new Vector3(wanderTo.x - local.x, 0f, wanderTo.z - local.z);
		if (wandering && (direction.magnitude < 0.5f || Time.time > wanderUntil))
		{
			StopWandering();
			if (flag2)
			{
				leg = false;
			}
			else
			{
				restUntil = Time.time + Random.Range(2f, 6f);
			}
			return;
		}
		if (!wandering)
		{
			if (!flag2 && Time.time < restUntil)
			{
				return;
			}
			float x;
			float z;
			if (OnRail)
			{
				Vector3 vector = (towardRailEnd ? railEnd : seat);
				if ((vector - local).sqrMagnitude < 0.64f)
				{
					towardRailEnd = !towardRailEnd;
					vector = (towardRailEnd ? railEnd : seat);
				}
				Vector3 vector2 = Vector3.MoveTowards(local, vector, flag2 ? 1.6f : 3f);
				x = vector2.x;
				z = vector2.z;
			}
			else if (!grid.RandomWalkableNear(local.x, local.z, 4f, out x, out z) && !grid.RandomWalkable(out x, out z))
			{
				StopWandering();
				return;
			}
			wanderTo = new Vector3(x, local.y, z);
			direction = new Vector3(x - local.x, 0f, z - local.z);
			wanderUntil = Time.time + 2f * direction.magnitude / Mathf.Max(0.5f, character.m_walkSpeed);
			if (direction.sqrMagnitude < 0.01f)
			{
				return;
			}
			if (flag2)
			{
				SeaLog.Limited("sea.crew.leg", "pirates: " + Utils.GetPrefabName(gameObject) + " walks a stretch of the deck (" + direction.magnitude.ToString("0.0") + " m) after his " + ((corsair.Role == CorsairRole.Mage) ? "cast" : "shot") + ", then aims again.");
			}
		}
		Vector3 vector3 = deck.TransformDirection(direction);
		vector3.y = 0f;
		if (vector3.sqrMagnitude < 0.0001f)
		{
			return;
		}
		wanderDir = vector3.normalized;
		if (!wandering)
		{
			wandering = true;
			if (!wanderLogged)
			{
				wanderLogged = true;
				SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " walks about the deck (on the ground " + character.IsOnGround() + ", standing on the ship " + (character.GetStandingOnShip() != null) + ").");
			}
		}
		character.SetRun(run: false);
		character.SetMoveDir(wanderDir);
		character.SetLookDir(wanderDir);
	}

	private Vector3 Constrain(Vector3 from, Vector3 want)
	{
		if (grid == null || !grid.Ready)
		{
			return want;
		}
		if (place == Place.Helm && pathAt >= path.Count)
		{
			return want;
		}
		if (grid.Walkable(want.x, want.z) || !grid.Walkable(from.x, from.z))
		{
			return want;
		}
		if (grid.Walkable(want.x, from.z))
		{
			return new Vector3(want.x, from.y, from.z);
		}
		if (grid.Walkable(from.x, want.z))
		{
			return new Vector3(from.x, from.y, want.z);
		}
		return from;
	}

	private void AtHelm(float dt)
	{
		StopWandering();
		walkingToHelm = false;
		Vector3 vector = hull.InverseTransformPoint((helmPoint != null) ? helmPoint.position : hull.TransformPoint(helm));
		Vector3 current = hull.InverseTransformPoint(body.position);
		float num = Mathf.Sqrt((current.x - vector.x) * (current.x - vector.x) + (current.z - vector.z) * (current.z - vector.z));
		Vector3 position = vector;
		bool flag = true;
		if (num > (sitting ? 1f : 0.4f))
		{
			EnsureGrid();
			if (grid != null && grid.Ready && !grid.Inside(current.x, current.z))
			{
				SeaLog.Limited("sea.helm.out", "pirates: " + Utils.GetPrefabName(gameObject) + " was outside his ship, " + num.ToString("0") + " m from the helm (seated " + sitting + ", hull speed " + ((hullBody != null) ? hullBody.linearVelocity.magnitude.ToString("0.0") : "?") + " m/s): he is back in his seat.");
			}
			else
			{
				if (sitting)
				{
					SeaLog.Limited("sea.helm.far", "pirates: " + Utils.GetPrefabName(gameObject) + " is " + num.ToString("0.0") + " m from the helm while seated (hull speed " + ((hullBody != null) ? hullBody.linearVelocity.magnitude.ToString("0.0") : "?") + " m/s, deck map " + ((grid != null && grid.Ready) ? "ready" : "not ready") + ", knocked " + (Time.time < knockedUntil) + ").");
				}
				position = Vector3.MoveTowards(current, vector, 2.2f * dt);
				flag = false;
			}
		}
		local = position;
		localSet = true;
		Vector3 vector2 = hull.TransformPoint(position);
		body.position = vector2;
		body.linearVelocity = ((hullBody != null) ? hullBody.GetPointVelocity(vector2) : Vector3.zero);
		body.useGravity = false;
		Grounded();
		if (flag && helmPoint != null)
		{
			body.rotation = helmPoint.rotation;
			transform.rotation = helmPoint.rotation;
			if (character != null)
			{
				character.SetLookDir(SeaWater.Flat(helmPoint.forward));
			}
		}
		Sit(flag);
	}

	private void FaceTheEnemy()
	{
		if (character == null || mind == null || !mind.enabled || hull == null || jumped || mind.GetTargetCreature() != null)
		{
			return;
		}
		PirateShip component = hull.GetComponent<PirateShip>();
		if (!(component == null) && component.PreyAt(out var at))
		{
			Vector3 vector = at - body.position;
			vector.y = 0f;
			if (!(vector.sqrMagnitude < 1f))
			{
				character.SetLookDir(vector.normalized);
			}
		}
	}

	private bool FightOn()
	{
		ZDO zDO = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(hullId) : null);
		if (zDO != null)
		{
			return zDO.GetInt(SeaNames.Key("fight")) == 1;
		}
		return false;
	}

	private void LateUpdate()
	{
		if (jumped || view == null || !view.IsValid() || !view.IsOwner())
		{
			return;
		}
		if (airborne)
		{
			transform.position = LeapPoint();
		}
		else
		{
			if (deck == null || !decided)
			{
				return;
			}
			if (place == Place.Helm && !wandering && Time.time >= knockedUntil)
			{
				if (sitting && helmPoint != null)
				{
					transform.position = helmPoint.position;
					transform.rotation = helmPoint.rotation;
				}
			}
			else if (localSet)
			{
				transform.position = deck.TransformPoint(local);
			}
		}
	}

	private void LetGo()
	{
		if (character != null)
		{
			Held.Remove(character);
		}
		if (zanim != null)
		{
			HeldAnimations.Remove(zanim);
		}
		if (sitting)
		{
			Sit(down: false);
		}
		enabled = false;
	}

	private void Free()
	{
		if (character != null)
		{
			Held.Remove(character);
		}
		if (zanim != null)
		{
			HeldAnimations.Remove(zanim);
		}
		Sit(down: false);
		body.useGravity = true;
		view.GetZDO().Set(SeaNames.Key("seated"), 0);
		if (mind != null)
		{
			mind.enabled = true;
		}
		hull = null;
		hullBody = null;
		deck = null;
		deckBody = null;
		deckShip = null;
		jumped = true;
		airborne = false;
		wandering = false;
		view.GetZDO().Set(SeaNames.Key("off"), 1);
		CollideAgain();
		SeaLog.Info("pirates: the ship is gone, " + Utils.GetPrefabName(gameObject) + " is in the sea.");
	}

	private bool TryJump()
	{
		ZDO zDO = view.GetZDO();
		long num = zDO.GetLong(SeaNames.Key("boardAt"), 0L);
		if (num == 0L || ZNet.instance == null || ZNet.instance.GetTime().Ticks < num)
		{
			return false;
		}
		ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("prey"));
		GameObject gameObject = ((zDOID.IsNone() || ZNetScene.instance == null) ? null : ZNetScene.instance.FindInstance(zDOID));
		Ship ship = ((gameObject != null) ? gameObject.GetComponent<Ship>() : null);
		if (ship == null || gameObject.transform == deck)
		{
			zDO.Set(SeaNames.Key("boardAt"), 0L);
			onEdge = false;
			return false;
		}
		DeckGrid deckGrid = DeckGrid.For(ship, gameObject.transform);
		if (deckGrid == null || !deckGrid.Ready)
		{
			zDO.Set(SeaNames.Key("boardAt"), 0L);
			SeaLog.Warn("boarding: no deck map for " + Utils.GetPrefabName(gameObject) + ": nobody jumps there.");
			return false;
		}
		if (!onEdge && deck != null && deckShip != null)
		{
			EnsureGrid();
			float num2 = ((deck.InverseTransformPoint(gameObject.transform.position).x >= 0f) ? 1f : (-1f));
			Vector3 vector = deck.InverseTransformPoint(body.position);
			if ((!OnRail || !(deck == hull) || Mathf.Sign(vector.x) != num2) && grid != null && grid.Ready && (Gunwale.Point(deckShip, num2, vector.z, out var point) || Gunwale.Point(deckShip, num2, 0f, out point)))
			{
				BeginLeap(deckShip, grid, point, Landing.Edge);
				return true;
			}
		}
		if (!deckGrid.RandomWalkableNear(0f, 0f, 3.5f, out var x, out var z) && !deckGrid.RandomWalkable(out x, out z))
		{
			zDO.Set(SeaNames.Key("boardAt"), 0L);
			return false;
		}
		zDO.Set(SeaNames.Key("boardAt"), 0L);
		BeginLeap(ship, deckGrid, new Vector3(x, deckGrid.Height(x, z, 1f), z), Landing.Deck);
		zDO.Set(SeaNames.Key("boarded"), 1);
		zDO.Set(SeaNames.Key("off"), 1);
		return true;
	}

	private void BeginLeap(Ship to, DeckGrid map, Vector3 target, Landing end)
	{
		leapShip = to;
		leapGrid = map;
		landing = end;
		onEdge = false;
		leapToLocal = target + Vector3.up * 0.03f;
		leapFrom = deck;
		leapFromWorld = body.position;
		leapFromLocal = ((deck != null) ? deck.InverseTransformPoint(body.position) : Vector3.zero);
		Vector3 vector = to.transform.TransformPoint(leapToLocal) - body.position;
		vector.y = 0f;
		leapTime = Mathf.Clamp(vector.magnitude / 6.5f, 0.55f, 1.2f);
		leapHeight = Mathf.Clamp(1.35f + vector.magnitude * 0.08f, 1.35f, 2.4f);
		leapStart = Time.time;
		airborne = true;
		StopWandering();
		walkingToHelm = false;
		path.Clear();
		if (character != null)
		{
			Held.Remove(character);
		}
		if (sitting)
		{
			Sit(down: false);
		}
		if (zanim != null)
		{
			zanim.SetTrigger("jump");
		}
		if (mind != null)
		{
			mind.enabled = true;
		}
		if (vector.sqrMagnitude > 0.01f && character != null)
		{
			character.SetLookDir(vector.normalized);
		}
		SeaLog.Info("boarding: " + Utils.GetPrefabName(gameObject) + " jumps " + vector.magnitude.ToString("0.0") + " m onto " + Utils.GetPrefabName(to.gameObject) + ".");
	}

	private Vector3 LeapPoint()
	{
		if (leapShip == null)
		{
			return transform.position;
		}
		float num = Mathf.Clamp01((Time.time - leapStart) / leapTime);
		Vector3 a = ((leapFrom != null) ? leapFrom.TransformPoint(leapFromLocal) : leapFromWorld);
		Vector3 b = leapShip.transform.TransformPoint(leapToLocal);
		return Vector3.Lerp(a, b, num * num * (3f - 2f * num)) + Vector3.up * (4f * leapHeight * num * (1f - num));
	}

	private void Leap()
	{
		if (leapShip == null)
		{
			airborne = false;
			if (deck == null)
			{
				Free();
			}
			return;
		}
		Vector3 vector = LeapPoint();
		Rigidbody component = leapShip.GetComponent<Rigidbody>();
		body.position = vector;
		transform.position = vector;
		body.linearVelocity = ((component != null) ? component.GetPointVelocity(vector) : Vector3.zero);
		body.useGravity = false;
		if (!(Time.time - leapStart < leapTime))
		{
			airborne = false;
			deck = leapShip.transform;
			deckShip = leapShip;
			deckBody = component;
			grid = leapGrid;
			away = hull == null || deck != hull;
			if (!away && railEnd != Vector3.zero)
			{
				view.GetZDO().Set(SeaNames.Key("leftRail"), landing != Landing.Slot);
			}
			onEdge = landing == Landing.Edge;
			view.GetZDO().Set(SeaNames.Key("off"), away ? 1 : 0);
			local = leapToLocal;
			localSet = true;
			decided = false;
			SeaLog.Info("boarding: " + Utils.GetPrefabName(gameObject) + " landed on " + (away ? ("the deck of " + Utils.GetPrefabName(leapShip.gameObject)) : "his own deck") + ".");
		}
	}

	private bool FirstAlive()
	{
		ZDO zDO = ZDOMan.instance.GetZDO(hullId);
		if (zDO == null)
		{
			return index == 0;
		}
		for (int i = 0; i < index && i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (!zDOID.IsNone())
			{
				ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
				if (zDO2 != null && zDO2.GetFloat(ZDOVars.s_health, 1f) > 0f && zDO2.GetInt(SeaNames.Key("off")) != 1)
				{
					return false;
				}
			}
		}
		return true;
	}

	private void Sit(bool down)
	{
		if (down != sitting)
		{
			sitting = down;
			view.GetZDO().Set(SeaNames.Key("seated"), down ? 1 : 0);
			if (zanim != null)
			{
				zanim.SetBool(helmAnimation, down);
			}
		}
	}
}
