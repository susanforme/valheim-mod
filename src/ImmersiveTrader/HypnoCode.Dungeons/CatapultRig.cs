using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class CatapultRig : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "catapult";

	internal Vector3 Position;

	internal Quaternion Rotation = Quaternion.identity;

	internal Vector3 Console = new Vector3(-5.6f, 0f, 1f);

	internal float[] Ranges = new float[5] { 11f, 14.5f, 18f, 21.5f, 25f };

	internal string AmmoItem = "Catapult_ammo";

	private const float TargetHalfWidth = 0.9f;

	private const float TargetHalfHeight = 0.9f;

	internal string AutoTarget = "";

	internal bool ThreeLevers;

	private const float Gravity = 9.81f;

	private const float LaunchDegrees = 30f;

	private const float Swing = 0.5f;

	private const float Back = 2.5f;

	private const float Release = 0.32f;

	private const float ArmTravel = -230f;

	private const float BallScale = 1.5f;

	private Transform yaw;

	private Transform arm;

	private Transform cup;

	private Quaternion armBase = Quaternion.identity;

	private GameObject model;

	private Transform ball;

	private float[] path;

	private string targetId = "";

	private float flightStart = -1000f;

	private bool impactDone = true;

	private string seen = "";

	private bool started;

	private float armSign = 1f;

	private int YawDeg => State.GetInt(State.K(Id, "yaw"));

	private int Power => Mathf.Clamp(State.GetInt(State.K(Id, "pow"), 3), 1, Ranges.Length);

	private bool Loaded => State.GetInt(State.K(Id, "ld")) == 1;

	private void Start()
	{
		yaw = new GameObject("CatapultYaw").transform;
		yaw.SetParent(base.transform, worldPositionStays: false);
		yaw.localPosition = Position;
		yaw.localRotation = Rotation;
		model = (ThreeLevers ? Scenery.Decor("Catapult", yaw, Vector3.zero, Quaternion.identity, Vector3.one) : Scenery.Prop("Catapult", yaw, Vector3.zero, Quaternion.identity, Vector3.one));
		if (model != null)
		{
			Transform[] componentsInChildren = model.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (arm == null && string.Equals(transform.name, "Arm", StringComparison.OrdinalIgnoreCase))
				{
					arm = transform;
					armBase = transform.localRotation;
				}
				if (cup == null && string.Equals(transform.name, "ItemPoint", StringComparison.OrdinalIgnoreCase))
				{
					cup = transform;
				}
			}
		}
		if (arm == null || cup == null)
		{
			Host.Log.LogWarning("IT dung catapult: no Arm / ItemPoint in the prefab.");
		}
		CheckPose();
		AutoRanges();
		BuildConsole();
	}

	private void AutoRanges()
	{
		if (AutoTarget.Length == 0 || arm == null || cup == null || base.transform.parent == null)
		{
			return;
		}
		Transform transform = null;
		TargetZone[] componentsInChildren = base.transform.parent.GetComponentsInChildren<TargetZone>(includeInactive: true);
		foreach (TargetZone targetZone in componentsInChildren)
		{
			if (targetZone.Id == AutoTarget)
			{
				transform = targetZone.transform;
				break;
			}
		}
		if (transform == null)
		{
			Host.Log.LogWarning("IT dung catapult: no target " + AutoTarget);
			return;
		}
		Quaternion rotation = yaw.rotation;
		Vector3 to = transform.position - yaw.position;
		to.y = 0f;
		if (to.sqrMagnitude < 1f)
		{
			return;
		}
		yaw.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
		Quaternion localRotation = arm.localRotation;
		arm.localRotation = armBase * Quaternion.Euler(ArmAngle(0.32f), 0f, 0f);
		Vector3 vector = transform.position - cup.position;
		vector.y = 0f;
		float num = cup.position.y - yaw.position.y;
		arm.localRotation = localRotation;
		yaw.rotation = rotation;
		float magnitude = vector.magnitude;
		float num2 = transform.position.y + 1.1f - yaw.position.y;
		float num3 = Mathf.Cos(MathF.PI / 6f);
		float num4 = Mathf.Tan(MathF.PI / 6f);
		float num5 = Mathf.Sin(MathF.PI / 6f);
		float num6 = 2f * num3 * num3 * (num + magnitude * num4 - num2);
		float num7 = magnitude;
		if (num6 > 0.1f)
		{
			float num8 = Mathf.Sqrt(9.81f * magnitude * magnitude / num6);
			num7 = num8 * num3 / 9.81f * (num8 * num5 + Mathf.Sqrt(num8 * num8 * num5 * num5 + 19.62f * Mathf.Max(0.2f, num)));
		}
		string key = State.K(Id, "ck");
		int num9 = State.GetInt(key);
		bool flag = num9 == 0;
		if (flag)
		{
			num9 = UnityEngine.Random.Range(1, 6);
			State.Set(key, num9);
		}
		float[] array = new float[5];
		for (int j = 0; j < 5; j++)
		{
			array[j] = Mathf.Max(6f + 2f * (float)j, num7 + (float)(j - (num9 - 1)) * 3.5f);
		}
		Ranges = array;
		if (flag)
		{
			List<int> list = new List<int>();
			for (int k = 1; k <= 5; k++)
			{
				if (k != num9)
				{
					list.Add(k);
				}
			}
			State.Set(State.K(Id, "pow"), list[UnityEngine.Random.Range(0, list.Count)]);
			Vector3 vector2 = ((yaw.parent != null) ? yaw.parent.TransformDirection(Rotation * Vector3.forward) : yaw.forward);
			vector2.y = 0f;
			float num10 = Vector3.SignedAngle(vector2, to, Vector3.up);
			List<int> list2 = new List<int>();
			for (int l = -30; l <= 30; l += 3)
			{
				if (Mathf.Abs((float)l - num10) >= 15f)
				{
					list2.Add(l);
				}
			}
			if (list2.Count > 0)
			{
				State.Set(State.K(Id, "yaw"), list2[UnityEngine.Random.Range(0, list2.Count)]);
			}
			Host.Log.LogInfo("IT dung catapult: the right power is " + num9 + ", the right aim " + num10.ToString("0") + " degrees; it starts at power " + State.GetInt(State.K(Id, "pow")) + ", aim " + State.GetInt(State.K(Id, "yaw")) + ".");
		}
		Host.Log.LogInfo("IT dung catapult: target " + AutoTarget + " is " + magnitude.ToString("0.0") + " m away and " + num2.ToString("0.0") + " m up from the release point (" + num.ToString("0.0") + " m up): power 4 = range " + num7.ToString("0.0"));
	}

	private void BuildConsole()
	{
		Transform transform = new GameObject("CatapultConsole").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.localPosition = Position + Rotation * Console;
		transform.localRotation = Rotation * Quaternion.Euler(0f, (Console.x > 0f) ? (-90f) : 90f, 0f);
		if (ThreeLevers)
		{
			float[] array = new float[3] { 1.1f, 0f, -1.1f };
			foreach (float x in array)
			{
				Scenery.Decor("woodiron_pole", transform, new Vector3(x, 0f, 0f), Quaternion.identity, Vector3.one);
				Scenery.Body("LeverPole", transform, new Vector3(x, 0.5f, 0f), new Vector3(0.4f, 1f, 0.4f), "piece");
			}
			Lever.Make(transform, "lever_a", new Vector3(1.1f, 0.75f, 0.19f), Vector3.forward, State, Id + "L", Host.T("Lever: turn left"), () => Host.F("Turn the catapult left (aim {0})", YawDeg), (Humanoid user) => Button(0, user));
			Lever.Make(transform, "lever_b", new Vector3(0f, 0.75f, 0.19f), Vector3.forward, State, Id + "P", Host.T("Lever: power"), () => Host.F("Power {0} of {1}: pull for more", Power, Ranges.Length), (Humanoid user) => Button(2, user));
			Lever.Make(transform, "lever_a", new Vector3(-1.1f, 0.75f, 0.19f), Vector3.forward, State, Id + "R", Host.T("Lever: turn right"), () => Host.F("Turn the catapult right (aim {0})", YawDeg), (Humanoid user) => Button(1, user));
		}
		else
		{
			Scenery.Decor("stone_wall_4x2", transform, new Vector3(0f, 1.1f, 0f), Quaternion.identity, Vector3.one);
			Scenery.Body("ConsoleBody", transform, new Vector3(0f, 1.1f, 0f), new Vector3(4f, 2.2f, 1f), "piece");
			Lever.Make(transform, "lever_a", new Vector3(1.5f, 1.2f, 0.62f), Vector3.forward, State, Id + "L", Host.T("Lever: turn left"), () => Host.F("Turn the catapult left (aim {0})", YawDeg), (Humanoid user) => Button(0, user));
			Lever.Make(transform, "lever_b", new Vector3(0.5f, 1.2f, 0.62f), Vector3.forward, State, Id + "P", Host.T("Lever: power"), () => Host.F("Power {0} of {1}: pull for more", Power, Ranges.Length), (Humanoid user) => Button(2, user));
			Lever.Make(transform, "throttle", new Vector3(-0.55f, 1.1f, 0.62f), Vector3.forward, State, Id + "F", Host.T("Throttle: fire"), () => (!Loaded) ? Host.T("Fire (nothing loaded)") : Host.T("Fire"), (Humanoid user) => Button(4, user));
			Lever.Make(transform, "lever_a", new Vector3(-1.5f, 1.2f, 0.62f), Vector3.forward, State, Id + "R", Host.T("Lever: turn right"), () => Host.F("Turn the catapult right (aim {0})", YawDeg), (Humanoid user) => Button(1, user));
		}
		Func<string> text = () =>
		{
			if (Loaded)
			{
				if (!ThreeLevers)
				{
					return Host.T("Loaded");
				}
				return Host.T("Fire");
			}
			return (!StoneCarry.Active && Use.Carried(Player.m_localPlayer, AmmoItem) == null) ? Host.T("Load (carry a stone ball here)") : Host.T("Load the stone ball");
		};
		Func<Humanoid, bool> onUse = (Humanoid user) =>
		{
			if (Loaded && ThreeLevers)
			{
				Fire(user);
				return true;
			}
			LoadFromInventory(user);
			return true;
		};
		if (cup != null)
		{
			Use.On(Scenery.Body("LoadSpot", cup, new Vector3(0f, 0.2f, 0f), new Vector3(2.2f, 2f, 2.2f), "piece_nonsolid"), Host.T("Catapult"), text, onUse, LoadItem);
		}
		if (ThreeLevers)
		{
			Use.On(Scenery.Body("CatapultUse", yaw, new Vector3(0f, 1.2f, -0.8f), new Vector3(4f, 2.4f, 6f), "piece"), Host.T("Catapult"), text, onUse, LoadItem);
		}
	}

	private bool Button(int i, Humanoid user)
	{
		if (State == null || !State.Valid)
		{
			return false;
		}
		switch (i)
		{
		case 0:
			State.Set(State.K(Id, "yaw"), Mathf.Max(-30, YawDeg - 3));
			break;
		case 1:
			State.Set(State.K(Id, "yaw"), Mathf.Min(30, YawDeg + 3));
			break;
		case 2:
			State.Set(State.K(Id, "pow"), Power % Ranges.Length + 1);
			break;
		case 4:
			Fire(user);
			break;
		}
		return true;
	}

	private void LoadFromInventory(Humanoid user)
	{
		if (Loaded)
		{
			user.Message(MessageHud.MessageType.Center, Host.T("Already loaded."));
			return;
		}
		if (StoneCarry.Active && user == Player.m_localPlayer && StoneCarry.Consume())
		{
			State.Set(State.K(Id, "ld"), 1);
			Fx.Play("vfx_catapult_load", yaw.position + Vector3.up * 1.5f, Quaternion.identity, 4f);
			Fx.Play("sfx_catapult_ammo_load", yaw.position + Vector3.up * 1.5f, Quaternion.identity, 4f);
			return;
		}
		ItemDrop.ItemData itemData = Use.Carried(user, AmmoItem);
		if (itemData == null)
		{
			user.Message(MessageHud.MessageType.Center, Host.T("The catapult needs a stone ball: take one from the pile."));
		}
		else
		{
			LoadItem(user, itemData);
		}
	}

	private bool LoadItem(Humanoid user, ItemDrop.ItemData item)
	{
		if (item == null || item.m_dropPrefab == null || item.m_dropPrefab.name != AmmoItem)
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
		Fx.Play("vfx_catapult_load", yaw.position + Vector3.up * 1.5f, Quaternion.identity, 4f);
		Fx.Play("sfx_catapult_ammo_load", yaw.position + Vector3.up * 1.5f, Quaternion.identity, 4f);
		return true;
	}

	private Vector3 Forward()
	{
		return yaw.parent.TransformDirection(Rotation * Quaternion.Euler(0f, YawDeg, 0f) * Vector3.forward);
	}

	private float ArmAngle(float since)
	{
		if (since <= 0f)
		{
			return 0f;
		}
		float num = ((since < 0.5f) ? Mathf.SmoothStep(0f, 1f, since / 0.5f) : (1f - Mathf.Clamp01((since - 0.5f) / 2.5f)));
		return -230f * armSign * num;
	}

	private void CheckPose()
	{
		if (!(arm == null) && !(cup == null) && !(model == null))
		{
			Quaternion localRotation = arm.localRotation;
			arm.localRotation = armBase * Quaternion.Euler(-90f, 0f, 0f);
			float y = cup.position.y;
			arm.localRotation = armBase * Quaternion.Euler(90f, 0f, 0f);
			float y2 = cup.position.y;
			armSign = ((y >= y2) ? 1f : (-1f));
			arm.localRotation = armBase * Quaternion.Euler(ArmAngle(0.32f), 0f, 0f);
			Vector3 lhs = cup.position - arm.position;
			lhs.y = 0f;
			Vector3 rhs = yaw.parent.TransformDirection(Rotation * Vector3.forward);
			if (Vector3.Dot(lhs, rhs) < 0f)
			{
				model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
			}
			arm.localRotation = localRotation;
			Host.Log.LogInfo("IT dung catapult: arm sign " + armSign + ", model turned " + (Vector3.Dot(lhs, rhs) < 0f));
		}
	}

	private void Fire(Humanoid user)
	{
		if (!Loaded)
		{
			user.Message(MessageHud.MessageType.Center, Host.T("Nothing is loaded."));
			return;
		}
		Vector3 vector = Forward();
		Vector3 vector2 = yaw.position + vector * 3.5f + Vector3.up * 6f;
		if (arm != null && cup != null)
		{
			Quaternion localRotation = arm.localRotation;
			arm.localRotation = armBase * Quaternion.Euler(ArmAngle(0.32f), 0f, 0f);
			vector2 = cup.position;
			arm.localRotation = localRotation;
		}
		float num = Mathf.Max(0.5f, vector2.y - yaw.position.y);
		float num2 = Ranges[Power - 1];
		float f = MathF.PI / 6f;
		float num3 = Mathf.Cos(f);
		float num4 = Mathf.Tan(f);
		float num5 = Mathf.Sqrt(9.81f * num2 * num2 / (2f * num3 * num3 * (num + num2 * num4)));
		Vector3 vector3 = vector * (num5 * num3) + Vector3.up * (num5 * Mathf.Sin(f));
		int mask = LayerMask.GetMask("Default", "static_solid", "piece", "Default_small", "piece_nonsolid", "terrain");
		float num6 = 8f;
		int num7 = 0;
		string text = "";
		Vector3 vector4 = vector2;
		for (float num8 = 0.04f; num8 < 8f; num8 += 0.04f)
		{
			Vector3 vector5 = vector2 + vector3 * num8 + 4.905f * num8 * num8 * Vector3.down;
			Vector3 vector6 = vector5 - vector4;
			RaycastHit[] array = Physics.RaycastAll(vector4, vector6.normalized, vector6.magnitude, mask, QueryTriggerInteraction.Collide);
			Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
			bool flag = false;
			RaycastHit[] array2 = array;
			for (int num9 = 0; num9 < array2.Length; num9++)
			{
				RaycastHit raycastHit = array2[num9];
				if ((model != null && raycastHit.collider.transform.IsChildOf(model.transform)) || raycastHit.collider.GetComponent<Use>() != null || num8 < 0.12f)
				{
					continue;
				}
				TargetZone componentInParent = raycastHit.collider.GetComponentInParent<TargetZone>();
				if (componentInParent != null)
				{
					Vector3 vector7 = componentInParent.transform.InverseTransformPoint(raycastHit.point);
					if (Mathf.Abs(vector7.x) <= 0.9f && Mathf.Abs(vector7.y - 1f) <= 0.9f)
					{
						num7 = 1;
						text = componentInParent.Id;
					}
				}
				num6 = num8 - 0.04f + 0.04f * (raycastHit.distance / Mathf.Max(0.001f, vector6.magnitude));
				flag = true;
				break;
			}
			if (flag)
			{
				break;
			}
			vector4 = vector5;
		}
		string value = string.Join(";", RoomState.Now().ToString(CultureInfo.InvariantCulture), vector2.x.ToString("0.###", CultureInfo.InvariantCulture), vector2.y.ToString("0.###", CultureInfo.InvariantCulture), vector2.z.ToString("0.###", CultureInfo.InvariantCulture), vector3.x.ToString("0.###", CultureInfo.InvariantCulture), vector3.y.ToString("0.###", CultureInfo.InvariantCulture), vector3.z.ToString("0.###", CultureInfo.InvariantCulture), num6.ToString("0.###", CultureInfo.InvariantCulture), num7.ToString(), text);
		State.Set(State.K(Id, "ld"), 0);
		State.Set(State.K(Id, "sh"), value);
	}

	private void Update()
	{
		if (State == null || !State.Valid || yaw == null)
		{
			return;
		}
		yaw.localRotation = Rotation * Quaternion.Euler(0f, YawDeg, 0f);
		string text = State.GetString(State.K(Id, "sh"));
		if (text != seen)
		{
			seen = text;
			if (started && text.Length > 0)
			{
				BeginFlight(text);
			}
		}
		started = true;
		Animate();
	}

	private void BeginFlight(string shot)
	{
		string[] array = shot.Split(';');
		if (array.Length >= 10 && long.TryParse(array[0], out var result) && !(RoomState.Since(result) > 20.0))
		{
			float[] array2 = new float[8];
			for (int i = 0; i < 8; i++)
			{
				array2[i] = float.Parse(array[1 + i], CultureInfo.InvariantCulture);
			}
			path = array2;
			targetId = array[9];
			flightStart = Time.time - (float)RoomState.Since(result);
			impactDone = false;
			Fx.Play("sfx_catapult_charge", yaw.position, Quaternion.identity, 4f);
		}
	}

	private void DropBall()
	{
		if (ball != null)
		{
			UnityEngine.Object.Destroy(ball.gameObject);
		}
		ball = null;
	}

	private void MakeBall()
	{
		if (!(ball != null))
		{
			GameObject gameObject = Scenery.Decor("Catapult_ammo", (cup != null) ? cup : transform, (cup != null) ? new Vector3(0f, 0.25f, 0f) : Vector3.zero, Quaternion.identity, Vector3.one * 1.5f);
			if (gameObject != null)
			{
				ball = gameObject.transform;
			}
		}
	}

	private void Animate()
	{
		float num = Time.time - flightStart;
		bool num2 = path != null && !impactDone;
		if (arm != null)
		{
			arm.localRotation = armBase * Quaternion.Euler(ArmAngle((path == null) ? (-1f) : num), 0f, 0f);
		}
		if (!num2)
		{
			if (Loaded)
			{
				MakeBall();
			}
			else
			{
				DropBall();
			}
			return;
		}
		float num3 = path[6];
		bool flag = num >= 0.32f;
		MakeBall();
		if (ball == null || !flag)
		{
			return;
		}
		if (cup != null && ball.parent == cup)
		{
			ball.SetParent(transform, worldPositionStays: true);
		}
		float num4 = Mathf.Min(num - 0.32f, num3);
		Vector3 vector = new Vector3(path[0], path[1], path[2]) + new Vector3(path[3], path[4], path[5]) * num4 + 4.905f * num4 * num4 * Vector3.down;
		ball.position = vector;
		ball.rotation = Quaternion.identity;
		if (!(num - 0.32f >= num3))
		{
			return;
		}
		impactDone = true;
		Fx.Play("vfx_RockDestroyed", vector, Quaternion.identity, 5f, 1.5f);
		Fx.Play("sfx_rock_destroyed", vector, Quaternion.identity, 4f);
		Fx.Shake(vector, 30f, 0.12f);
		DropBall();
		if (!(path[7] > 0.5f))
		{
			return;
		}
		TargetZone[] componentsInChildren = GetComponentsInChildren<TargetZone>(includeInactive: true);
		foreach (TargetZone targetZone in componentsInChildren)
		{
			if (targetZone.Id == targetId)
			{
				targetZone.OnHit();
			}
		}
		componentsInChildren = transform.parent.GetComponentsInChildren<TargetZone>(includeInactive: true);
		foreach (TargetZone targetZone2 in componentsInChildren)
		{
			if (targetZone2.Id == targetId)
			{
				targetZone2.OnHit();
			}
		}
	}
}
