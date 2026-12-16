using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Sea;

public sealed class PirateShip : MonoBehaviour
{
	private enum Mode
	{
		Hunt,
		Backoff,
		Alongside,
		Lost,
		Hook,
		Away,
		Circle
	}

	private static readonly FieldInfo FSpeed = AccessTools.Field(typeof(Ship), "m_speed");

	private static readonly FieldInfo FRudder = AccessTools.Field(typeof(Ship), "m_rudderValue");

	private static readonly Action<Ship, float> UpdateControls = Bind(typeof(Action<Ship, float>), "UpdateControlls", new Type[1] { typeof(float) }) as Action<Ship, float>;

	private static readonly Action<Ship, float, bool> UpdateSail = Bind(typeof(Action<Ship, float, bool>), "UpdateSail", new Type[2]
	{
		typeof(float),
		typeof(bool)
	}) as Action<Ship, float, bool>;

	private static readonly Action<Ship, float, bool> UpdateRudder = Bind(typeof(Action<Ship, float, bool>), "UpdateRudder", new Type[2]
	{
		typeof(float),
		typeof(bool)
	}) as Action<Ship, float, bool>;

	internal static readonly List<PirateShip> All = new List<PirateShip>();

	private Ship ship;

	private ZNetView view;

	private Rigidbody body;

	private WearNTear wear;

	private HullProfile profile;

	private int tier;

	private bool alongsideFirst;

	private bool circling;

	private Mode mode;

	private float modeSince;

	private float nextThink;

	private float nextRelease;

	private float lastHit = -99f;

	private float idleSince = -1f;

	private int rams;

	private Ship prey;

	private Vector3 wantDir = Vector3.forward;

	private Ship.Speed wantSail = Ship.Speed.Half;

	private float rudderValue;

	private bool rowing;

	private Vector3 sailForce;

	private Vector3 sailVelocity;

	private float alive = 1f;

	private bool manned = true;

	private bool boarded;

	private Ship boardedPrey;

	private Ship.Speed sailSet = Ship.Speed.Half;

	private const float HookReach = 8f;

	private const float HookSnap = 11f;

	private const float HookPull = 6f;

	private const float HookLock = 6f;

	private const float HookRetry = 10f;

	private Ship hookPrey;

	private float hookPullStart;

	private float hookRetryAt;

	private float hookSide;

	private float hookLat0;

	private float hookStart;

	private float hookLen0;

	private float nextStatus;

	private bool hookThrown;

	private bool hookLanded;

	private bool hookLocked;

	private bool ropeReal;

	private bool counter;

	private bool counterSet;

	private LineConnect lineConnect;

	private float hookSlackMax = 0.3f;

	private bool tied;

	private const float TiedDecel = 1.5f;

	private const float ParallelMax = 10f;

	private const float ParallelTurnRate = 0.12f;

	private const float ParallelTurnGain = 0.8f;

	private const float RowingRudderMax = 0.5f;

	private Vector3 diagEndVelocity;

	private Vector3 diagOwnDv;

	private Vector3 diagUnexplained;

	private bool diagHaveEnd;

	private float diagWindowEnd;

	private float diagNextLog;

	private float diagNextWait;

	private int diagLines;

	private readonly List<string> diagTouches = new List<string>();

	private float diagTouchImpulse;

	private Transform anchor;

	private const string AnchorName = "SeaHarpoonAnchor";

	private Vector3 hookLocal;

	private Vector3 hookMine;

	private GameObject hookSpear;

	private string trimText = "";

	private LineRenderer rope;

	private static Material ropeMaterial;

	internal static readonly List<PirateShip> Hulls = new List<PirateShip>();

	private const float Guard = 30f;

	private static readonly Func<Ship, bool> Controlled = AccessTools.MethodDelegate<Func<Ship, bool>>(AccessTools.Method(typeof(Ship), "HaveControllingPlayer"));

	private const float DeadFor = 2f;

	private float deadSince = -1f;

	private const float Look = 30f;

	private const float Shallow = 2f;

	private const int TurnStep = 15;

	private const int TurnMost = 90;

	private Vector3 steerDir = Vector3.forward;

	private static int solidMask;

	private float nextAvoidLog;

	private float deckEmptySince = -1f;

	private int eventIndex;

	private Vector3 start;

	private Vector3 heardAt;

	private bool aware;

	private bool hunter;

	private float born;

	private float heardUntil;

	private float crewHealth = -1f;

	private const float RoamRing = 60f;

	private const float RoamCircle = 45f;

	private const float Searches = 50f;

	private Player swimmer;

	private const float SwimmerStop = 12f;

	private const float OnOrbit = 1.3f;

	private int orbit;

	private bool onOrbit;

	private string circleText = "";

	private float huntCommitUntil;

	private static readonly AccessTools.FieldRef<Projectile, bool> DidHit = AccessTools.FieldRefAccess<Projectile, bool>("m_didHit");

	private static readonly AccessTools.FieldRef<Projectile, GameObject> AttachParentField = AccessTools.FieldRefAccess<Projectile, GameObject>("m_attachParent");

	private float hookHitSeen = -1f;

	private float hookArriveAt;

	internal static readonly Dictionary<Projectile, Ship> HarpoonShip = new Dictionary<Projectile, Ship>();

	private const float HullGap = 0.2f;

	private const float HullGapDone = 0.5f;

	private static readonly Dictionary<string, float> Widths = new Dictionary<string, float>();

	private Vector3 hookRight;

	private Vector3 hookLeft;

	private bool hasRight;

	private bool hasLeft;

	private float nextFollow;

	private readonly Dictionary<ZDOID, float> followOrdered = new Dictionary<ZDOID, float>();

