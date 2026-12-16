using System.Collections;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class BallistaRig : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "ballista";

	internal Vector3 Base;

	internal Vector3 Anchor;

	internal string RopeItem = "Chain";

	private static readonly Vector3 Muzzle = new Vector3(0f, 1.85f, 0.75f);

	private const float Hang = 1.8f;

	private const float CrossSpeed = 2.2f;

	private static readonly FieldInfo GroundTouch = AccessTools.Field(typeof(Character), "m_lastGroundTouch");

	private static readonly FieldInfo AirAltitude = AccessTools.Field(typeof(Character), "m_maxAirAltitude");

	private bool crossing;

	private Transform yaw;

	private GameObject model;

	private GameObject loadedBolt;

	private GameObject bolt;

	private GameObject rope;

	private Vector3 boltFrom;

	private Vector3 boltTo;

	private float flightStart = -1000f;

	private string seen = "";

	private bool started;

	private bool builtRope;

	private static readonly Quaternion BoltTurn = Quaternion.Euler(0f, 180f, 0f);

	private static readonly Vector3 BoltShaft = new Vector3(0f, 0.245f, 0f);

	private bool Loaded => State.GetInt(State.K(Id, "ld")) == 1;

	private bool Strung => State.GetInt(State.K(Id, "rope")) == 1;

	private Vector3 RopeFrom => yaw.localPosition + yaw.localRotation * Muzzle;

	private Vector3 RopeEnd => new Vector3(Anchor.x, (yaw != null) ? RopeFrom.y : (Base.y + Muzzle.y), Anchor.z);

	private void Start()
	{
		yaw = new GameObject("BallistaYaw").transform;
		yaw.SetParent(base.transform, worldPositionStays: false);
		yaw.localPosition = Base;
		Vector3 vector = Anchor - Base;
		vector.y = 0f;
		yaw.localRotation = ((vector.sqrMagnitude > 0.01f) ? Quaternion.LookRotation(vector.normalized) : Quaternion.identity);
		model = Scenery.Decor("piece_turret", yaw, Vector3.zero, Quaternion.identity, Vector3.one);
		if (model != null)
		{
			Transform[] componentsInChildren = model.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "Bolt Wood" || transform.name == "Bolt Flametal" || transform.name == "Bolt Bloodgold")
				{
					transform.gameObject.SetActive(value: false);
				}
				else if (transform.name == "Bolt Black Metal")
				{
					loadedBolt = transform.gameObject;
				}
			}
		}
		Use.On(Scenery.Body("BallistaBody", yaw, new Vector3(0f, 1f, 0.3f), new Vector3(3f, 2.2f, 2.8f), "piece"), Host.T("Ballista"), HoverText, Interact, LoadItem);
	}

	private string HoverText()
	{
		if (Strung)
		{
			return "";
		}
		if (Loaded)
		{
			return Host.T("Fire the ballista");
		}
		if (Use.Carried(Player.m_localPlayer, RopeItem) == null)
		{
			return Host.F("Load the rope (carry a {0} here)", RopeItem);
		}
		return Host.F("Load the rope ({0})", RopeItem);
	}

	private bool Interact(Humanoid user)
	{
		if (State == null || !State.Valid || Strung)
		{
			return false;
		}
		if (Loaded)
		{
			Fire(user);
			return true;
		}
		ItemDrop.ItemData itemData = Use.Carried(user, RopeItem);
		if (itemData == null)
		{
			user.Message(MessageHud.MessageType.Center, Host.F("The ballista needs a rope to shoot: find a {0}.", RopeItem));
			return true;
		}
		return LoadItem(user, itemData);
	}

	private bool LoadItem(Humanoid user, ItemDrop.ItemData item)
	{
		if (Strung || item == null || item.m_dropPrefab == null || item.m_dropPrefab.name != RopeItem)
		{
			return false;
		}
		if (Loaded)
		{
			user.Message(MessageHud.MessageType.Center, Host.T("Already loaded."));
			return true;
		}
		if (!user.GetInventory().RemoveOneItem(item))
		{
			return false;
		}
		State.Set(State.K(Id, "ld"), 1);
		Fx.Play("fx_turret_reload", yaw.position + Vector3.up * 2f, Quaternion.identity, 4f);
		return true;
	}

	private void Fire(Humanoid user)
	{
		if (State != null && State.Valid && !Strung)
		{
			if (!Loaded)
			{
				user.Message(MessageHud.MessageType.Center, Host.T("No rope is loaded."));
				return;
			}
			State.Set(State.K(Id, "ld"), 0);
			State.Set(State.K(Id, "sh"), RoomState.Now().ToString(CultureInfo.InvariantCulture));
		}
	}

	private void Update()
	{
		if (State == null || !State.Valid || yaw == null)
		{
			return;
		}
		string text = State.GetString(State.K(Id, "sh"));
		if (text != seen)
		{
			seen = text;
			if (started && long.TryParse(text, out var result) && RoomState.Since(result) < 20.0)
			{
				flightStart = Time.time - (float)RoomState.Since(result);
				boltFrom = yaw.TransformPoint(Muzzle);
				boltTo = transform.TransformPoint(RopeEnd);
				if (bolt != null)
				{
					Object.Destroy(bolt);
				}
				bolt = Scenery.Decor("TurretBolt", transform, Vector3.zero, Quaternion.identity, Vector3.one);
				Fx.Play("fx_turret_fire", boltFrom, Quaternion.identity, 4f);
				Fx.Shake(boltFrom, 20f, 0.08f);
			}
		}
		started = true;
		if (loadedBolt != null)
		{
			loadedBolt.SetActive(Loaded && !Strung);
		}
		float num = Time.time - flightStart;
		if (bolt != null && !Strung)
		{
			float num2 = Mathf.Clamp01(num / 0.6f);
			bolt.transform.position = Vector3.Lerp(boltFrom, boltTo, num2);
			Vector3 normalized = (boltTo - boltFrom).normalized;
			if (normalized.sqrMagnitude > 0f)
			{
				bolt.transform.rotation = Quaternion.LookRotation(normalized) * BoltTurn;
			}
			bolt.transform.position -= bolt.transform.rotation * BoltShaft;
			if (num2 >= 1f)
			{
				State.Set(State.K(Id, "rope"), 1);
			}
		}
		if (Strung && !builtRope)
		{
			BuildRope();
		}
	}

	private void BuildRope()
	{
		builtRope = true;
		Vector3 ropeFrom = RopeFrom;
		Vector3 ropeEnd = RopeEnd;
		Vector3 vector = ropeEnd - ropeFrom;
		float magnitude = vector.magnitude;
		Vector3 vector2 = vector / Mathf.Max(0.01f, magnitude);
		if (bolt == null)
		{
			bolt = Scenery.Decor("TurretBolt", transform, ropeEnd, Quaternion.identity, Vector3.one);
			if (bolt != null)
			{
				bolt.transform.localRotation = Quaternion.LookRotation(vector2) * BoltTurn;
				bolt.transform.localPosition = ropeEnd - bolt.transform.localRotation * BoltShaft;
			}
		}
		rope = new GameObject("Rope");
		rope.transform.SetParent(transform, worldPositionStays: false);
		int num = Mathf.CeilToInt(magnitude / 2f);
		float num2 = magnitude / (float)num;
		for (int i = 0; i < num; i++)
		{
			Scenery.Decor("ashwood_pole_2m", rope.transform, ropeFrom + vector2 * (num2 * ((float)i + 0.5f)), Quaternion.FromToRotation(Vector3.up, vector2), new Vector3(0.18f, num2 / 2.04f, 0.18f));
		}
		Vector3 vector3 = Vector3.down * 0.6f;
		Use.Make(rope.transform, Host.T("Rope"), ropeFrom + vector2 * 1.8f + vector3, new Vector3(1.4f, 1.6f, 1.4f), () => (!crossing) ? Host.T("Cross on the rope") : "", (Humanoid user) => Cross(user, outward: true));
		Use.Make(rope.transform, Host.T("Rope"), ropeEnd - vector2 * 1f + vector3, new Vector3(1.4f, 1.6f, 1.4f), () => (!crossing) ? Host.T("Cross on the rope") : "", (Humanoid user) => Cross(user, outward: false));
		Fx.Play("sfx_metalgate_close", transform.TransformPoint(ropeEnd), Quaternion.identity, 4f);
	}

	private bool Cross(Humanoid user, bool outward)
	{
		Player player = user as Player;
		if (player == null || player != Player.m_localPlayer || crossing || !Strung)
		{
			return false;
		}
		Vector3 vector = transform.TransformPoint(outward ? RopeFrom : RopeEnd);
		Vector3 vector2 = transform.TransformPoint(outward ? RopeEnd : RopeFrom);
		Vector3 normalized = (vector2 - vector).normalized;
		Vector3 vector3 = Vector3.down * 1.8f;
		float num = (outward ? 1.6f : 0.8f);
		float num2 = (outward ? 0.8f : 1.6f);
		Vector3[] array = new Vector3[3]
		{
			player.transform.position,
			vector + normalized * num + vector3,
			vector2 - normalized * num2 + vector3
		};
		if (Vector3.Distance(array[0], array[1]) > 4f)
		{
			user.Message(MessageHud.MessageType.Center, Host.T("Too far from the rope."));
			return false;
		}
		StartCoroutine(Carry(player, array, normalized));
		return true;
	}

	private IEnumerator Carry(Player player, Vector3[] way, Vector3 dir)
	{
		crossing = true;
		Rigidbody body = player.GetComponent<Rigidbody>();
		Vector3 look = new Vector3(dir.x, 0f, dir.z);
		RopeArms arms = player.gameObject.AddComponent<RopeArms>();
		arms.Rope = 1.8f;
		for (int i = 1; i < way.Length; i++)
		{
			if (!(player != null))
			{
				break;
			}
			if (player.IsDead())
			{
				break;
			}
			float length = Vector3.Distance(way[i - 1], way[i]);
			float done = 0f;
			while (done < length && player != null && !player.IsDead())
			{
				done += 2.2f * Time.fixedDeltaTime;
				arms.Travelled += 2.2f * Time.fixedDeltaTime;
				arms.Along = (way[i] - way[i - 1]).normalized;
				Vector3 position = (body.position = Vector3.Lerp(way[i - 1], way[i], Mathf.Clamp01(done / Mathf.Max(length, 0.01f))));
				player.transform.position = position;
				body.linearVelocity = Vector3.zero;
				if (GroundTouch != null)
				{
					GroundTouch.SetValue(player, 0f);
				}
				if (AirAltitude != null)
				{
					AirAltitude.SetValue(player, position.y);
				}
				if (look.sqrMagnitude > 0.01f)
				{
					player.transform.rotation = Quaternion.LookRotation(look);
				}
				yield return new WaitForFixedUpdate();
			}
		}
		if (arms != null)
		{
			Object.Destroy(arms);
		}
		if (player != null)
		{
			body.linearVelocity = Vector3.zero;
			if (AirAltitude != null)
			{
				AirAltitude.SetValue(player, player.transform.position.y);
			}
		}
		crossing = false;
	}
}
