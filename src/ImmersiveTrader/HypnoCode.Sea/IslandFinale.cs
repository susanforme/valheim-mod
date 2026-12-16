using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class IslandFinale : MonoBehaviour
{
	internal const float ShakeSeconds = 60f;

	internal const float SinkDepth = 27f;

	internal const float SinkAccel = 0.05f;

	private SeaIsland island;

	private long doneTicks;

	private Vector3 home;

	private Vector3 leanAxis;

	private Quaternion homeRot;

	private Rigidbody body;

	private bool started;

	private bool left;

	private bool finished;

	private bool warned;

	private float nextRide;

	private float nextShake;

	private float seed;

	private readonly List<GameObject> riding = new List<GameObject>();

	internal static float TotalSeconds => 60f + Mathf.Sqrt(540f);

	private Vector3 Middle => new Vector3(home.x, SeaWater.Level, home.z);

	internal static float Elapsed(long ticks)
	{
		if (ZNet.instance == null)
		{
			return 0f;
		}
		return Mathf.Max(0f, (float)(ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds);
	}

	internal void Init(SeaIsland owner, long ticks)
	{
		island = owner;
		doneTicks = ticks;
		home = transform.position;
		homeRot = transform.rotation;
		System.Random random = new System.Random((int)(ticks & 0x7FFFFFFF));
		seed = (float)random.NextDouble() * 100f;
		float f = (float)random.NextDouble() * 6.2832f;
		leanAxis = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
		body = gameObject.AddComponent<Rigidbody>();
		body.isKinematic = true;
		body.useGravity = false;
		body.mass = 100000f;
		body.interpolation = RigidbodyInterpolation.Interpolate;
	}

	private void Update()
	{
		if (finished || island == null)
		{
			return;
		}
		float num = Elapsed(doneTicks);
		if (!started)
		{
			started = true;
			if (num < 8f)
			{
				React();
				Say("The island shakes! It will sink in a minute.");
			}
			Ride();
		}
		if (Time.time >= nextRide)
		{
			nextRide = Time.time + 2f;
			Ride();
		}
		if (num < 66f && Time.time >= nextShake)
		{
			nextShake = Time.time + 0.5f;
			if (GameCamera.instance != null)
			{
				GameCamera.instance.AddShake(home, 150f, (num < 60f) ? 0.8f : 1f, continous: false);
			}
		}
		if (!warned && num >= 50f && num < 56f)
		{
			warned = true;
			Say("The island sinks in 10 seconds!");
		}
		if (!left && num >= 60f)
		{
			left = true;
			if (num < 68f)
			{
				Leave();
			}
		}
		if (num >= TotalSeconds)
		{
			End();
		}
	}

	private void FixedUpdate()
	{
		if (!finished && !(body == null))
		{
			float num = Elapsed(doneTicks);
			float num2 = ((num < 60f) ? (0.06f + 0.1f * (num / 60f)) : (0.04f + 0.12f * Mathf.Clamp01(1f - (num - 60f) / 6f)));
			float time = Time.time;
			Vector3 vector = new Vector3(Mathf.PerlinNoise(time * 11f, seed) - 0.5f, (Mathf.PerlinNoise(time * 13f, seed + 7f) - 0.5f) * 0.5f, Mathf.PerlinNoise(time * 9f, seed + 3f) - 0.5f) * 2f * num2;
			Quaternion quaternion = Quaternion.Euler((Mathf.PerlinNoise(time * 7f, seed + 11f) - 0.5f) * 0.8f, 0f, (Mathf.PerlinNoise(time * 8f, seed + 5f) - 0.5f) * 0.8f);
			float num3 = Mathf.Max(0f, num - 60f);
			float num4 = 0.05f * num3 * num3;
			Quaternion quaternion2 = Quaternion.AngleAxis(Mathf.Min(5f, 0.3f * num3), leanAxis);
			body.MovePosition(home + vector + Vector3.down * num4);
			body.MoveRotation(quaternion2 * homeRot * quaternion);
		}
	}

	private static void Say(string text)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			localPlayer.Message(MessageHud.MessageType.Center, text);
		}
	}

	private static Leviathan Reference()
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("Leviathan") : null);
		if (!(gameObject != null))
		{
			return null;
		}
		return gameObject.GetComponent<Leviathan>();
	}

	private void React()
	{
		try
		{
			Leviathan leviathan = Reference();
			if (leviathan == null)
			{
				SeaLog.Warn("island " + island.Kind + ": the game has no Leviathan to take the shaking effects from.");
			}
			else
			{
				leviathan.m_reactionEffects.Create(Middle, Quaternion.identity);
			}
		}
		catch (Exception ex)
		{
			SeaLog.Warn("island " + island.Kind + ": the shaking effects failed: " + ex.Message);
		}
	}

	private void Leave()
	{
		try
		{
			Leviathan leviathan = Reference();
			if (leviathan != null)
			{
				leviathan.m_leaveEffects.Create(Middle, Quaternion.identity);
			}
		}
		catch (Exception ex)
		{
			SeaLog.Warn("island " + island.Kind + ": the sinking effects failed: " + ex.Message);
		}
	}

	private void Ride()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(ZNetScene), "m_instances");
		Dictionary<ZDO, ZNetView> dictionary = ((fieldInfo != null) ? (fieldInfo.GetValue(instance) as Dictionary<ZDO, ZNetView>) : null);
		if (dictionary == null)
		{
			return;
		}
		HashSet<string> rideNames = SeaIslandDirector.RideNames;
		foreach (ZNetView value in dictionary.Values)
		{
			if (value == null)
			{
				continue;
			}
			GameObject gameObject = value.gameObject;
			if (!gameObject.transform.IsChildOf(transform))
			{
				Vector3 vector = gameObject.transform.position - home;
				vector.y = 0f;
				if (!(vector.sqrMagnitude > 8100f) && rideNames.Contains(Utils.GetPrefabName(gameObject)))
				{
					gameObject.transform.SetParent(transform, worldPositionStays: true);
					riding.Add(gameObject);
				}
			}
		}
	}

	private void End()
	{
		if (finished)
		{
			return;
		}
		finished = true;
		ZNetScene instance = ZNetScene.instance;
		foreach (GameObject item in riding)
		{
			if (item != null && instance != null)
			{
				instance.Destroy(item);
			}
		}
		riding.Clear();
		if (body != null)
		{
			UnityEngine.Object.Destroy(body);
		}
		island.Sunk(home, homeRot);
		UnityEngine.Object.Destroy(this);
	}
}