	internal bool Owner
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return view.IsOwner();
			}
			return false;
		}
	}

	internal bool CrewAlive
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return Alive() > 0f;
			}
			return false;
		}
	}

	internal bool Taken
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return view.GetZDO().GetInt(SeaKeys.Captured) == 1;
			}
			return false;
		}
	}

	private bool Free
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return view.GetZDO().GetInt(SeaKeys.Free) == 1;
			}
			return false;
		}
	}

	internal bool Yielded
	{
		get
		{
			if (!Free)
			{
				return Controlled(ship);
			}
			return true;
		}
	}

	internal Player Swimmer => swimmer;

	private static string WreckedRpc => SeaNames.Key("wrecked");

	private static Delegate Bind(Type type, string method, Type[] args)
	{
		MethodInfo methodInfo = AccessTools.Method(typeof(Ship), method, args);
		if (!(methodInfo == null))
		{
			return Delegate.CreateDelegate(type, methodInfo);
		}
		return null;
	}

	internal bool PreyAt(out Vector3 at)
	{
		at = Vector3.zero;
		if (swimmer != null)
		{
			at = swimmer.transform.position;
			return true;
		}
		Ship ship = ((mode == Mode.Hook && hookPrey != null) ? hookPrey : prey);
		if (ship == null)
		{
			return false;
		}
		at = ship.transform.position;
		return true;
	}

	private void PlaceAnchor(Vector3 local)
	{
		if (anchor == null)
		{
			GameObject gameObject = new GameObject("SeaHarpoonAnchor");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			anchor = gameObject.transform;
		}
		anchor.localPosition = local;
	}

	private void KeepAnchor()
	{
		ZDO zDO = ((view != null && view.IsValid()) ? view.GetZDO() : null);
		if (zDO != null && !zDO.GetZDOID(SeaNames.Key("hookprey")).IsNone())
		{
			PlaceAnchor(new Vector3(zDO.GetFloat(SeaNames.Key("minex")), zDO.GetFloat(SeaNames.Key("miney"), 1f), zDO.GetFloat(SeaNames.Key("minez"))));
		}
	}

	internal string Status()
	{
		return Utils.GetPrefabName(gameObject) + " tier " + tier + ": " + mode.ToString() + ((prey != null) ? (" after " + Utils.GetPrefabName(prey.gameObject)) : ", no prey") + ", crew " + Mathf.RoundToInt(alive * 100f) + "%, rams " + rams + ", sail " + sailSet.ToString() + ", rudder " + rudderValue.ToString("0.00") + ", " + ((body != null) ? body.linearVelocity.magnitude.ToString("0.0") : "?") + " m/s, wind " + ((EnvMan.instance != null) ? EnvMan.instance.GetWindIntensity().ToString("0.00") : "?") + ", " + trimText + (circling ? (", " + circleText) : "") + (manned ? "" : ", NOBODY AT THE HELM");
	}

	private void Awake()
	{
		ship = GetComponent<Ship>();
		view = GetComponent<ZNetView>();
		body = GetComponent<Rigidbody>();
		wear = GetComponent<WearNTear>();
		ZDO zDO = ((view != null) ? view.GetZDO() : null);
		tier = zDO?.GetInt(SeaNames.Key("tier"), 1) ?? 1;
		int num = zDO?.GetInt(SeaNames.Key("style")) ?? 0;
		alongsideFirst = num == 1;
		circling = num == 2;
		string prefabName = Utils.GetPrefabName(gameObject);
		profile = HullProfile.Named(prefabName);
		mode = (circling ? Mode.Circle : (alongsideFirst ? Mode.Alongside : Mode.Hunt));
		modeSince = Time.time;
		Hulls.Add(this);
		if (!Free)
		{
			All.Add(this);
			SeaStraumr.Ensure();
			SeaDiag.Ensure();
		}
		eventIndex = zDO?.GetInt(SeaKeys.Event) ?? 0;
		start = zDO?.GetVec3(SeaKeys.Start, transform.position) ?? transform.position;
		aware = zDO != null && zDO.GetInt(SeaNames.Key("aware")) == 1;
		hunter = zDO != null && zDO.GetInt(SeaNames.Key("hunter")) == 1;
		born = Time.time;
		if (wear != null)
		{
			wear.m_onDestroyed = (Action)Delegate.Combine(wear.m_onDestroyed, new Action(OnHullDestroyed));
		}
		if (view != null && view.IsValid())
		{
			view.Register<ZDOID>(WreckedRpc, PreyWrecked);
		}
	}

	private bool Fight()
	{
		if (view != null && view.IsValid())
		{
			return view.GetZDO().GetInt(SeaNames.Key("fight")) == 1;
		}
		return false;
	}

	private void OnDestroy()
	{
		All.Remove(this);
		Hulls.Remove(this);
		SeaWreckWatch.HullGone(transform.position);
		try
		{
			if (hookSpear != null && ZNetScene.instance != null)
			{
				ZNetScene.instance.Destroy(hookSpear);
			}
		}
		catch (Exception)
		{
		}
	}

	internal static bool Is(Ship ship)
	{
		if (ship == null)
		{
			return false;
		}
		ZNetView component = ship.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && component.GetZDO().GetInt(SeaNames.Key("pirate")) == 1)
		{
			return component.GetZDO().GetInt(SeaKeys.Free) != 1;
		}
		return false;
	}

	internal static bool Guarded(Ship ship)
	{
		if (!HasMark(ship) || ZDOMan.instance == null)
		{
			return false;
		}
		ZDO zDO = ship.GetComponent<ZNetView>().GetZDO();
		BoxCollider floatCollider = ship.m_floatCollider;
		Vector3 b = ((floatCollider != null) ? floatCollider.transform.TransformPoint(floatCollider.center) : ship.transform.position);
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (zDOID.IsNone())
			{
				continue;
			}
			ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
			if (zDO2 != null && !(zDO2.GetFloat(ZDOVars.s_health, 1f) <= 0f))
			{
				GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zDOID) : null);
				if (Vector3.Distance((gameObject != null) ? gameObject.transform.position : zDO2.GetPosition(), b) <= 30f)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static bool HasMark(Ship ship)
	{
		ZNetView zNetView = ((ship != null) ? ship.GetComponent<ZNetView>() : null);
		if (zNetView != null && zNetView.IsValid())
		{
			return zNetView.GetZDO().GetInt(SeaNames.Key("pirate")) == 1;
		}
		return false;
	}

	private bool CrewAboard()
	{
		ZDO zDO = view.GetZDO();
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (!zDOID.IsNone())
			{
				ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
				if (zDO2 != null && zDO2.GetFloat(ZDOVars.s_health, 1f) > 0f && zDO2.GetInt(SeaNames.Key("off")) != 1)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void Take(string why)
	{
		if (Taken)
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		zDO.Set(SeaKeys.Captured, 1);
		zDO.Persistent = true;
		zDO.Set(SeaKeys.Event, 0);
		zDO.Set(SeaKeys.Return, 0);
		eventIndex = 0;
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			ZDO zDO2 = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
			if (zDO2 != null && zDO2.IsOwner())
			{
				zDO2.Persistent = true;
			}
		}
		SeaEventNet.Captured(zDO.m_uid);
		SeaLog.Info("pirates: the " + Utils.GetPrefabName(gameObject) + " is taken (" + why + "): she stays while a player is within " + 1000f.ToString("0") + " m.");
	}

	private void Capture()
	{
		DropHook();
		ZDO zDO = view.GetZDO();
		zDO.Set(SeaNames.Key("fight"), 0);
		zDO.Set(SeaNames.Key("aware"), 0);
		if (!Controlled(ship))
		{
			sailSet = Ship.Speed.Stop;
			rudderValue = 0f;
			FSpeed.SetValue(ship, Ship.Speed.Stop);
			FRudder.SetValue(ship, 0f);
		}
		Take("the whole crew is dead");
		zDO.Set(SeaKeys.Free, 1);
		DropContractCargo();
	}

	internal bool Step(float dt)
	{
		if (ship == null || body == null || ship.m_floatCollider == null)
		{
			return true;
		}
		bool owner = Owner;
		if (owner)
		{
			DiagBegin(dt);
			if (manned)
			{
				sailSet = wantSail;
				float num = Vector3.SignedAngle(SeaWater.Flat(ship.transform.forward), steerDir, Vector3.up);
				float num2 = ((sailSet == Ship.Speed.Slow) ? 0.5f : 1f);
				rudderValue = Mathf.MoveTowards(target: Mathf.Clamp(num / 45f, 0f - num2, num2), current: rudderValue, maxDelta: ship.m_rudderSpeed * Mathf.Lerp(0.5f, 1f, Mathf.Abs(rudderValue)) * dt);
			}
			bool flag = Fight();
			bool flag2 = !manned;
			bool flag3 = mode == Mode.Hook && hookLocked;
			if (tied | flag | flag2 | flag3)
			{
				sailSet = Ship.Speed.Stop;
			}
			if (tied | flag | flag2 | flag3)
			{
				rudderValue = Mathf.MoveTowards(rudderValue, 0f, ship.m_rudderSpeed * dt);
			}
			if (flag | flag2)
			{
				LoseWay(body, dt);
			}
			FSpeed.SetValue(ship, sailSet);
			FRudder.SetValue(ship, rudderValue);
		}
		if (UpdateControls != null)
		{
			UpdateControls(ship, dt);
		}
		if (UpdateSail != null)
		{
			UpdateSail(ship, dt, arg3: false);
		}
		if (UpdateRudder != null)
		{
			UpdateRudder(ship, dt, sailSet == Ship.Speed.Slow);
		}
		if (!owner)
		{
			DrawMine(dt);
			return true;
		}
		Float(dt);
		if (mode == Mode.Hook)
		{
			HookTick(dt);
		}
		DiagEnd(dt);
		return true;
	}

	private void DiagBegin(float dt)
	{
		if (SeaDiag.Paused || !diagHaveEnd)
		{
			diagOwnDv = Vector3.zero;
			return;
		}
		Vector3 vector = (body.useGravity ? (Physics.gravity * dt) : Vector3.zero);
		diagUnexplained += body.linearVelocity - diagEndVelocity - diagOwnDv - vector;
		diagOwnDv = Vector3.zero;
	}

	private void DiagEnd(float dt)
	{
		if (SeaDiag.Paused)
		{
			return;
		}
		diagEndVelocity = body.linearVelocity;
		diagHaveEnd = true;
		if (!(Time.time < diagWindowEnd))
		{
			diagWindowEnd = Time.time + 0.5f;
			Vector3 direction = diagUnexplained;
			diagUnexplained = Vector3.zero;
			float num = diagTouchImpulse;
			string text = ((diagTouches.Count > 0) ? string.Join("; ", diagTouches.ToArray()) : "nothing touched the hull");
			diagTouches.Clear();
			diagTouchImpulse = 0f;
			if (diagLines < 120 && !(Time.time < diagNextLog) && (!(new Vector3(direction.x, 0f, direction.z).magnitude < 1f) || !(Mathf.Abs(direction.y) < 3f)))
			{
				diagNextLog = Time.time + 1f;
				diagLines++;
				Vector3 vector = ship.transform.InverseTransformDirection(direction);
				SeaLog.Info("diag PUSH: " + Utils.GetPrefabName(gameObject) + " " + mode.ToString() + (manned ? "" : ", nobody at the helm") + (Fight() ? ", fight" : "") + (tied ? ", tied" : "") + " | velocity gained that nothing of ours explains in 0.5 s: along " + vector.z.ToString("0.00") + ", side " + vector.x.ToString("0.00") + ", up " + direction.y.ToString("0.00") + " m/s | hull " + body.linearVelocity.magnitude.ToString("0.0") + " m/s | strongest touch " + num.ToString("0") + " Ns | touched: " + text);
			}
		}
	}

	private void DiagTouch(Collision c)
	{
		if (!SeaDiag.Paused && c != null && !(c.collider == null))
		{
			float magnitude = c.impulse.magnitude;
			if (magnitude > diagTouchImpulse)
			{
				diagTouchImpulse = magnitude;
			}
			if (!(magnitude < 50f) && diagTouches.Count < 4)
			{
				Collider collider = c.collider;
				string text = ((collider.attachedRigidbody != null) ? collider.attachedRigidbody.name : "no body");
				diagTouches.Add(collider.name + " L" + LayerMask.LayerToName(collider.gameObject.layer) + " of " + text + " " + magnitude.ToString("0") + " Ns, relative speed " + c.relativeVelocity.magnitude.ToString("0.0"));
			}
		}
	}

	private void OnCollisionStay(Collision c)
	{
		DiagTouch(c);
	}

	internal string DiagText()
	{
		Ship ship = ((mode == Mode.Hook && hookPrey != null) ? hookPrey : prey);
		if (ship == null)
		{
			return "no prey";
		}
		Vector3 to = ship.transform.position - transform.position;
		to.y = 0f;
		float num = Vector3.SignedAngle(SeaWater.Flat(this.ship.transform.forward), to, Vector3.up);
		float num2 = Vector3.SignedAngle(SeaWater.Flat(this.ship.transform.forward), wantDir, Vector3.up);
		return "prey " + to.magnitude.ToString("0") + " m, bearing " + num.ToString("0") + " deg, helm wants " + num2.ToString("0") + " deg, keels " + HullAngle(ship).ToString("0") + " deg off parallel, gap " + Gap(ship).ToString("0.0") + " m";
	}

	private float HullAngle(Ship other)
	{
		float num = Vector3.Angle(SeaWater.Flat(ship.transform.forward), SeaWater.Flat(other.transform.forward));
		return Mathf.Min(num, 180f - num);
	}

	private void Float(float dt)
	{
		BoxCollider floatCollider = ship.m_floatCollider;
		Vector3 worldCenterOfMass = body.worldCenterOfMass;
		Transform transform = floatCollider.transform;
		Vector3 size = floatCollider.size;
		Vector3 position = transform.position;
		Vector3 forward = transform.forward;
		Vector3 right = transform.right;
		Vector3 vector = position + forward * size.z / 2f;
		Vector3 vector2 = position - forward * size.z / 2f;
		Vector3 vector3 = position - right * size.x / 2f;
		Vector3 vector4 = position + right * size.x / 2f;
		float num = Water(worldCenterOfMass);
		float num2 = Water(vector3);
		float num3 = Water(vector4);
		float num4 = Water(vector);
		float num5 = Water(vector2);
		if (num < -5000f)
		{
			return;
		}
		float num6 = (num + num2 + num3 + num4 + num5) / 5f;
		float num7 = worldCenterOfMass.y - num6 - ship.m_waterLevelOffset;
		if (!(num7 > ship.m_disableLevel))
		{
			body.WakeUp();
			float num8 = dt * 50f;
			float num9 = Mathf.Clamp01(Mathf.Abs(num7) / Mathf.Max(0.01f, ship.m_forceDistance));
			body.AddForceAtPosition(Vector3.up * (ship.m_force * num9) * (body.mass * num8), worldCenterOfMass, ForceMode.Impulse);
			diagOwnDv += Vector3.up * (ship.m_force * num9 * num8);
			Vector3 vector5 = body.linearVelocity;
			Vector3 right2 = ship.transform.right;
			Vector3 forward2 = ship.transform.forward;
			float num10 = Vector3.Dot(vector5, forward2);
			float num11 = Vector3.Dot(vector5, right2);
			float value = vector5.y * vector5.y * Mathf.Sign(vector5.y) * ship.m_damping * num9;
			float value2 = num10 * num10 * Mathf.Sign(num10) * ship.m_dampingForward * num9;
			float value3 = num11 * num11 * Mathf.Sign(num11) * ship.m_dampingSideway * num9;
			vector5.y -= Mathf.Clamp(value, -1f, 1f);
			vector5 -= forward2 * Mathf.Clamp(value2, -1f, 1f);
			vector5 -= right2 * Mathf.Clamp(value3, -1f, 1f);
			if (vector5.magnitude > body.linearVelocity.magnitude)
			{
				vector5 = vector5.normalized * body.linearVelocity.magnitude;
			}
			body.linearVelocity = vector5;
			body.angularVelocity -= body.angularVelocity * (ship.m_angularDamping * num9);
			float num12 = Corner(num4 - vector.y);
			float num13 = Corner(num5 - vector2.y);
			float num14 = Corner(num2 - vector3.y);
			float num15 = Corner(num3 - vector4.y);
			body.AddForceAtPosition(Vector3.up * (body.mass * num12 * num8), vector, ForceMode.Impulse);
			body.AddForceAtPosition(Vector3.up * (body.mass * num13 * num8), vector2, ForceMode.Impulse);
			body.AddForceAtPosition(Vector3.up * (body.mass * num14 * num8), vector3, ForceMode.Impulse);
			body.AddForceAtPosition(Vector3.up * (body.mass * num15 * num8), vector4, ForceMode.Impulse);
			diagOwnDv += Vector3.up * ((num12 + num13 + num14 + num15) * num8);
			float size2;
			if (sailSet == Ship.Speed.Full)
			{
				size2 = 1f;
			}
			else
			{
				size2 = ((sailSet == Ship.Speed.Half) ? 0.5f : 0f);
			}
			Vector3 vector6 = SailForce(size2);
			body.AddForceAtPosition(vector6 * body.mass, worldCenterOfMass + ship.transform.up * ship.m_sailForceOffset, ForceMode.Impulse);
			diagOwnDv += vector6;
			Vector3 position2 = ship.transform.position + forward2 * ship.m_stearForceOffset;
			float num16 = (onOrbit ? profile.OrbitHelm : 1f);
			body.AddForceAtPosition(body.mass * (num10 * ship.m_stearVelForceFactor * num16) * (0f - rudderValue) * dt * right2, position2, ForceMode.Impulse);
			diagOwnDv += right2 * (num10 * ship.m_stearVelForceFactor * num16 * (0f - rudderValue) * dt);
			if (sailSet == Ship.Speed.Slow)
			{
				Vector3 vector7 = forward2 * (ship.m_backwardForce * (1f - Mathf.Abs(rudderValue))) + right2 * (ship.m_stearForce * num16 * (0f - rudderValue));
				body.AddForceAtPosition(vector7 * (body.mass * dt), position2, ForceMode.Impulse);
				diagOwnDv += vector7 * dt;
			}
		}
	}

	private Vector3 SailForce(float size)
	{
		EnvMan instance = EnvMan.instance;
		if (instance == null)
		{
			return Vector3.zero;
		}
		float num = ship.GetWindAngleFactor() * Mathf.Lerp(0.25f, 1f, instance.GetWindIntensity());
		Vector3 target = Vector3.Normalize(instance.GetWindDir() + ship.transform.forward) * (num * ship.m_sailForceFactor * size * SeaSettings.PirateSpeed);
		sailForce = Vector3.SmoothDamp(sailForce, target, ref sailVelocity, 1f, 99f);
		return sailForce;
	}

	private static float Corner(float d)
	{
		float num = Mathf.Clamp(d * 0.15f, -0.5f, 0.5f);
		return Mathf.Sign(num) * Mathf.Abs(num * num);
	}

	private static float Water(Vector3 p)
	{
		return Floating.GetLiquidLevel(p, 1f, LiquidType.Water);
	}

	private void Update()
	{
		if (Free)
		{
			if (All.Remove(this) && rope != null)
			{
				rope.enabled = false;
			}
		}
		else if (!All.Contains(this))
		{
			All.Add(this);
		}
		KeepAnchor();
		DrawRope();
		BoardAtOnce();
		if (!Owner || Time.time < nextThink)
		{
			return;
		}
		nextThink = Time.time + 0.2f;
		onOrbit = false;
		Think();
		steerDir = wantDir;
		if (!manned || mode == Mode.Lost || tied)
		{
			return;
		}
		try
		{
			steerDir = Clear(wantDir);
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.pirates.avoid", "pirates: looking for a clear course failed: " + ex.Message);
		}
	}

	private Vector3 Clear(Vector3 want)
	{
		want = SeaWater.Flat(want);
		if (!Blocked(want))
		{
			return want;
		}
		Vector3 vector = SeaWater.Flat(ship.transform.forward);
		for (int i = 15; i <= 90; i += 15)
		{
			Vector3 vector2 = Quaternion.Euler(0f, i, 0f) * want;
			Vector3 vector3 = Quaternion.Euler(0f, -i, 0f) * want;
			bool flag = !Blocked(vector2);
			bool flag2 = !Blocked(vector3);
			if (flag || flag2)
			{
				bool flag3 = flag && (!flag2 || Vector3.Angle(vector, vector2) <= Vector3.Angle(vector, vector3));
				if (Time.time >= nextAvoidLog)
				{
					nextAvoidLog = Time.time + 5f;
					SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " keeps clear: " + i + " deg to the " + (flag3 ? "right" : "left") + " of her course.");
				}
				if (!flag3)
				{
					return vector3;
				}
				return vector2;
			}
		}
		return want;
	}

	private bool Blocked(Vector3 course)
	{
		if (solidMask == 0)
		{
			solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle", "item");
		}
		BoxCollider floatCollider = ship.m_floatCollider;
		float num = floatCollider.size.z * 0.5f * Mathf.Abs(floatCollider.transform.lossyScale.z);
		float num2 = HalfBeam(ship);
		Vector3 vector = floatCollider.transform.TransformPoint(floatCollider.center) + course * num;
		vector.y = SeaWater.Level + 0.5f;
		RaycastHit[] array = Physics.SphereCastAll(vector, num2, course, 30f, solidMask, QueryTriggerInteraction.Ignore);
		foreach (RaycastHit raycastHit in array)
		{
			if (InTheWay(raycastHit.collider))
			{
				return true;
			}
		}
		Vector3 vector2 = Vector3.Cross(Vector3.up, course);
		for (float num3 = 5f; num3 <= 30f; num3 += 5f)
		{
			for (int j = -1; j <= 1; j++)
			{
				Vector3 worldPos = vector + course * num3 + vector2 * (num2 * (float)j);
				if (!Heightmap.GetHeight(worldPos, out var height))
				{
					if (SeaWater.Depth(worldPos.x, worldPos.z) < 2f)
					{
						return true;
					}
				}
				else if (SeaWater.Level - height < 2f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool InTheWay(Collider c)
	{
		if (c == null || c.attachedRigidbody == body || c.transform.IsChildOf(transform))
		{
			return false;
		}
		Ship componentInParent = c.GetComponentInParent<Ship>();
		if (componentInParent != null)
		{
			if (componentInParent == ship)
			{
				return false;
			}
			if (alongsideFirst)
			{
				if (componentInParent != prey)
				{
					return componentInParent != hookPrey;
				}
				return false;
			}
			if (circling)
			{
				return true;
			}
			if (RowanFisher.Is(componentInParent) || (Is(componentInParent) && !Controlled(componentInParent) && !componentInParent.HasPlayerOnboard()))
			{
				return componentInParent != prey;
			}
			return false;
		}
		if (c.GetComponentInParent<Leviathan>() != null)
		{
			return true;
		}
		if (c.GetComponentInParent<Character>() != null || c.GetComponentInParent<Gibber>() != null || c.GetComponentInParent<Heightmap>() != null)
		{
			return false;
		}
		if (c.GetComponentInParent<RandomFlyingBird>() != null || c.GetComponentInParent<Projectile>() != null)
		{
			return false;
		}
		return c.GetComponentInParent<ItemDrop>() == null;
	}

	private void BoardAtOnce()
	{
		if (!(view == null) && view.IsValid() && !view.IsOwner() && ZDOMan.instance != null)
		{
			ZDO zDO = view.GetZDO();
			if (zDO.GetInt(SeaNames.Key("pending")) == 1 && !zDO.HasOwner() && zDO.GetLong(SeaNames.Key("boarder"), 0L) == ZDOMan.GetSessionID() && !(Time.time - born < 0.5f))
			{
				view.ClaimOwnership();
				nextThink = 0f;
			}
		}
	}

	private bool PlayerOnDeck()
	{
		if (!ship.HasPlayerOnboard())
		{
			return false;
		}
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer == null || !ship.IsPlayerInBoat(allPlayer))
			{
				continue;
			}
			if (allPlayer.GetStandingOnShip() == ship)
			{
				return true;
			}
			if (!(allPlayer == Player.m_localPlayer))
			{
				if (profile != HullProfile.Drakkar)
				{
					return true;
				}
				if (Physics.Raycast(allPlayer.transform.position + Vector3.up * 0.35f, Vector3.down, out var hitInfo, 1.15f, LayerMask.GetMask("vehicle"), QueryTriggerInteraction.Ignore) && hitInfo.collider.GetComponentInParent<Ship>() == ship)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void Senses(Ship other, out float sight, out float hearing)
	{
		switch (Utils.GetPrefabName(other.gameObject))
		{
		case "Raft":
			sight = 70f;
			hearing = 110f;
			break;
		case "Karve":
			sight = 80f;
			hearing = 120f;
			break;
		case "VikingShip_Ashlands":
			sight = 100f;
			hearing = 150f;
			break;
		default:
			sight = 90f;
			hearing = 140f;
			break;
		}
	}

	private static float Noise(Ship other)
	{
		return other.GetSpeedSetting() switch
		{
			Ship.Speed.Full => 1f,
			Ship.Speed.Half => 0.7f,
			Ship.Speed.Stop => 0f,
			_ => 0.35f,
		};
	}

	internal void Alarm(string why)
	{
		if (!aware && Owner && !returning())
		{
			aware = true;
			view.GetZDO().Set(SeaNames.Key("aware"), 1);
			mode = (circling ? Mode.Circle : (alongsideFirst ? Mode.Alongside : Mode.Hunt));
			modeSince = Time.time;
			SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " " + why + ": it attacks.");
		}
	}

	private bool returning()
	{
		if (view != null && view.IsValid())
		{
			return view.GetZDO().GetInt(SeaKeys.Return) == 1;
		}
		return false;
	}

	private Ship Sense()
	{
		aware = hunter || view.GetZDO().GetInt(SeaNames.Key("aware")) == 1;
		swimmer = null;
		Ship ship = FindPrey();
		if (aware)
		{
			Player player = FindSwimmer();
			if (player != null && (ship == null || (player.transform.position - transform.position).sqrMagnitude < (ship.transform.position - transform.position).sqrMagnitude))
			{
				swimmer = player;
				return null;
			}
			if (ship != null)
			{
				return ship;
			}
			if (hunter)
			{
				Player closestPlayer = Player.GetClosestPlayer(transform.position, 100000f);
				if (closestPlayer != null)
				{
					heardAt = closestPlayer.transform.position;
					heardUntil = Time.time + 1f;
				}
				return null;
			}
			aware = false;
			view.GetZDO().Set(SeaNames.Key("aware"), 0);
			return null;
		}
		if (ship == null)
		{
			return null;
		}
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship2 = instance as Ship;
			if (ship2 == null || ship2 == this.ship || !ship2.HasPlayerOnboard() || Is(ship2))
			{
				continue;
			}
			Vector3 vector = ship2.transform.position - transform.position;
			vector.y = 0f;
			Senses(ship2, out var sight, out var hearing);
			if (vector.magnitude <= sight)
			{
				Alarm("sees " + Utils.GetPrefabName(ship2.gameObject) + " at " + vector.magnitude.ToString("0") + " m");
				return ship2;
			}
			float num = Noise(ship2);
			if (num > 0f && vector.magnitude <= hearing * num)
			{
				if (Time.time >= heardUntil)
				{
					SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " hears " + Utils.GetPrefabName(ship2.gameObject) + " at " + vector.magnitude.ToString("0") + " m: it goes to look.");
				}
				heardAt = ship2.transform.position;
				heardUntil = Time.time + 50f;
			}
		}
		return null;
	}

	private Player FindSwimmer()
	{
		Player result = null;
		float num = 202500f;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer == null || allPlayer.IsDead())
			{
				continue;
			}
			Vector3 position = allPlayer.transform.position;
			if (allPlayer.IsSwimming() || !(position.y > SeaWater.Surface(position) - 0.5f))
			{
				float sqrMagnitude = (position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = allPlayer;
				}
			}
		}
		return result;
	}

	private void PreyWrecked(long sender, ZDOID wreck)
	{
		if (!Owner || Free)
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		bool flag = zDO.GetZDOID(SeaNames.Key("boardedship")) == wreck;
		if (flag || zDO.GetZDOID(SeaNames.Key("hookprey")) == wreck)
		{
			DropHook();
			if (mode == Mode.Hook)
			{
				mode = Mode.Circle;
				modeSince = Time.time;
			}
		}
		if (flag)
		{
			zDO.Set(SeaNames.Key("fight"), 0);
			zDO.Set(SeaNames.Key("fightbyplayer"), 0);
			zDO.Set(SeaNames.Key("boardingdone"), 0);
			zDO.Set(SeaNames.Key("boardedship"), ZDOID.None);
			boarded = false;
		}
		aware = true;
		zDO.Set(SeaNames.Key("aware"), 1);
		zDO.Set(SeaNames.Key("wreckhunt"), 1);
		SeaLog.Warn("pirates: " + Utils.GetPrefabName(gameObject) + ": the ship of a player is destroyed: she goes round him.");
	}

	internal static void Watch(Ship ship)
	{
		WearNTear wearNTear = ((ship != null) ? ship.GetComponent<WearNTear>() : null);
		if (!(wearNTear == null))
		{
			wearNTear.m_onDestroyed = (Action)Delegate.Combine(wearNTear.m_onDestroyed, (Action)(() =>
			{
				Wrecked(ship);
			}));
		}
	}

	private static void Wrecked(Ship ship)
	{
		ZNetView zNetView = ((ship != null) ? ship.GetComponent<ZNetView>() : null);
		if (zNetView == null || !zNetView.IsValid() || Is(ship) || !ship.HasPlayerOnboard())
		{
			return;
		}
		foreach (PirateShip item in All)
		{
			if (item != null && item.ship != ship && item.view != null && item.view.IsValid() && (item.transform.position - ship.transform.position).sqrMagnitude <= 202500f)
			{
				item.view.InvokeRPC(WreckedRpc, zNetView.GetZDO().m_uid);
			}
		}
	}

	private void HuntSwimmer(Player man)
	{
		Vector3 vector = man.transform.position - transform.position;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (circling || view.GetZDO().GetInt(SeaNames.Key("wreckhunt")) == 1)
		{
			mode = Mode.Circle;
			CircleCourse(man.transform.position, vector, magnitude, Vector3.zero);
			return;
		}
		if (alongsideFirst)
		{
			mode = Mode.Alongside;
			wantDir = SeaWater.Flat(vector);
			wantSail = ((!(magnitude <= 12f)) ? ((magnitude <= 24f) ? Ship.Speed.Half : Ship.Speed.Full) : Ship.Speed.Stop);
			return;
		}
		wantSail = Ship.Speed.Full;
		Vector3 vector2 = SeaWater.Flat(ship.transform.forward);
		if (mode == Mode.Away)
		{
			wantDir = ((Vector3.Dot(vector2, vector) < 0f) ? vector2 : SeaWater.Flat(-vector));
			if (CanLineUp(man.transform.position, 1.6f, 0.5f) || Time.time - modeSince > 15f)
			{
				mode = Mode.Hunt;
				modeSince = Time.time;
				huntCommitUntil = Time.time + 25f;
			}
		}
		else
		{
			mode = Mode.Hunt;
			wantDir = SeaWater.Flat(vector);
			if (Time.time > huntCommitUntil && !CanLineUp(man.transform.position, 1f, 0.5f))
			{
				mode = Mode.Away;
				modeSince = Time.time;
			}
		}
	}

	private void FeelCrew()
	{
		ZDO zDO = view.GetZDO();
		float num = 0f;
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			ZDO zDO2 = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
			if (zDO2 != null)
			{
				num += Mathf.Max(0f, zDO2.GetFloat(ZDOVars.s_health, zDO2.GetFloat(ZDOVars.s_maxHealth)));
			}
		}
		if (crewHealth >= 0f && num < crewHealth - 0.5f)
		{
			Alarm("its crew is struck");
		}
		crewHealth = num;
	}

	private void Roam()
	{
		Vector3 vector = SeaWater.Flat(ship.transform.forward);
		if (Time.time < heardUntil)
		{
			wantDir = SeaWater.Flat(heardAt - transform.position);
			wantSail = Ship.Speed.Full;
			return;
		}
		Vector3 vector2 = transform.position - start;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		Vector3 vector3 = ((magnitude > 0.1f) ? (vector2 / magnitude) : vector);
		if (magnitude > 60f)
		{
			wantDir = -vector3;
			wantSail = Ship.Speed.Full;
			return;
		}
		Vector3 vector4 = Vector3.Cross(Vector3.up, vector3);
		float num = ((Vector3.Dot(vector, vector4) >= 0f) ? 1f : (-1f));
		float f = Mathf.Clamp((magnitude - 45f) / 45f, -0.5f, 1f) * 90f * (MathF.PI / 180f);
		wantDir = (vector4 * num * Mathf.Cos(f) - vector3 * Mathf.Sin(f)).normalized;
		wantSail = Ship.Speed.Half;
	}

	private bool GoesHome()
	{
		if (eventIndex == 0)
		{
			return false;
		}
		ZDO zDO = view.GetZDO();
		if (zDO.GetInt(SeaKeys.Return) != 1)
		{
			if (!SeaEventClient.Over(eventIndex))
			{
				return false;
			}
			Vector3 vector = transform.position - start;
			vector.y = 0f;
			Player closestPlayer = Player.GetClosestPlayer(transform.position, 100000f);
			Vector3 vector2 = ((closestPlayer != null) ? (closestPlayer.transform.position - start) : Vector3.zero);
			vector2.y = 0f;
			if (vector.magnitude <= 1000f && vector2.magnitude <= 1000f)
			{
				return false;
			}
			zDO.Set(SeaKeys.Return, 1);
			zDO.Set(SeaNames.Key("aware"), 0);
			aware = false;
			if (mode == Mode.Hook)
			{
				Snap(float.MaxValue, "it turns back");
			}
			SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " turns back to where it came from.");
		}
		Vector3 v = start - transform.position;
		v.y = 0f;
		if (v.magnitude > 60f)
		{
			wantDir = SeaWater.Flat(v);
			wantSail = Ship.Speed.Full;
		}
		else
		{
			Roam();
		}
		return true;
	}

	private void Think()
	{
		if (view.GetZDO().GetInt(SeaNames.Key("pending")) == 1)
		{
			if (!(Time.time - born < 0.5f))
			{
				if (PirateSpawner.Board(ship, view, tier, view.GetZDO().GetInt(SeaNames.Key("style"))))
				{
					view.GetZDO().Set(SeaNames.Key("pending"), 0);
				}
				else
				{
					born = Time.time + 5f;
				}
			}
			return;
		}
		alive = Alive();
		bool flag = Controlled(ship);
		if (flag)
		{
			Take("a player holds the helm");
		}
		if (Taken)
		{
			eventIndex = 0;
			if (alive > 0f)
			{
				view.GetZDO().Set(SeaKeys.Free, (!CrewAboard()) ? 1 : 0);
			}
		}
		bool flag2 = flag || PlayerOnDeck();
		if (((Taken || profile == HullProfile.Drakkar) && Fight()) & flag2)
		{
			view.GetZDO().Set(SeaNames.Key("fightbyplayer"), 1);
		}
		if ((alive > 0f && mode != Mode.Lost && !Fight()) & flag2)
		{
			view.GetZDO().Set(SeaNames.Key("fight"), 1);
			view.GetZDO().Set(SeaNames.Key("fightbyplayer"), 1);
			deckEmptySince = -1f;
			SeaLog.Info("pirates: a player is on the deck of " + Utils.GetPrefabName(gameObject) + ": the fight is on, the captain stands up, the ship loses her way.");
		}
		else if (Fight() && view.GetZDO().GetInt(SeaNames.Key("fightbyplayer")) == 1)
		{
			if (flag2)
			{
				deckEmptySince = -1f;
			}
			else if (deckEmptySince < 0f)
			{
				deckEmptySince = Time.time;
			}
			else if (Time.time - deckEmptySince >= 3f)
			{
				view.GetZDO().Set(SeaNames.Key("fight"), 0);
				view.GetZDO().Set(SeaNames.Key("fightbyplayer"), 0);
				deckEmptySince = -1f;
				SeaLog.Info("pirates: the deck of " + Utils.GetPrefabName(gameObject) + " is empty of players: the fight is over, the helm is manned again, the ship sails on.");
			}
		}
		if (alive <= 0f)
		{
			if (mode != Mode.Lost)
			{
				mode = Mode.Lost;
				modeSince = Time.time;
				view.GetZDO().Set(SeaNames.Key("hookprey"), ZDOID.None);
				hookPrey = null;
				swimmer = null;
			}
			manned = false;
			if (!Free)
			{
				if (deadSince < 0f)
				{
					deadSince = Time.time;
				}
				else if (Time.time - deadSince >= 2f)
				{
					Capture();
				}
			}
			return;
		}
		deadSince = -1f;
		if (mode == Mode.Lost)
		{
			mode = (circling ? Mode.Circle : (alongsideFirst ? Mode.Alongside : Mode.Hunt));
			modeSince = Time.time;
		}
		if (flag2)
		{
			Alarm("a player is on its deck");
		}
		FeelCrew();
		if (flag || Free)
		{
			if (mode == Mode.Hook)
			{
				Snap(float.MaxValue, flag ? "a player holds the helm" : "no pirate is aboard");
			}
			sailSet = (Ship.Speed)FSpeed.GetValue(ship);
			rudderValue = (float)FRudder.GetValue(ship);
			manned = false;
			return;
		}
		if (!Taken && eventIndex == 0 && Time.time >= nextRelease)
		{
			nextRelease = Time.time + 2f;
			if (ShouldRelease())
			{
				Release();
				return;
			}
		}
		if (alongsideFirst)
		{
			FollowPlayer();
		}
		if (mode == Mode.Hook)
		{
			float num = Gap(hookPrey);
			if (hookPrey == null || (!hookLocked && num > 11f))
			{
				Snap(num, "the other ship is out of the rope's reach");
			}
		}
		if (Time.time >= nextStatus)
		{
			nextStatus = Time.time + 5f;
			SeaLog.Info("pirates: " + Status());
		}
		manned = HelmManned();
		if (!manned)
		{
			return;
		}
		if (GoesHome())
		{
			prey = null;
			Trim();
			return;
		}
		if (mode == Mode.Hook && hookPrey != null && !tied)
		{
			prey = hookPrey;
			swimmer = null;
			idleSince = -1f;
			if (prey != boardedPrey)
			{
				boarded = false;
				boardedPrey = prey;
			}
			ThinkHook();
			return;
		}
		prey = Sense();
		if (swimmer != null)
		{
			if (mode == Mode.Hook)
			{
				Snap(float.MaxValue, "the player is in the water");
			}
			idleSince = -1f;
			HuntSwimmer(swimmer);
			Trim();
			return;
		}
		if (prey == null)
		{
			if (mode == Mode.Hook)
			{
				Snap(float.MaxValue, "the other ship is gone");
			}
			if (FindPrey() == null)
			{
				if (idleSince < 0f)
				{
					idleSince = Time.time;
				}
			}
			else
			{
				idleSince = -1f;
			}
			Roam();
			Trim();
			return;
		}
		idleSince = -1f;
		if (view.GetZDO().GetInt(SeaNames.Key("wreckhunt")) == 1)
		{
			view.GetZDO().Set(SeaNames.Key("wreckhunt"), 0);
		}
		if (!circling && mode == Mode.Circle)
		{
			mode = (alongsideFirst ? Mode.Alongside : Mode.Hunt);
			modeSince = Time.time;
		}
		if (prey != boardedPrey)
		{
			boarded = false;
			boardedPrey = prey;
		}
		if (mode == Mode.Hook)
		{
			ThinkHook();
			return;
		}
		if (alongsideFirst && !boarded && (mode == Mode.Hunt || mode == Mode.Alongside) && Time.time >= hookRetryAt && Gap(prey) <= 8f && BoarderZdos().Count > 0)
		{
			StartHook();
			return;
		}
		Rigidbody component = prey.GetComponent<Rigidbody>();
		Vector3 vector = ((component != null) ? component.linearVelocity : Vector3.zero);
		vector.y = 0f;
		Vector3 vector2 = prey.transform.position - transform.position;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		if ((mode == Mode.Hunt || mode == Mode.Alongside) && (!counterSet || magnitude > 25f))
		{
			Vector3 rhs = ((vector.sqrMagnitude > 1f) ? vector.normalized : SeaWater.Flat(prey.transform.forward));
			counter = Vector3.Dot(SeaWater.Flat(ship.transform.forward), rhs) < 0f;
			counterSet = true;
		}
		switch (mode)
		{
		case Mode.Hunt:
		{
			float num2 = Mathf.Clamp(magnitude / Mathf.Max(3f, body.linearVelocity.magnitude), 0f, 5f);
			Vector3 vector3 = prey.transform.position + vector * num2;
			wantDir = SeaWater.Flat(vector3 - transform.position);
			wantSail = Ship.Speed.Full;
			if (!alongsideFirst && Time.time > huntCommitUntil && !CanLineUp(vector3, 1f, HalfBeam(prey)))
			{
				mode = Mode.Away;
				modeSince = Time.time;
				SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " cannot turn onto " + Utils.GetPrefabName(prey.gameObject) + " from here (" + magnitude.ToString("0") + " m, the turn takes " + TurnRadius().ToString("0") + " m): it sails off to come back at him.");
			}
			break;
		}
		case Mode.Away:
		{
			Vector3 vector4 = SeaWater.Flat(ship.transform.forward);
			wantDir = ((Vector3.Dot(vector4, vector2) < 0f) ? vector4 : SeaWater.Flat(-vector2));
			wantSail = Ship.Speed.Full;
			float num3 = Mathf.Clamp(magnitude / Mathf.Max(3f, body.linearVelocity.magnitude), 0f, 5f);
			if (CanLineUp(prey.transform.position + vector * num3, 1.6f, HalfBeam(prey)) || Time.time - modeSince > 15f)
			{
				mode = Mode.Hunt;
				modeSince = Time.time;
				huntCommitUntil = Time.time + 25f;
				SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " turns back at " + Utils.GetPrefabName(prey.gameObject) + " (" + magnitude.ToString("0") + " m).");
			}
			break;
		}
		case Mode.Backoff:
			wantDir = SeaWater.Flat(-vector2);
			wantSail = Ship.Speed.Full;
			if (Time.time - modeSince > 7f || magnitude > 55f)
			{
				mode = (alongsideFirst ? Mode.Alongside : Mode.Hunt);
				modeSince = Time.time;
				huntCommitUntil = Time.time + 25f;
			}
			break;
		case Mode.Alongside:
		{
			float standoff = ((alongsideFirst && !boarded && BoarderZdos().Count > 0) ? (HalfBeam(ship) + HalfBeam(prey) + 3f) : 13f);
			AlongsideCourse(prey, standoff);
			break;
		}
		case Mode.Circle:
			CircleCourse(prey.transform.position, vector2, magnitude, vector);
			break;
		}
		Trim();
	}

	private void CircleCourse(Vector3 other, Vector3 to, float distance, Vector3 preyVel)
	{
		Vector3 vector = SeaWater.Flat(ship.transform.forward);
		Vector3 vector2 = ((distance > 0.1f) ? (-to / distance) : vector);
		float ring = profile.Ring;
		if (distance < ring)
		{
			orbit = 0;
			wantDir = vector2;
			wantSail = Ship.Speed.Full;
			circleText = "gets away (" + distance.ToString("0") + " m, ring " + ring.ToString("0") + " m)";
			return;
		}
		bool flag = distance > ring * 1.3f;
		Vector3 vector3 = to;
		if (flag)
		{
			float num = Mathf.Clamp(distance / Mathf.Max(3f, body.linearVelocity.magnitude), 0f, 5f);
			Vector3 vector4 = other + preyVel * num - transform.position;
			vector4.y = 0f;
			if (vector4.magnitude > ring)
			{
				vector3 = vector4;
			}
		}
		float magnitude = vector3.magnitude;
		Vector3 vector5 = -vector3 / magnitude;
		Vector3 vector6 = Vector3.Cross(Vector3.up, vector5);
		if (orbit == 0 || distance > ring * 2f)
		{
			orbit = ((Vector3.Dot(vector, vector6) >= 0f) ? 1 : (-1));
		}
		float f = Mathf.Asin(Mathf.Clamp01(ring / magnitude));
		wantDir = (vector6 * orbit * Mathf.Sin(f) - vector5 * Mathf.Cos(f)).normalized;
		wantSail = (flag ? Ship.Speed.Full : Ship.Speed.Half);
		onOrbit = !flag;
		circleText = (flag ? "makes for the circle (" : "circles (") + distance.ToString("0") + " m, ring " + ring.ToString("0") + " m)";
	}

	private float TurnRadius()
	{
		return profile.Cruise / (profile.Turn * (MathF.PI / 180f));
	}

	private bool CanLineUp(Vector3 point, float margin, float targetRadius)
	{
		float num = TurnRadius();
		Vector3 normalized = SeaWater.Flat(ship.transform.forward).normalized;
		Vector3 rhs = new Vector3(normalized.z, 0f, 0f - normalized.x);
		Vector3 lhs = point - transform.position;
		lhs.y = 0f;
		float num2 = Vector3.Dot(lhs, rhs);
		float num3 = Vector3.Dot(lhs, normalized);
		float num4 = ((num2 >= 0f) ? 1f : (-1f)) * num;
		return Mathf.Sqrt((num2 - num4) * (num2 - num4) + num3 * num3) + targetRadius >= num * margin;
	}

	private void Trim()
	{
		EnvMan instance = EnvMan.instance;
		float num = ((instance != null) ? (ship.GetWindAngleFactor() * Mathf.Lerp(0.25f, 1f, instance.GetWindIntensity()) * ship.m_sailForceFactor * SeaSettings.PirateSpeed) : 0f);
		float num2 = ship.m_backwardForce * Time.fixedDeltaTime;
		rowing = (rowing ? (num < num2 * 1.25f) : (num < num2 * 0.8f));
		if (rowing && wantSail != Ship.Speed.Stop)
		{
			wantSail = Ship.Speed.Slow;
		}
		trimText = "sail pull " + (num * 1000f).ToString("0.0") + ", oars " + (num2 * 1000f).ToString("0.0") + (rowing ? " (ROWING)" : "");
	}

	private void AlongsideCourse(Ship other, float standoff, float forcedSide = 0f, bool hooked = false)
	{
		Rigidbody component = other.GetComponent<Rigidbody>();
		Vector3 vector = ((component != null) ? component.linearVelocity : Vector3.zero);
		vector.y = 0f;
		Vector3 vector2 = other.transform.position - transform.position;
		vector2.y = 0f;
		Vector3 normalized = SeaWater.Flat(other.transform.right).normalized;
		float num;
		if (forcedSide != 0f)
		{
			num = forcedSide;
		}
		else
		{
			num = ((Vector3.Dot(-vector2, normalized) >= 0f) ? 1f : (-1f));
		}
		Vector3 lhs = other.transform.position + normalized * num * standoff - transform.position;
		lhs.y = 0f;
		Vector3 vector3 = ((vector.sqrMagnitude > 1f) ? vector.normalized : SeaWater.Flat(other.transform.forward));
		if (counter)
		{
			vector3 = -vector3;
		}
		float t = Mathf.Clamp01((lhs.magnitude - 6f) / 40f);
		wantDir = Vector3.Slerp(vector3, lhs.normalized, t).normalized;
		float num2 = (hooked ? Vector3.Dot(lhs, vector3) : lhs.magnitude);
		float num3 = (counter ? 0f : vector.magnitude) + Mathf.Clamp(num2 * 0.22f, -2f, 6f);
		float num4 = Vector3.Dot(body.linearVelocity, SeaWater.Flat(ship.transform.forward));
		wantSail = ((num3 > num4 + 0.4f) ? Ship.Speed.Full : ((num3 > num4 - 0.8f) ? Ship.Speed.Half : Ship.Speed.Stop));
	}

	private static GameObject AttachParent(Projectile projectile)
	{
		if (!(projectile != null))
		{
			return null;
		}
		return AttachParentField(projectile);
	}

	internal static bool HookedTogether(Ship a, Ship b)
	{
		foreach (PirateShip item in All)
		{
			if (!(item == null) && item.mode == Mode.Hook && !(item.hookPrey == null) && ((item.ship == a && item.hookPrey == b) || (item.ship == b && item.hookPrey == a)))
			{
				return true;
			}
		}
		return false;
	}

	private ZDO ThrowerZdo()
	{
		List<ZDO> list = BoarderZdos();
		if (list.Count > 0)
		{
			return list[0];
		}
		ZDO zDO = view.GetZDO();
		for (int i = 1; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (!zDOID.IsNone())
			{
				ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
				if (zDO2 != null && zDO2.GetFloat(ZDOVars.s_health, 1f) > 0f)
				{
					return zDO2;
				}
			}
		}
		return null;
	}

	private static Vector3 HandOf(GameObject man)
	{
		if (man == null)
		{
			return Vector3.zero;
		}
		VisEquipment component = man.GetComponent<VisEquipment>();
		if (!(component != null) || !(component.m_rightHand != null))
		{
			return man.transform.position + Vector3.up * 1.3f;
		}
		return component.m_rightHand.position;
	}

	private float FinalLat()
	{
		return HalfWidth(ship) + HalfWidth((hookPrey != null) ? hookPrey : prey) + 0.2f;
	}

	private static float HalfWidth(Ship s)
	{
		if (s == null)
		{
			return 2f;
		}
		string prefabName = Utils.GetPrefabName(s.gameObject);
		if (Widths.TryGetValue(prefabName, out var value))
		{
			return value;
		}
		if (!Planks(s, 0f, 0f, out var y))
		{
			return HalfBeam(s);
		}
		value = 0f;
		Vector3 right = s.transform.right;
		float[] array = new float[5] { -2f, -1f, 0f, 1f, 2f };
		foreach (float z in array)
		{
			float[] array2 = new float[4] { -0.3f, 0f, 0.3f, 0.6f };
			foreach (float num in array2)
			{
				float[] array3 = new float[2] { -1f, 1f };
				foreach (float num2 in array3)
				{
					RaycastHit[] array4 = Physics.RaycastAll(s.transform.TransformPoint(new Vector3(num2 * 8f, y + num, z)), -right * num2, 8f, -1, QueryTriggerInteraction.Ignore);
					for (int l = 0; l < array4.Length; l++)
					{
						RaycastHit raycastHit = array4[l];
						if (raycastHit.collider != null && raycastHit.collider.GetComponentInParent<Ship>() == s && raycastHit.collider.GetComponentInParent<Character>() == null)
						{
							value = Mathf.Max(value, Mathf.Abs(s.transform.InverseTransformPoint(raycastHit.point).x) * s.transform.lossyScale.x);
						}
					}
				}
			}
		}
		if (value < 0.5f)
		{
			value = HalfBeam(s);
		}
		Widths[prefabName] = value;
		SeaLog.Info("pirates: the hull of " + prefabName + " is " + (value * 2f).ToString("0.00") + " m wide at its planks (its float box " + (HalfBeam(s) * 2f).ToString("0.00") + " m).");
		return value;
	}

	private float WaterBetween(Ship other)
	{
		Vector3 vector = SeaWater.Flat(ship.transform.forward);
		Vector3 rhs = new Vector3(vector.z, 0f, 0f - vector.x);
		Vector3 lhs = other.transform.position - transform.position;
		lhs.y = 0f;
		return Mathf.Abs(Vector3.Dot(lhs, rhs)) - HalfWidth(ship) - HalfWidth(other);
	}

	private static bool Planks(Ship s, float x, float z, out float y)
	{
		y = 0f;
		DeckGrid deckGrid = DeckGrid.For(s, s.transform);
		if (deckGrid == null || !deckGrid.Ready)
		{
			return false;
		}
		float rx;
		float rz;
		float dist;
		return deckGrid.NearestWalkable(x, z, out rx, out rz, out y, out dist);
	}

	private static bool PreyRail(Ship other, float side, out Vector3 point)
	{
		point = Vector3.zero;
		Vector3 vector = SeaWater.Flat(other.transform.right);
		Vector3 vector2 = SeaWater.Flat(other.transform.forward);
		float num = HalfBeam(other);
		float[] array = new float[5] { 0f, 1.5f, -1.5f, 3f, -3f };
		foreach (float num2 in array)
		{
			if (!Planks(other, side * 1f, num2, out var y))
			{
				return false;
			}
			float y2 = other.transform.TransformPoint(new Vector3(side * 1f, y, num2)).y;
			float[] array2 = new float[3] { 0.45f, 0.2f, 0.7f };
			foreach (float num3 in array2)
			{
				Vector3 origin = other.transform.position + vector * side * (num + 3f) + vector2 * num2;
				origin.y = y2 + num3;
				float num4 = float.MaxValue;
				Vector3 position = Vector3.zero;
				RaycastHit[] array3 = Physics.RaycastAll(origin, -vector * side, num + 3.5f, -1, QueryTriggerInteraction.Ignore);
				for (int k = 0; k < array3.Length; k++)
				{
					RaycastHit raycastHit = array3[k];
					if (!(raycastHit.collider == null) && !(raycastHit.collider.GetComponentInParent<Ship>() != other) && !(raycastHit.distance >= num4))
					{
						string text = raycastHit.collider.name.ToLowerInvariant();
						if (!text.Contains("mast") && !text.Contains("sail") && !text.Contains("rudder") && !text.Contains("rope"))
						{
							num4 = raycastHit.distance;
							position = raycastHit.point;
						}
					}
				}
				if (num4 < float.MaxValue)
				{
					point = other.transform.InverseTransformPoint(position);
					return true;
				}
			}
		}
		return false;
	}

	private Vector3 MastPoint()
	{
		Vector3 position = ((ship.m_mastObject != null) ? ship.m_mastObject.transform.position : transform.position);
		Vector3 vector = transform.InverseTransformPoint(position);
		float num = (Planks(ship, vector.x + 1f, vector.z, out var y) ? transform.TransformPoint(new Vector3(vector.x, y, vector.z)).y : position.y);
		return new Vector3(position.x, num + 2f, position.z);
	}

	private static Vector3 TailOf(GameObject spear)
	{
		float num = 0f;
		float num2 = 0f;
		MeshFilter[] componentsInChildren = spear.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (!(meshFilter.sharedMesh == null))
			{
				Bounds bounds = meshFilter.sharedMesh.bounds;
				for (int j = 0; j < 8; j++)
				{
					Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
					float z = spear.transform.InverseTransformPoint(meshFilter.transform.TransformPoint(position)).z;
					num = Mathf.Min(num, z);
					num2 = Mathf.Max(num2, z);
				}
			}
		}
		return new Vector3(0f, 0f, (0f - num >= num2) ? num : num2);
	}

	private void FollowSide()
	{
		Vector3 lhs = transform.position - hookPrey.transform.position;
		lhs.y = 0f;
		float num = Vector3.Dot(lhs, SeaWater.Flat(hookPrey.transform.right));
		if (Mathf.Abs(num) < 1f)
		{
			return;
		}
		float num2 = ((num > 0f) ? 1f : (-1f));
		if (num2 != hookSide && ((num2 > 0f) ? hasRight : hasLeft))
		{
			hookSide = num2;
			hookLocal = ((num2 > 0f) ? hookRight : hookLeft);
			ZDO zDO = view.GetZDO();
			zDO.Set(SeaNames.Key("hookx"), hookLocal.x);
			zDO.Set(SeaNames.Key("hooky"), hookLocal.y);
			zDO.Set(SeaNames.Key("hookz"), hookLocal.z);
			if (hookLanded && hookSpear != null)
			{
				hookSpear.transform.position = hookPrey.transform.TransformPoint(hookLocal);
			}
			SeaLog.Info("pirates: the rope moves to the " + ((num2 > 0f) ? "right" : "left") + " side of the other ship (we lie on that side now).");
		}
	}

	private void StartHook()
	{
		ZDO zDO = ThrowerZdo();
		ZNetView zNetView = ((prey != null) ? prey.GetComponent<ZNetView>() : null);
		GameObject gameObject = ((zDO != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zDO.m_uid) : null);
		if (zDO == null || gameObject == null || zNetView == null || !zNetView.IsValid())
		{
			hookRetryAt = Time.time + 5f;
			return;
		}
		DeckPost component = gameObject.GetComponent<DeckPost>();
		if (component != null && !component.ReadyToThrow(prey.transform.position))
		{
			hookRetryAt = Time.time + 0.5f;
			return;
		}
		if (component != null)
		{
			component.HoldStill(1.55f);
		}
		Vector3 lhs = transform.position - prey.transform.position;
		lhs.y = 0f;
		Vector3 rhs = SeaWater.Flat(prey.transform.right);
		hookSide = ((Vector3.Dot(lhs, rhs) >= 0f) ? 1f : (-1f));
		hookLat0 = Mathf.Abs(Vector3.Dot(lhs, rhs));
		hasRight = PreyRail(prey, 1f, out hookRight);
		hasLeft = PreyRail(prey, -1f, out hookLeft);
		if (!((hookSide > 0f) ? hasRight : hasLeft))
		{
			hookRetryAt = Time.time + 5f;
			SeaLog.Info("pirates: no place found for the harpoon in the side of " + Utils.GetPrefabName(prey.gameObject) + " that faces us: no throw now.");
			return;
		}
		hookLocal = ((hookSide > 0f) ? hookRight : hookLeft);
		Vector3 at = prey.transform.TransformPoint(hookLocal);
		hookMine = transform.InverseTransformPoint(MastPoint());
		PlaceAnchor(hookMine);
		hookPrey = prey;
		hookThrown = false;
		hookLanded = false;
		hookLocked = false;
		hookSpear = null;
		hookStart = Time.time;
		hookPullStart = float.MaxValue;
		mode = Mode.Hook;
		modeSince = Time.time;
		ZDO zDO2 = view.GetZDO();
		zDO2.Set(SeaNames.Key("hookprey"), zNetView.GetZDO().m_uid);
		zDO2.Set(SeaNames.Key("hookman"), zDO.m_uid);
		zDO2.Set(SeaNames.Key("hookspear"), ZDOID.None);
		zDO2.Set(SeaNames.Key("hookx"), hookLocal.x);
		zDO2.Set(SeaNames.Key("hooky"), hookLocal.y);
		zDO2.Set(SeaNames.Key("hookz"), hookLocal.z);
		zDO2.Set(SeaNames.Key("minex"), hookMine.x);
		zDO2.Set(SeaNames.Key("miney"), hookMine.y);
		zDO2.Set(SeaNames.Key("minez"), hookMine.z);
		zDO2.Set(SeaNames.Key("hookat"), 0L);
		zDO2.Set(SeaNames.Key("hookholds"), 0);
		if (!zDO.IsOwner())
		{
			zDO.SetOwner(ZDOMan.GetSessionID());
		}
		StartCoroutine(ThrowRoutine(zDO.m_uid, at));
		SeaLog.Info("pirates: a raider takes up the harpoon (SpearChitin) against " + Utils.GetPrefabName(prey.gameObject) + ", " + Gap(prey).ToString("0.0") + " m away.");
	}

	private IEnumerator ThrowRoutine(ZDOID who, Vector3 at)
	{
		GameObject man = null;
		for (int i = 0; i < 20; i++)
		{
			if (!(man == null))
			{
				break;
			}
			man = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(who) : null);
			if (man == null)
			{
				yield return new WaitForSeconds(0.1f);
			}
		}
		Humanoid human = ((man != null) ? man.GetComponent<Humanoid>() : null);
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("SpearChitin") : null);
		GameObject projectilePrefab = ((instance != null) ? instance.GetPrefab("projectile_chitinharpoon") : null);
		if (human == null || gameObject == null || projectilePrefab == null)
		{
			SeaLog.Warn("pirates: no harpoon thrown (" + ((human == null) ? "no man" : "no SpearChitin or projectile in the game") + ").");
			hookStart = -99f;
			yield break;
		}
		Inventory inventory = human.GetInventory();
		ItemDrop.ItemData before = human.RightItem;
		ItemDrop.ItemData item = inventory.AddItem("SpearChitin", 1, 1, 0, 0L, "", cheated: false);
		if (item == null)
		{
			SeaLog.Warn("pirates: the raider has no room for the harpoon.");
			hookStart = -99f;
			yield break;
		}
		human.EquipItem(item, triggerEquipEffects: false);
		Vector3 vector = at - human.GetEyePoint();
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.01f)
		{
			human.SetLookDir(vector.normalized);
		}
		yield return new WaitForSeconds(0.4f);
		ZSyncAnimation component = man.GetComponent<ZSyncAnimation>();
		if (component != null)
		{
			component.SetTrigger(string.IsNullOrEmpty(item.m_shared.m_attack.m_attackAnimation) ? "spear_throw" : item.m_shared.m_attack.m_attackAnimation);
		}
		yield return new WaitForSeconds(0.45f);
		if (human != null && !human.IsDead() && this != null && mode == Mode.Hook)
		{
			Vector3 vector2 = HandOf(man);
			float num = Mathf.Max(5f, item.m_shared.m_attack.m_projectileVel);
			GameObject gameObject2 = UnityEngine.Object.Instantiate(projectilePrefab, vector2, Quaternion.identity);
			Projectile component2 = gameObject2.GetComponent<Projectile>();
			foreach (Projectile item2 in new List<Projectile>(HarpoonShip.Keys))
			{
				if (item2 == null)
				{
					HarpoonShip.Remove(item2);
				}
			}
			HarpoonShip[component2] = ship;
			hookHitSeen = -1f;
			Rigidbody rigidbody = ((hookPrey != null) ? hookPrey.GetComponent<Rigidbody>() : null);
			Vector3 vector3 = at;
			for (int j = 0; j < 2; j++)
			{
				vector3 = at + ((rigidbody != null) ? rigidbody.GetPointVelocity(at) : Vector3.zero) * (Vector3.Distance(vector2, vector3) / num);
			}
			float num2 = Vector3.Distance(vector2, vector3) / num;
			hookArriveAt = Time.time + num2 + 0.15f;
			Vector3 normalized = (vector3 + Vector3.up * (0.5f * component2.m_gravity * num2 * num2) - vector2).normalized;
			gameObject2.transform.rotation = Quaternion.LookRotation(normalized);
			component2.m_stayAfterHitStatic = true;
			component2.m_stayAfterHitDynamic = true;
			component2.m_attachToRigidBody = true;
			component2.m_stayTTL = 90f;
			HitData hitData = new HitData();
			hitData.SetAttacker(human);
			hitData.m_hitType = HitData.HitType.EnemyHit;
			component2.Setup(human, normalized * num, 0f, hitData, null, null);
			hookSpear = gameObject2;
			AttachRope(gameObject2, human);
			ZNetView component3 = gameObject2.GetComponent<ZNetView>();
			ZDO zDO = view.GetZDO();
			if (component3 != null && component3.IsValid())
			{
				zDO.Set(SeaNames.Key("hookspear"), component3.GetZDO().m_uid);
			}
			zDO.Set(SeaNames.Key("hookat"), ZNet.instance.GetTime().Ticks);
			hookThrown = true;
			hookStart = Time.time;
		}
		yield return new WaitForSeconds(0.7f);
		if (human != null)
		{
			human.UnequipItem(item, triggerEquipEffects: false);
			inventory.RemoveItem(item);
			if (before != null && inventory.ContainsItem(before))
			{
				human.EquipItem(before, triggerEquipEffects: false);
			}
		}
	}

	private void ThinkHook()
	{
		float num = Gap(prey);
		if (prey == null || prey != hookPrey)
		{
			Snap(num, "the other ship changed");
			return;
		}
		if (!hookLocked && num > 11f)
		{
			Snap(num, hookLanded ? ("the other ship got away within " + 6f.ToString("0") + " s") : "the other ship is out of reach");
			return;
		}
		FollowSide();
		if (!hookLanded)
		{
			Projectile projectile = ((hookSpear != null) ? hookSpear.GetComponent<Projectile>() : null);
			if (hookThrown && (hookSpear == null || Time.time - hookStart > 5f))
			{
				Snap(num, "the spear missed");
				return;
			}
			if (!hookThrown && Time.time - hookStart > 6f)
			{
				Snap(num, "no throw");
				return;
			}
			if (hookThrown && hookSpear != null && (Time.time >= hookArriveAt || (projectile != null && DidHit(projectile))))
			{
				Vector3 vector = hookPrey.transform.TransformPoint(hookLocal);
				if (projectile != null)
				{
					projectile.enabled = false;
					HarpoonShip.Remove(projectile);
				}
				hookSpear.transform.position = vector;
				Vector3 forward = vector - transform.TransformPoint(hookMine);
				if (forward.sqrMagnitude > 0.01f)
				{
					hookSpear.transform.rotation = Quaternion.LookRotation(forward);
				}
				Rigidbody component = hookSpear.GetComponent<Rigidbody>();
				if (component != null)
				{
					component.isKinematic = true;
				}
				Collider[] componentsInChildren = hookSpear.GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].enabled = false;
				}
				SeaHeld.Hold(hookSpear, hookPrey.transform);
				hookLanded = true;
				hookPullStart = Time.time;
				Vector3 vector2 = vector - transform.TransformPoint(hookMine);
				vector2.y = 0f;
				hookLen0 = vector2.magnitude;
				SeaLog.Info("pirates: the harpoon is in the other ship's rail; the rope runs " + hookLen0.ToString("0.0") + " m from the mast, the pull begins.");
			}
		}
		else if (!hookLocked && Time.time - hookPullStart >= 6f)
		{
			hookLocked = true;
			SeaLog.Info("pirates: the other ship stayed within " + 11f.ToString("0") + " m for " + 6f.ToString("0") + " s: the rope holds now.");
		}
		float num2 = (hookLanded ? Mathf.Clamp01((Time.time - hookPullStart) / 6f) : 0f);
		num2 = num2 * num2 * (3f - 2f * num2);
		AlongsideCourse(prey, Mathf.Lerp(hookLat0, FinalLat(), num2), hookSide, hooked: true);
		Trim();
		if (lineConnect != null && hookLanded)
		{
			Vector3 vector3 = prey.transform.TransformPoint(hookLocal) - transform.TransformPoint(hookMine);
			vector3.y = 0f;
			float magnitude = vector3.magnitude;
			lineConnect.SetSlack((1f - Utils.LerpStep(hookLen0 * 0.5f, hookLen0, magnitude)) * hookSlackMax);
		}
		Vector3 lhs = prey.transform.position - transform.position;
		lhs.y = 0f;
		float num3 = Mathf.Abs(Vector3.Dot(lhs, SeaWater.Flat(ship.transform.forward)));
		float num4 = WaterBetween(prey);
		bool flag = hookLocked && Time.time >= hookPullStart + 6f && num4 <= 0.5f && num3 <= 2f;
		if (hookLocked && Time.time >= hookPullStart + 6f && !flag && Time.time >= diagNextWait)
		{
			diagNextWait = Time.time + 2f;
			SeaLog.Info("pirates: the pull is over but the ships are not drawn together yet: " + num4.ToString("0.00") + " m of water between the hulls (" + 0.5f.ToString("0.0") + " m at most), the middles " + num3.ToString("0.0") + " m off abreast (2 m at most).");
		}
		bool flag2 = HullAngle(hookPrey) <= 10f;
		if (flag && !flag2 && Time.time >= diagNextWait)
		{
			diagNextWait = Time.time + 2f;
			SeaLog.Info("pirates: the ships are close (" + num4.ToString("0.00") + " m) but not side by side yet:the keels are " + HullAngle(hookPrey).ToString("0") + " deg off parallel (the limit is " + 10f.ToString("0") + ").");
		}
		bool flag3 = flag & flag2;
		if (flag3 && !tied)
		{
			tied = true;
			SeaLog.Info("pirates: the two ships are drawn together and tied: the sails are furled, both lose their way.");
		}
		if ((!boarded & flag3) && BoarderZdos().Count > 0)
		{
			Board(prey);
			boarded = true;
		}
	}

	private void Snap(float gap, string why)
	{
		SeaLog.Info("pirates: the harpoon rope is gone (" + why + ((gap >= 1000000f) ? "" : (", " + gap.ToString("0.0") + " m apart")) + "); they throw again in " + 10f.ToString("0") + " s.");
		ZDO zDO = view.GetZDO();
		zDO.Set(SeaNames.Key("hookprey"), ZDOID.None);
		zDO.Set(SeaNames.Key("hookholds"), 0);
		if (hookSpear != null && ZNetScene.instance != null)
		{
			ZNetScene.instance.Destroy(hookSpear);
		}
		hookSpear = null;
		hookPrey = null;
		hookRetryAt = Time.time + 10f;
		hookLanded = false;
		hookThrown = false;
		hookLocked = false;
		lineConnect = null;
		ropeReal = false;
		tied = false;
		mode = Mode.Alongside;
		modeSince = Time.time;
	}

	private void AttachRope(GameObject spear, Humanoid thrower)
	{
		ropeReal = false;
		lineConnect = null;
		SE_Harpooned sE_Harpooned = ((ObjectDB.instance != null) ? (ObjectDB.instance.GetStatusEffect("Harpooned".GetStableHashCode()) as SE_Harpooned) : null);
		if (sE_Harpooned == null)
		{
			SeaLog.Warn("pirates: the game has no Harpooned status effect: the rope is drawn by hand.");
			return;
		}
		hookSlackMax = sE_Harpooned.m_maxLineSlack;
		EffectList.EffectData[] effectPrefabs = sE_Harpooned.m_startEffects.m_effectPrefabs;
		foreach (EffectList.EffectData effectData in effectPrefabs)
		{
			if (effectData != null && !(effectData.m_prefab == null) && !(effectData.m_prefab.GetComponent<LineConnect>() == null))
			{
				Vector3 position = TailOf(spear);
				SeaLog.Info("pirates: the rope is tied " + Mathf.Abs(position.z).ToString("0.0") + " m behind the head of the spear.");
				GameObject gameObject = UnityEngine.Object.Instantiate(effectData.m_prefab, spear.transform.TransformPoint(position), spear.transform.rotation);
				ZNetView component = gameObject.GetComponent<ZNetView>();
				if (component != null && component.IsValid())
				{
					component.GetZDO().Persistent = false;
				}
				SeaHeld.Hold(gameObject, spear.transform);
				LineConnect component2 = gameObject.GetComponent<LineConnect>();
				component2.SetPeer(view);
				component2.m_childObject = "SeaHarpoonAnchor";
				component2.m_centerOfCharacter = false;
				lineConnect = component2;
				ropeReal = true;
				return;
			}
		}
		SeaLog.Warn("pirates: the harpoon's start effect has no rope in it: the rope is drawn by hand.");
	}

	private void DrawMine(float dt)
	{
		ZDO zDO = ((view != null && view.IsValid()) ? view.GetZDO() : null);
		if (zDO == null || zDO.GetInt(SeaNames.Key("hookholds")) != 1 || ZNetScene.instance == null)
		{
			return;
		}
		ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("hookprey"));
		GameObject gameObject = (zDOID.IsNone() ? null : ZNetScene.instance.FindInstance(zDOID));
		if (!(gameObject == null))
		{
			Ship component = gameObject.GetComponent<Ship>();
			ZNetView component2 = gameObject.GetComponent<ZNetView>();
			Rigidbody component3 = gameObject.GetComponent<Rigidbody>();
			if (!(component == null) && !(component3 == null) && !(component2 == null) && component2.IsValid() && component2.IsOwner())
			{
				LayAlongside(component, component3, theirsToo: true, dt);
			}
		}
	}

	private void HookTick(float dt)
	{
		ZDO zDO = view.GetZDO();
		int num = ((hookPrey != null && (tied || hookLocked)) ? 1 : 0);
		if (zDO.GetInt(SeaNames.Key("hookholds")) != num)
		{
			zDO.Set(SeaNames.Key("hookholds"), num);
		}
		if (hookPrey == null || !hookLanded)
		{
			return;
		}
		Ship ship = hookPrey;
		Rigidbody component = ship.GetComponent<Rigidbody>();
		ZNetView zNetView = ((component != null) ? component.GetComponent<ZNetView>() : null);
		if (zNetView != null && zNetView.IsValid() && !zNetView.GetZDO().HasOwner())
		{
			zNetView.ClaimOwnership();
		}
		bool flag = zNetView != null && zNetView.IsValid() && zNetView.IsOwner();
		if (tied || hookLocked)
		{
			LayAlongside(ship, component, flag, dt);
			return;
		}
		TurnToParallel(ship, dt);
		Vector3 vector = transform.TransformPoint(hookMine);
		Vector3 vector2 = ship.transform.TransformPoint(hookLocal) - vector;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		if (magnitude < 0.05f)
		{
			return;
		}
		Vector3 vector3 = vector2 / magnitude;
		float num2 = Mathf.Clamp01((Time.time - hookPullStart) / 6f);
		num2 = num2 * num2 * (3f - 2f * num2);
		float num3 = Mathf.Lerp(hookLen0, HalfWidth(this.ship) + 0.2f, num2);
		float num4 = Mathf.Min(Mathf.Max(0f, magnitude - num3), 4f);
		if (!(num4 <= 0f))
		{
			float num5 = body.mass * 0.25f * num4;
			body.AddForce(vector3 * num5, ForceMode.Force);
			diagOwnDv += vector3 * (0.25f * num4 * dt);
			if (flag)
			{
				component.AddForce(-vector3 * num5, ForceMode.Force);
			}
		}
	}

	private void LayAlongside(Ship other, Rigidbody otherBody, bool theirsToo, float dt)
	{
		Vector3 vector = SeaWater.Flat(ship.transform.forward);
		Vector3 vector2 = new Vector3(vector.z, 0f, 0f - vector.x);
		Vector3 lhs = other.transform.position - transform.position;
		lhs.y = 0f;
		float num = Vector3.Dot(lhs, vector2);
		float num2 = Vector3.Dot(lhs, vector);
		float num3 = HalfWidth(ship) + HalfWidth(other) + 0.2f;
		float num4 = ((num >= 0f) ? num3 : (0f - num3)) - num;
		float num5 = ((Mathf.Abs(num) < num3 - 0.5f) ? 0f : (0f - num2));
		Vector3 vector3 = Vector3.ClampMagnitude((vector2 * num4 + vector * num5) / 1.5f, 3f);
		ZNetView zNetView = ((otherBody != null) ? otherBody.GetComponent<ZNetView>() : null);
		bool flag = !theirsToo && zNetView != null && zNetView.IsValid() && zNetView.GetZDO().HasOwner();
		float num6 = ((theirsToo | flag) ? 0.5f : 0f);
		if (Owner)
		{
			Drive(body, -vector3 * (1f - num6), dt);
		}
		if (theirsToo)
		{
			Drive(otherBody, vector3 * num6, dt);
			FSpeed.SetValue(other, Ship.Speed.Stop);
		}
		float num7 = Vector3.SignedAngle(vector, SeaWater.Flat(other.transform.forward), Vector3.up);
		if (Mathf.Abs(num7) > 90f)
		{
			num7 = ((num7 > 0f) ? (num7 - 180f) : (num7 + 180f));
		}
		float num8 = Mathf.Clamp(num7 * (MathF.PI / 180f) / 1.5f, -0.5f, 0.5f);
		if (Owner)
		{
			Turn(body, num8 * (1f - num6), dt);
		}
		if (theirsToo)
		{
			Turn(otherBody, (0f - num8) * num6, dt);
		}
	}

	private static void Drive(Rigidbody b, Vector3 flat, float dt)
	{
		Vector3 linearVelocity = b.linearVelocity;
		Vector3 vector = Vector3.MoveTowards(new Vector3(linearVelocity.x, 0f, linearVelocity.z), flat, 4f * dt);
		b.linearVelocity = new Vector3(vector.x, linearVelocity.y, vector.z);
	}

	private static void Turn(Rigidbody b, float rate, float dt)
	{
		Vector3 angularVelocity = b.angularVelocity;
		angularVelocity.y = Mathf.MoveTowards(angularVelocity.y, rate, 1f * dt);
		b.angularVelocity = angularVelocity;
	}

	private void TurnToParallel(Ship other, float dt)
	{
		float num = Vector3.SignedAngle(SeaWater.Flat(ship.transform.forward), SeaWater.Flat(other.transform.forward), Vector3.up);
		if (Mathf.Abs(num) > 90f)
		{
			num = ((num > 0f) ? (num - 180f) : (num + 180f));
		}
		if (!(Mathf.Abs(num) <= 5f))
		{
			float target = Mathf.Clamp(num * (MathF.PI / 180f) * 0.8f, -0.12f, 0.12f);
			Vector3 angularVelocity = body.angularVelocity;
			angularVelocity.y = Mathf.MoveTowards(angularVelocity.y, target, 0.12f * dt);
			body.angularVelocity = angularVelocity;
		}
	}

	private static void LoseWay(Rigidbody b, float dt)
	{
		Vector3 linearVelocity = b.linearVelocity;
		Vector3 vector = Vector3.MoveTowards(new Vector3(linearVelocity.x, 0f, linearVelocity.z), Vector3.zero, 1.5f * dt);
		b.linearVelocity = new Vector3(vector.x, linearVelocity.y, vector.z);
	}

	private void DrawRope()
	{
		if (ropeReal)
		{
			if (rope != null)
			{
				rope.enabled = false;
			}
			return;
		}
		ZDO zDO = ((view != null && view.IsValid()) ? view.GetZDO() : null);
		ZDOID id = zDO?.GetZDOID(SeaNames.Key("hookprey")) ?? ZDOID.None;
		long num = zDO?.GetLong(SeaNames.Key("hookat"), 0L) ?? 0;
		if (id.IsNone() || num == 0L || ZNet.instance == null || ZNetScene.instance == null || ZNet.instance.GetTime().Ticks < num)
		{
			if (rope != null)
			{
				rope.enabled = false;
			}
			return;
		}
		GameObject gameObject = ZNetScene.instance.FindInstance(id);
		if (gameObject == null)
		{
			if (rope != null)
			{
				rope.enabled = false;
			}
			return;
		}
		GameObject gameObject2 = ZNetScene.instance.FindInstance(zDO.GetZDOID(SeaNames.Key("hookspear")));
		Vector3 a = ((anchor != null) ? anchor.position : (transform.position + Vector3.up * 2.2f));
		Vector3 b = ((gameObject2 != null) ? gameObject2.transform.TransformPoint(TailOf(gameObject2)) : gameObject.transform.TransformPoint(new Vector3(zDO.GetFloat(SeaNames.Key("hookx")), zDO.GetFloat(SeaNames.Key("hooky")), zDO.GetFloat(SeaNames.Key("hookz")))));
		if (rope == null)
		{
			GameObject gameObject3 = new GameObject("SeaHarpoonRope");
			gameObject3.transform.SetParent(transform, worldPositionStays: false);
			rope = gameObject3.AddComponent<LineRenderer>();
			rope.positionCount = 7;
			rope.useWorldSpace = true;
			rope.numCapVertices = 2;
			rope.shadowCastingMode = ShadowCastingMode.Off;
			rope.widthMultiplier = 0.09f;
			if (ropeMaterial == null)
			{
				ropeMaterial = new Material(Shader.Find("Sprites/Default"))
				{
					color = new Color(0.35f, 0.27f, 0.18f)
				};
			}
			rope.sharedMaterial = ropeMaterial;
		}
		rope.enabled = true;
		float num2 = Mathf.Clamp(1.4f - Vector3.Distance(a, b) * 0.08f, 0.15f, 1.4f);
		for (int i = 0; i < 7; i++)
		{
			float num3 = (float)i / 6f;
			rope.SetPosition(i, Vector3.Lerp(a, b, num3) + Vector3.down * num2 * 4f * num3 * (1f - num3));
		}
	}

	internal static float HalfBeam(Ship s)
	{
		BoxCollider boxCollider = ((s != null) ? s.m_floatCollider : null);
		if (!(boxCollider != null))
		{
			return 2f;
		}
		return boxCollider.size.x * 0.5f * Mathf.Abs(boxCollider.transform.lossyScale.x);
	}

	private float Gap(Ship other)
	{
		BoxCollider floatCollider = ship.m_floatCollider;
		BoxCollider boxCollider = ((other != null) ? other.m_floatCollider : null);
		if (floatCollider == null || boxCollider == null)
		{
			return float.MaxValue;
		}
		Vector3 vector = floatCollider.ClosestPoint(other.transform.position);
		Vector3 b = boxCollider.ClosestPoint(vector);
		vector.y = 0f;
		b.y = 0f;
		return Vector3.Distance(vector, b);
	}

	private List<ZDO> BoarderZdos()
	{
		List<ZDO> list = new List<ZDO>();
		ZDO zDO = view.GetZDO();
		for (int i = 1; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (zDOID.IsNone())
			{
				continue;
			}
			ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
			if (zDO2 != null && !(zDO2.GetFloat(ZDOVars.s_health, 1f) <= 0f) && zDO2.GetInt(SeaNames.Key("boarded")) != 1 && zDO2.GetInt(SeaNames.Key("seated")) != 1)
			{
				GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(zDO2.GetPrefab()) : null);
				if (!(gameObject == null) && gameObject.name.IndexOf("Archer", StringComparison.Ordinal) < 0 && gameObject.name.IndexOf("Mage", StringComparison.Ordinal) < 0)
				{
					list.Add(zDO2);
				}
			}
		}
		return list;
	}

	private void Board(Ship preyShip)
	{
		List<ZDO> list = BoarderZdos();
		ZNetView zNetView = ((preyShip != null) ? preyShip.GetComponent<ZNetView>() : null);
		if (list.Count == 0 || zNetView == null || !zNetView.IsValid() || ZNet.instance == null)
		{
			return;
		}
		long ticks = ZNet.instance.GetTime().Ticks;
		float num = 0f;
		view.GetZDO().Set(SeaNames.Key("fight"), 1);
		view.GetZDO().Set(SeaNames.Key("boardingdone"), 1);
		view.GetZDO().Set(SeaNames.Key("boardedship"), zNetView.GetZDO().m_uid);
		ZDOID zDOID = view.GetZDO().GetZDOID(SeaNames.Key("crew0"));
		ZDO zDO = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
		if (zDO != null && zDO.GetFloat(ZDOVars.s_health, 1f) > 0f && zDO.GetInt(SeaNames.Key("boarded")) != 1 && !list.Contains(zDO))
		{
			list.Add(zDO);
		}
		foreach (ZDO item in list)
		{
			if (!item.IsOwner())
			{
				item.SetOwner(ZDOMan.GetSessionID());
			}
			item.Set(SeaNames.Key("prey"), zNetView.GetZDO().m_uid);
			item.Set(SeaNames.Key("boardAt"), ticks + (long)(num * 10000000f));
			num += UnityEngine.Random.Range(0.35f, 0.9f);
		}
		SeaLog.Info("boarding: " + list.Count + " man/men of a pirate ship go over to " + Utils.GetPrefabName(preyShip.gameObject) + ".");
	}

	private void FollowPlayer()
	{
		if (Time.time < nextFollow)
		{
			return;
		}
		nextFollow = Time.time + 0.5f;
		ZDO zDO = view.GetZDO();
		if (zDO.GetInt(SeaNames.Key("boardingdone")) != 1 || ZNet.instance == null || ZNetScene.instance == null)
		{
			return;
		}
		ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("boardedship"));
		GameObject gameObject = (zDOID.IsNone() ? null : ZNetScene.instance.FindInstance(zDOID));
		Ship ship = ((gameObject != null) ? gameObject.GetComponent<Ship>() : null);
		if (ship == null)
		{
			return;
		}
		Ship ship2 = null;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer == null || allPlayer.IsDead())
			{
				continue;
			}
			Ship standingOnShip = allPlayer.GetStandingOnShip();
			if (!(standingOnShip != this.ship) || !(standingOnShip != ship))
			{
				ship2 = standingOnShip;
				if (allPlayer == Player.m_localPlayer)
				{
					break;
				}
			}
		}
		ZNetView zNetView = ((ship2 != null) ? ship2.GetComponent<ZNetView>() : null);
		if (zNetView == null || !zNetView.IsValid())
		{
			return;
		}
		long ticks = ZNet.instance.GetTime().Ticks;
		float num = 0f;
		int num2 = 0;
		for (int num3 = 4; num3 >= 0; num3--)
		{
			ZDOID zDOID2 = zDO.GetZDOID(SeaNames.Key("crew" + num3));
			if (!zDOID2.IsNone())
			{
				ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID2);
				GameObject gameObject2 = ((zDO2 != null) ? ZNetScene.instance.FindInstance(zDOID2) : null);
				Character character = ((gameObject2 != null) ? gameObject2.GetComponent<Character>() : null);
				if (!(character == null) && !character.IsDead() && zDO2.GetLong(SeaNames.Key("boardAt"), 0L) == 0L && (!followOrdered.TryGetValue(zDOID2, out var value) || !(Time.time - value < 3f)))
				{
					Ship ship3 = DeckPost.DeckOf(character);
					if (!(ship3 == null) && !(ship3 == ship2))
					{
						if (!zDO2.IsOwner())
						{
							zDO2.SetOwner(ZDOMan.GetSessionID());
						}
						zDO2.Set(SeaNames.Key("prey"), zNetView.GetZDO().m_uid);
						zDO2.Set(SeaNames.Key("boardAt"), ticks + (long)(num * 10000000f));
						followOrdered[zDOID2] = Time.time + num;
						num += UnityEngine.Random.Range(0.35f, 0.9f);
						num2++;
					}
				}
			}
		}
		if (num2 > 0)
		{
			SeaLog.Info("boarding: " + num2 + " man/men follow the player to the " + ((ship2 == this.ship) ? "pirate ship" : "boarded ship") + ".");
		}
	}

	private Ship FindPrey()
	{
		Ship result = null;
		float num = 202500f;
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (!(ship == null) && !(ship == this.ship) && ship.HasPlayerOnboard() && !Is(ship))
			{
				float sqrMagnitude = (ship.transform.position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = ship;
				}
			}
		}
		return result;
	}

	private bool HelmManned()
	{
		ZDO zDO = view.GetZDO();
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (!zDOID.IsNone())
			{
				ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
				if (zDO2 != null && zDO2.GetFloat(ZDOVars.s_health, 1f) > 0f && zDO2.GetInt(SeaNames.Key("seated")) == 1)
				{
					return true;
				}
			}
		}
		return false;
	}

	private float Alive()
	{
		ZDO zDO = view.GetZDO();
		int num = zDO.GetInt(SeaNames.Key("crewn"));
		if (num <= 0)
		{
			return 0f;
		}
		int num2 = 0;
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (!zDOID.IsNone())
			{
				ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
				if (zDO2 != null && zDO2.GetFloat(ZDOVars.s_health, 1f) > 0f)
				{
					num2++;
				}
			}
		}
		return Mathf.Clamp01((float)num2 / (float)num);
	}

	private bool ShouldRelease()
	{
		float num = float.MaxValue;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			float num2 = Vector3.Distance(allPlayer.transform.position, transform.position);
			if (num2 < num)
			{
				num = num2;
			}
		}
		if (num > SeaSettings.Release)
		{
			return true;
		}
		if (idleSince > 0f && Time.time - idleSince > 75f && num > 120f)
		{
			return true;
		}
		return false;
	}

	private void OnCollisionEnter(Collision c)
	{
		DiagTouch(c);
		if (!Owner || Yielded || mode == Mode.Lost || mode == Mode.Hook || circling || returning() || Fight() || !manned)
		{
			return;
		}
		Ship ship = ((c.collider != null) ? c.collider.GetComponentInParent<Ship>() : null);
		if (ship == null || ship == this.ship || Is(ship) || Time.time - lastHit < 3f)
		{
			return;
		}
		float magnitude = c.relativeVelocity.magnitude;
		if (!(magnitude < 1.6f))
		{
			lastHit = Time.time;
			WearNTear component = ship.GetComponent<WearNTear>();
			if (component != null)
			{
				float num = Mathf.Clamp(0.035f * magnitude / 4f, 0.02f, 0.1f) * SeaSettings.PirateHullDamage * SeaTiers.Of(tier).Ram;
				HitData hitData = new HitData();
				hitData.m_damage.m_blunt = component.m_health * num;
				hitData.m_point = ((c.contactCount > 0) ? c.GetContact(0).point : ship.transform.position);
				hitData.m_dir = (ship.transform.position - transform.position).normalized;
				hitData.m_pushForce = 0f;
				component.Damage(hitData);
			}
			rams++;
			mode = Mode.Backoff;
			modeSince = Time.time;
		}
	}

	private void OnHullDestroyed()
	{
		DropHook();
		if (Owner)
		{
			DropContractCargo();
		}
	}

	private void DropContractCargo()
	{
		if (!(view == null) && view.IsValid())
		{
			ZDO zDO = view.GetZDO();
			string text = zDO.GetString(SeaKeys.Contract);
			if (text.Length != 0 && zDO.GetInt(SeaKeys.ContractDropped) != 1)
			{
				zDO.Set(SeaKeys.ContractDropped, 1);
				SeaContractCargo.Drop(transform.position, text, zDO.GetLong(SeaKeys.ContractOwner, 0L), zDO.GetInt(SeaKeys.ContractBarrel) == 1);
			}
		}
	}

	private void DropHook()
	{
		try
		{
			if (view != null && view.IsValid() && view.IsOwner())
			{
				ZDO zDO = view.GetZDO();
				zDO.Set(SeaNames.Key("hookprey"), ZDOID.None);
				zDO.Set(SeaNames.Key("hookat"), 0L);
				zDO.Set(SeaNames.Key("hookholds"), 0);
			}
			if (hookSpear != null && ZNetScene.instance != null)
			{
				ZNetScene.instance.Destroy(hookSpear);
			}
		}
		catch (Exception)
		{
		}
		hookSpear = null;
		hookPrey = null;
		hookLanded = false;
		hookThrown = false;
		hookLocked = false;
		lineConnect = null;
		ropeReal = false;
		tied = false;
		if (rope != null)
		{
			rope.enabled = false;
		}
	}

	private void Release()
	{
		SeaLog.Info("pirates: a ship of tier " + tier + " is let go (no one near).");
		DestroyCrew();
		ZNetScene.instance.Destroy(gameObject);
	}

	private void DestroyCrew()
	{
		ZDO zDO = view.GetZDO();
		for (int i = 0; i < 5; i++)
		{
			ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
			if (zDOID.IsNone())
			{
				continue;
			}
			GameObject gameObject = ZNetScene.instance.FindInstance(zDOID);
			if (gameObject != null)
			{
				ZNetScene.instance.Destroy(gameObject);
				continue;
			}
			ZDO zDO2 = ZDOMan.instance.GetZDO(zDOID);
			if (zDO2 != null)
			{
				ZDOMan.instance.DestroyZDO(zDO2);
			}
		}
	}
}
