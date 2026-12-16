using System;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaDiag
{
	private static readonly AccessTools.FieldRef<Character, Rigidbody> GroundBody = Ref<Rigidbody>("m_lastGroundBody");

	private static readonly AccessTools.FieldRef<Character, Rigidbody> AttachBody = Ref<Rigidbody>("m_lastAttachBody");

	private static readonly AccessTools.FieldRef<Character, float> GroundTimer = Ref<float>("m_groundForceTimer");

	private static readonly AccessTools.FieldRef<Character, float> GroundTouch = Ref<float>("m_lastGroundTouch");

	private static readonly PropertyInfo ShipVolumes = typeof(Character).GetProperty("InNumShipVolumes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	internal static GameObject Recorder;

	internal static bool Paused = true;

	private static AccessTools.FieldRef<Character, T> Ref<T>(string name)
	{
		try
		{
			return AccessTools.FieldRefAccess<Character, T>(name);
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static void Ensure()
	{
		if (!Paused && !(Recorder != null))
		{
			Recorder = new GameObject("SeaDiagRecorder");
			UnityEngine.Object.DontDestroyOnLoad(Recorder);
			Recorder.AddComponent<SeaDiagRecorder>();
		}
	}

	internal static string Switch(string mode)
	{
		if (mode == "on")
		{
			Paused = false;
			Ensure();
			return "diag is ON until 'sea pirate diag off' or the end of the game.";
		}
		if (mode == "off")
		{
			Paused = true;
			return "diag is off until 'sea pirate diag on'.";
		}
		Snapshot();
		return "diag: a full snapshot is in the log ('diag' lines).";
	}

	private static void Line(string text)
	{
		SeaLog.Info("diag " + text);
	}

	private static string Where(Collider c)
	{
		if (c == null)
		{
			return "none";
		}
		StringBuilder stringBuilder = new StringBuilder(c.name);
		Transform parent = c.transform.parent;
		int num = 0;
		while (parent != null && num++ < 4)
		{
			stringBuilder.Insert(0, parent.name + "/");
			parent = parent.parent;
		}
		return stringBuilder?.ToString() + " [" + c.GetType().Name.Replace("Collider", "") + (c.isTrigger ? " TRIGGER" : "") + " L" + LayerMask.LayerToName(c.gameObject.layer) + "]";
	}

	internal static void PlayerJolt(Player player, string what, Vector3 dv, float jump)
	{
		Ship ship = NearestHull(player.transform.position);
		StringBuilder stringBuilder = new StringBuilder("diag " + what + ": velocity change (" + dv.x.ToString("0.0") + ", " + dv.y.ToString("0.0") + ", " + dv.z.ToString("0.0") + ") = " + dv.magnitude.ToString("0.0") + " m/s, place jump " + jump.ToString("0.0") + " m | " + Man(player, ship));
		stringBuilder.Append(" | ground collider ").Append(Where(player.GetLastGroundCollider()));
		Collider[] array = Physics.OverlapSphere(player.transform.position + Vector3.up * 1f, 1f, -1, QueryTriggerInteraction.Ignore);
		int num = 0;
		stringBuilder.Append(" | touching:");
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null) && !collider.transform.IsChildOf(player.transform))
			{
				if (num++ >= 8)
				{
					stringBuilder.Append(" ...");
					break;
				}
				stringBuilder.Append(' ').Append(Where(collider)).Append(" of ")
					.Append((collider.attachedRigidbody != null) ? collider.attachedRigidbody.name : "no body")
					.Append(';');
			}
		}
		if (num == 0)
		{
			stringBuilder.Append(" nothing");
		}
		stringBuilder.Append(" | men within 3 m:");
		int num2 = 0;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && !(allCharacter == player) && !((allCharacter.transform.position - player.transform.position).sqrMagnitude > 9f))
			{
				DeckPost deckPost = DeckPost.Of(allCharacter);
				Rigidbody component = allCharacter.GetComponent<Rigidbody>();
				stringBuilder.Append(' ').Append(Utils.GetPrefabName(allCharacter.gameObject)).Append(' ')
					.Append(Vector3.Distance(allCharacter.transform.position, player.transform.position).ToString("0.0"))
					.Append(" m")
					.Append((deckPost != null) ? (" " + deckPost.Where()) : "")
					.Append((component != null) ? (" speed " + component.linearVelocity.magnitude.ToString("0.0") + (component.isKinematic ? " kinematic" : "")) : "")
					.Append(';');
				num2++;
			}
		}
		if (num2 == 0)
		{
			stringBuilder.Append(" none");
		}
		Rigidbody rigidbody = ((ship != null) ? ship.GetComponent<Rigidbody>() : null);
		if (rigidbody != null)
		{
			stringBuilder.Append(" | hull velocity ").Append(rigidbody.linearVelocity.magnitude.ToString("0.0")).Append(" m/s, up ")
				.Append(rigidbody.linearVelocity.y.ToString("0.0"));
		}
		SeaLog.Info(stringBuilder.ToString());
	}

	internal static void PlayerHigh(Player player, Ship hull, float height)
	{
		SeaLog.Info("diag HIGH: the player stands " + height.ToString("0.0") + " m over the keel of " + Utils.GetPrefabName(hull.gameObject) + " | ground collider " + Where(player.GetLastGroundCollider()) + " | " + Man(player, hull));
	}

	internal static void Snapshot()
	{
		Player localPlayer = Player.m_localPlayer;
		Line("---- snapshot, " + PirateShip.All.Count + " pirate ship(s), game time " + Time.time.ToString("0.0") + " s, water level " + SeaWater.Level.ToString("0.00"));
		if (localPlayer != null)
		{
			Ship standingOnShip = localPlayer.GetStandingOnShip();
			Line("player " + Man(localPlayer, (standingOnShip != null) ? standingOnShip : NearestHull(localPlayer.transform.position)));
		}
		foreach (PirateShip item in PirateShip.All)
		{
			if (item == null)
			{
				continue;
			}
			Ship component = item.GetComponent<Ship>();
			Line(HullText(item, component, 0f));
			Line("hull of " + Utils.GetPrefabName(item.gameObject) + ": " + Colliders(component));
			ZNetView component2 = item.GetComponent<ZNetView>();
			ZDO zDO = ((component2 != null && component2.IsValid()) ? component2.GetZDO() : null);
			if (zDO == null)
			{
				Line("hull has no network object");
				continue;
			}
			Line("hull zdo: tier " + zDO.GetInt(SeaNames.Key("tier")) + ", style " + zDO.GetInt(SeaNames.Key("style")) + " (0 = ram, 1 = boarding, 2 = circling), crewn " + zDO.GetInt(SeaNames.Key("crewn")) + ", addons '" + zDO.GetString(PirateAddons.Key) + "', owner " + (item.Owner ? "me" : "another peer"));
			for (int i = 0; i < 5; i++)
			{
				ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
				if (zDOID.IsNone())
				{
					Line("seat " + i + ": no man");
					continue;
				}
				GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zDOID) : null);
				ZDO zDO2 = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(zDOID) : null);
				if (gameObject == null)
				{
					string[] array = new string[6]
					{
						"seat ",
						i.ToString(),
						": ",
						null,
						null,
						null
					};
					ZDOID zDOID2 = zDOID;
					array[3] = zDOID2.ToString();
					array[4] = " not loaded here";
					array[5] = ((zDO2 != null) ? (", hp " + zDO2.GetFloat(ZDOVars.s_health, -1f).ToString("0") + ", boarded " + zDO2.GetInt(SeaNames.Key("boarded"))) : ", no zdo (gone)");
					Line(string.Concat(array));
				}
				else
				{
					Character component3 = gameObject.GetComponent<Character>();
					Line("seat " + i + ": " + ((component3 != null) ? Man(component3, component) : (gameObject.name + " is not a character")));
				}
			}
		}
	}

	internal static Ship NearestHull(Vector3 at)
	{
		Ship result = null;
		float num = 3600f;
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (!(ship == null))
			{
				float sqrMagnitude = (ship.transform.position - at).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = ship;
				}
			}
		}
		return result;
	}

	private static string Colliders(Ship ship)
	{
		if (ship == null)
		{
			return "no ship";
		}
		StringBuilder stringBuilder = new StringBuilder();
		int num = 0;
		Collider[] componentsInChildren = ship.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (num++ >= 14)
			{
				stringBuilder.Append(" ...");
				break;
			}
			stringBuilder.Append(collider.name).Append('[').Append(collider.GetType().Name.Replace("Collider", ""))
				.Append(collider.isTrigger ? " TRIGGER" : "")
				.Append(" L")
				.Append(LayerMask.LayerToName(collider.gameObject.layer))
				.Append(collider.enabled ? "" : " off")
				.Append("] ");
		}
		return stringBuilder.ToString().TrimEnd();
	}

	internal static string HullText(PirateShip pirate, Ship ship, float previousSpeed)
	{
		Rigidbody rigidbody = ((ship != null) ? ship.GetComponent<Rigidbody>() : null);
		if (rigidbody == null)
		{
			return "hull ?";
		}
		Vector3 rhs = SeaWater.Flat(ship.transform.forward);
		float num = Vector3.Dot(rigidbody.linearVelocity, rhs);
		float num2 = Vector3.SignedAngle(Vector3.up, Vector3.ProjectOnPlane(ship.transform.up, ship.transform.forward), ship.transform.forward);
		float num3 = Vector3.SignedAngle(Vector3.up, Vector3.ProjectOnPlane(ship.transform.up, ship.transform.right), ship.transform.right);
		return "hull " + Utils.GetPrefabName(ship.gameObject) + " " + pirate.Status() + " | " + pirate.DiagText() + " | along " + num.ToString("0.00") + " m/s, side " + Vector3.Dot(rigidbody.linearVelocity, ship.transform.right).ToString("0.00") + ", up " + rigidbody.linearVelocity.y.ToString("0.00") + ", yaw " + rigidbody.angularVelocity.y.ToString("0.0") + " rad/s, roll " + num2.ToString("0.0") + ", pitch " + num3.ToString("0.0") + ", y " + ship.transform.position.y.ToString("0.00") + ", mass " + rigidbody.mass.ToString("0") + ((previousSpeed != 0f) ? (", accel " + ((num - previousSpeed) / 0.1f).ToString("0.00") + " m/s2") : "");
	}

	internal static string Man(Character c, Ship ship)
	{
		if (c == null)
		{
			return "(none)";
		}
		Rigidbody component = c.GetComponent<Rigidbody>();
		Vector3 position = c.transform.position;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(Utils.GetPrefabName(c.gameObject)).Append(" hp ").Append(c.GetHealth().ToString("0"))
			.Append(c.IsDead() ? " DEAD" : "");
		Rigidbody rigidbody = ((GroundBody != null) ? GroundBody(c) : null);
		Rigidbody rigidbody2 = ((AttachBody != null) ? AttachBody(c) : null);
		Ship standingOnShip = c.GetStandingOnShip();
		Rigidbody rigidbody3 = ((ship != null) ? ship.GetComponent<Rigidbody>() : null);
		if (ship != null)
		{
			BoxCollider floatCollider = ship.m_floatCollider;
			Vector3 vector = ship.transform.InverseTransformPoint(position);
			stringBuilder.Append(" | on ").Append(Utils.GetPrefabName(ship.gameObject)).Append(" local (")
				.Append(vector.x.ToString("0.0"))
				.Append(", ")
				.Append(vector.y.ToString("0.0"))
				.Append(", ")
				.Append(vector.z.ToString("0.0"))
				.Append(")");
			if (floatCollider != null)
			{
				Vector3 vector2 = floatCollider.transform.InverseTransformPoint(position) - floatCollider.center;
				Vector3 lossyScale = floatCollider.transform.lossyScale;
				float num = (floatCollider.size.x * 0.5f - Mathf.Abs(vector2.x)) * Mathf.Abs(lossyScale.x);
				float num2 = (floatCollider.size.z * 0.5f - Mathf.Abs(vector2.z)) * Mathf.Abs(lossyScale.z);
				stringBuilder.Append(", to the edge of the footprint x ").Append(num.ToString("0.0")).Append(" z ")
					.Append(num2.ToString("0.0"))
					.Append((num < 0f || num2 < 0f) ? " (OUTSIDE)" : "");
			}
		}
		stringBuilder.Append(" | above water ").Append((position.y - SeaWater.Level).ToString("0.00"));
		stringBuilder.Append(" | swimming ").Append(c.IsSwimming()).Append(", on ground ")
			.Append(c.IsOnGround());
		if (GroundTouch != null)
		{
			stringBuilder.Append(" (touched ").Append(GroundTouch(c).ToString("0.00")).Append(" s ago)");
		}
		stringBuilder.Append(" | ground body ").Append((rigidbody != null) ? (rigidbody.name + " L" + LayerMask.LayerToName(rigidbody.gameObject.layer)) : "none");
		stringBuilder.Append(", standing on ship ").Append((standingOnShip != null) ? Utils.GetPrefabName(standingOnShip.gameObject) : "none");
		if (ShipVolumes != null)
		{
			try
			{
				stringBuilder.Append(", ship volumes ").Append(ShipVolumes.GetValue(c, null));
			}
			catch (Exception)
			{
			}
		}
		if (GroundTimer != null)
		{
			stringBuilder.Append(", ground-force timer ").Append(GroundTimer(c).ToString("0.00"));
		}
		stringBuilder.Append(", held-in-place ").Append(rigidbody2 != null);
		if (component != null)
		{
			Vector3 vector3;
			if (rigidbody != null)
			{
				vector3 = rigidbody.GetPointVelocity(position);
			}
			else
			{
				vector3 = ((rigidbody3 != null) ? rigidbody3.GetPointVelocity(position) : Vector3.zero);
			}
			Vector3 vector4 = component.linearVelocity - vector3;
			vector4.y = 0f;
			stringBuilder.Append(" | velocity ").Append(component.linearVelocity.magnitude.ToString("0.00")).Append(", against the deck ")
				.Append(vector4.magnitude.ToString("0.00"))
				.Append(", up ")
				.Append(component.linearVelocity.y.ToString("0.00"));
			stringBuilder.Append(", gravity ").Append(component.useGravity).Append(", kinematic ")
				.Append(component.isKinematic);
		}
		bool value = DeckPost.IsHeld(c);
		stringBuilder.Append(" | helm-held ").Append(value);
		DeckPost deckPost = DeckPost.Of(c);
		if (deckPost != null)
		{
			stringBuilder.Append(", place ").Append(deckPost.Where());
		}
		ZNetView component2 = c.GetComponent<ZNetView>();
		if (component2 != null && component2.IsValid())
		{
			stringBuilder.Append(", seated ").Append(component2.GetZDO().GetInt(SeaNames.Key("seated"))).Append(", seat ")
				.Append(component2.GetZDO().GetInt(SeaNames.Key("seat"), -1))
				.Append(", owner ")
				.Append(component2.IsOwner() ? "me" : "another peer");
		}
		MonsterAI component3 = c.GetComponent<MonsterAI>();
		if (component3 != null)
		{
			Character targetCreature = component3.GetTargetCreature();
			stringBuilder.Append(" | mind ").Append(component3.enabled ? "on" : "off").Append(", target ")
				.Append((targetCreature != null) ? (Utils.GetPrefabName(targetCreature.gameObject) + " " + Vector3.Distance(position, targetCreature.transform.position).ToString("0") + " m") : "none")
				.Append(", alerted ")
				.Append(component3.IsAlerted());
		}
		Humanoid humanoid = c as Humanoid;
		ItemDrop.ItemData itemData = ((humanoid != null) ? humanoid.GetCurrentWeapon() : null);
		if (itemData != null && itemData.m_shared != null)
		{
			stringBuilder.Append(", weapon ").Append(itemData.m_shared.m_name);
		}
		return stringBuilder.ToString();
	}

	internal static string Brief(Character c, Ship ship, float time)
	{
		Rigidbody component = c.GetComponent<Rigidbody>();
		Vector3 position = c.transform.position;
		Rigidbody rigidbody = ((GroundBody != null) ? GroundBody(c) : null);
		Rigidbody rigidbody2 = ((ship != null) ? ship.GetComponent<Rigidbody>() : null);
		Vector3 vector;
		if (rigidbody != null)
		{
			vector = rigidbody.GetPointVelocity(position);
		}
		else
		{
			vector = ((rigidbody2 != null) ? rigidbody2.GetPointVelocity(position) : Vector3.zero);
		}
		Vector3 vector2 = ((component != null) ? (component.linearVelocity - vector) : Vector3.zero);
		vector2.y = 0f;
		float num = 99f;
		float num2 = 99f;
		if (ship != null && ship.m_floatCollider != null)
		{
			BoxCollider floatCollider = ship.m_floatCollider;
			Vector3 vector3 = floatCollider.transform.InverseTransformPoint(position) - floatCollider.center;
			Vector3 lossyScale = floatCollider.transform.lossyScale;
			num = (floatCollider.size.x * 0.5f - Mathf.Abs(vector3.x)) * Mathf.Abs(lossyScale.x);
			num2 = (floatCollider.size.z * 0.5f - Mathf.Abs(vector3.z)) * Mathf.Abs(lossyScale.z);
		}
		Vector3 vector4 = ((ship != null) ? ship.transform.InverseTransformPoint(position) : position);
		return "t " + time.ToString("0.0") + " local (" + vector4.x.ToString("0.0") + ", " + vector4.y.ToString("0.0") + ", " + vector4.z.ToString("0.0") + ") edge " + num.ToString("0.0") + "/" + num2.ToString("0.0") + " ground " + c.IsOnGround() + " body " + ((rigidbody != null) ? rigidbody.name : "none") + " vs-deck " + vector2.magnitude.ToString("0.00") + " up " + ((component != null) ? component.linearVelocity.y.ToString("0.00") : "?") + " hull " + ((rigidbody2 != null) ? rigidbody2.linearVelocity.magnitude.ToString("0.00") : "?") + " m/s yaw " + ((rigidbody2 != null) ? rigidbody2.angularVelocity.y.ToString("0.00") : "?") + " swim " + c.IsSwimming();
	}
}
