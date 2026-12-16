using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaDiagRecorder : MonoBehaviour
{
	private readonly Dictionary<int, Queue<string>> history = new Dictionary<int, Queue<string>>();

	private readonly Dictionary<int, bool> swam = new Dictionary<int, bool>();

	private readonly Dictionary<int, bool> outside = new Dictionary<int, bool>();

	private readonly Dictionary<int, float> speeds = new Dictionary<int, float>();

	private readonly Dictionary<int, float> firstSeen = new Dictionary<int, float>();

	private readonly HashSet<int> snapshotted = new HashSet<int>();

	private float nextSample;

	private float nextSummary;

	private float nextAutoSnapshot;

	private Vector3 lastVelocity;

	private Vector3 lastPosition;

	private bool haveLast;

	private float nextJoltLog;

	private float nextHighLog;

	private int joltLines;

	private int highLines;

	private void FixedUpdate()
	{
		Player localPlayer = Player.m_localPlayer;
		if (SeaDiag.Paused || localPlayer == null || PirateShip.All.Count == 0)
		{
			haveLast = false;
			return;
		}
		Rigidbody component = localPlayer.GetComponent<Rigidbody>();
		if (component == null)
		{
			return;
		}
		Vector3 linearVelocity = component.linearVelocity;
		Vector3 position = component.position;
		if (haveLast)
		{
			Vector3 dv = linearVelocity - lastVelocity;
			float magnitude = (position - lastPosition - 0.5f * (linearVelocity + lastVelocity) * Time.fixedDeltaTime).magnitude;
			if ((dv.magnitude > 9f || magnitude > 1.5f) && Time.time >= nextJoltLog && joltLines < 60)
			{
				nextJoltLog = Time.time + 1f;
				joltLines++;
				SeaDiag.PlayerJolt(localPlayer, (magnitude > 1.5f) ? "PLAYER MOVED" : "PLAYER THROWN", dv, magnitude);
			}
		}
		lastVelocity = linearVelocity;
		lastPosition = position;
		haveLast = true;
	}

	private void Update()
	{
		if (SeaDiag.Paused || Time.time < nextSample)
		{
			return;
		}
		nextSample = Time.time + 0.1f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && PirateShip.All.Count > 0 && Time.time >= nextHighLog && highLines < 30)
		{
			Ship ship = SeaDiag.NearestHull(localPlayer.transform.position);
			if (ship != null && PirateShip.Is(ship))
			{
				float y = ship.transform.InverseTransformPoint(localPlayer.transform.position).y;
				if (y > 3f)
				{
					nextHighLog = Time.time + 3f;
					highLines++;
					SeaDiag.PlayerHigh(localPlayer, ship, y);
				}
			}
		}
		bool flag = Time.time >= nextSummary;
		if (flag)
		{
			nextSummary = Time.time + 1f;
		}
		Player localPlayer2 = Player.m_localPlayer;
		if (flag && localPlayer2 != null && PirateShip.All.Count > 0)
		{
			Ship standingOnShip = localPlayer2.GetStandingOnShip();
			SeaLog.Info("diag player: ghost " + localPlayer2.InGhostMode() + ", flying " + localPlayer2.InDebugFlyMode() + " | " + SeaDiag.Man(localPlayer2, (standingOnShip != null) ? standingOnShip : SeaDiag.NearestHull(localPlayer2.transform.position)));
		}
		foreach (PirateShip item in PirateShip.All)
		{
			if (item == null)
			{
				continue;
			}
			Ship component = item.GetComponent<Ship>();
			ZNetView component2 = item.GetComponent<ZNetView>();
			ZDO zDO = ((component2 != null && component2.IsValid()) ? component2.GetZDO() : null);
			if (component == null || zDO == null)
			{
				continue;
			}
			Rigidbody component3 = component.GetComponent<Rigidbody>();
			int instanceID = item.GetInstanceID();
			if (!firstSeen.ContainsKey(instanceID))
			{
				firstSeen[instanceID] = Time.time;
			}
			if (!snapshotted.Contains(instanceID) && Time.time - firstSeen[instanceID] > 3f)
			{
				snapshotted.Add(instanceID);
				SeaDiag.Snapshot();
			}
			float value = ((component3 != null) ? Vector3.Dot(component3.linearVelocity, SeaWater.Flat(component.transform.forward)) : 0f);
			speeds.TryGetValue(instanceID, out var value2);
			if (flag)
			{
				SeaLog.Info("diag " + SeaDiag.HullText(item, component, value2));
			}
			speeds[instanceID] = value;
			for (int i = 0; i < 5; i++)
			{
				ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
				if (zDOID.IsNone())
				{
					continue;
				}
				GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zDOID) : null);
				Character character = ((gameObject != null) ? gameObject.GetComponent<Character>() : null);
				if (character == null)
				{
					continue;
				}
				int instanceID2 = character.GetInstanceID();
				if (!history.TryGetValue(instanceID2, out var value3))
				{
					value3 = new Queue<string>();
					history[instanceID2] = value3;
				}
				value3.Enqueue(Utils.GetPrefabName(gameObject) + " " + SeaDiag.Brief(character, component, Time.time));
				while (value3.Count > 30)
				{
					value3.Dequeue();
				}
				bool flag2 = character.IsSwimming();
				swam.TryGetValue(instanceID2, out var value4);
				if (flag2 && !value4)
				{
					SeaLog.Info("diag FELL: " + Utils.GetPrefabName(gameObject) + " (seat " + i + ") is in the water. His last seconds:");
					foreach (string item2 in value3)
					{
						SeaLog.Info("diag   " + item2);
					}
					SeaLog.Info("diag   now: " + SeaDiag.Man(character, component));
					if (Time.time >= nextAutoSnapshot)
					{
						nextAutoSnapshot = Time.time + 5f;
						SeaDiag.Snapshot();
					}
				}
				swam[instanceID2] = flag2;
				BoxCollider floatCollider = component.m_floatCollider;
				bool flag3 = false;
				if (floatCollider != null && !flag2)
				{
					Vector3 vector = floatCollider.transform.InverseTransformPoint(character.transform.position) - floatCollider.center;
					Vector3 lossyScale = floatCollider.transform.lossyScale;
					flag3 = (floatCollider.size.x * 0.5f - Mathf.Abs(vector.x)) * Mathf.Abs(lossyScale.x) < 0f || (floatCollider.size.z * 0.5f - Mathf.Abs(vector.z)) * Mathf.Abs(lossyScale.z) < 0f;
				}
				outside.TryGetValue(instanceID2, out var value5);
				if (flag3 && !value5)
				{
					SeaLog.Info("diag OUTSIDE the footprint: " + SeaDiag.Man(character, component));
				}
				outside[instanceID2] = flag3;
				if (flag)
				{
					SeaLog.Info("diag man " + i + ": " + SeaDiag.Man(character, component));
				}
			}
		}
	}
}
