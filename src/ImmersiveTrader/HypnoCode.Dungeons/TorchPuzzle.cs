using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class TorchPuzzle : MonoBehaviour
{
	private sealed class Spot
	{
		internal Transform Root;

		internal Transform Visual;

		internal GameObject Flame;

		internal Light Lamp;

		internal Light Glow;

		internal long Seen;

		internal float NextSpark;

		internal float Height = float.NaN;
	}

	internal RoomState State;

	internal string Id = "torch";

	internal string Sequence = "123443211234";

	internal string GateId = "";

	internal float OpenDelay = 3f;

	internal Dictionary<string, Mover> Movers;

	internal bool LeverInput;

	internal bool SparksOnlyWhenUntouched;

	private const float Burn = 1f;

	internal float Sunk = 1.2f;

	internal string Model = "";

	private const float Foot = 0.65f;

	private const float RiseSpeed = 0.9f;

	private const float DropSpeed = 4f;

	private readonly Spot[] spots = new Spot[5];

	private long seenFail;

	private bool wasDone;

	private bool started;

	private static readonly string[] Torch = new string[5] { "t0", "t1", "t2", "t3", "t4" };

	internal bool Solved
	{
		get
		{
			if (State != null)
			{
				return State.GetInt(State.K(Id, "done")) == 1;
			}
			return false;
		}
	}

	internal void Add(int n, Transform parent, Vector3 position, Quaternion rotation)
	{
		if (n < 1 || n > 4)
		{
			return;
		}
		Spot spot = new Spot();
		GameObject gameObject = new GameObject("Torch" + n);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = rotation;
		spot.Root = gameObject.transform;
		GameObject gameObject2 = new GameObject("Visual");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		spot.Visual = gameObject2.transform;
		bool flag = Model == "green";
		GameObject gameObject3 = Scenery.Decor(flag ? "CastleKit_groundtorch_green" : "CastleKit_metal_groundtorch_unlit", gameObject2.transform, new Vector3(0f, flag ? 0.04f : 0.65f, 0f), Quaternion.identity, Vector3.one);
		if (gameObject3 != null)
		{
			Transform[] componentsInChildren = gameObject3.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "_enabled")
				{
					spot.Flame = transform.gameObject;
					spot.Flame.SetActive(value: false);
					break;
				}
			}
		}
		Light light = new GameObject("Lamp").AddComponent<Light>();
		light.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		light.transform.localPosition = new Vector3(0f, flag ? 1.5f : 1.7f, 0f);
		light.type = LightType.Point;
		light.range = 8f;
		light.intensity = 1.3f;
		light.color = (flag ? new Color(0.71f, 1f, 0.48f) : new Color(1f, 0.72f, 0.4f));
		light.shadows = LightShadows.None;
		light.enabled = false;
		spot.Lamp = light;
		if (flag)
		{
			Light light2 = new GameObject("StumpGlow").AddComponent<Light>();
			light2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			light2.transform.localPosition = new Vector3(0f, 0.9f, 0f);
			light2.type = LightType.Point;
			light2.range = 7f;
			light2.intensity = 2.5f;
			light2.shadows = LightShadows.None;
			light2.color = new Color(0.45f, 1f, 0.5f);
			spot.Glow = light2;
		}
		spots[n] = spot;
		int number = n;
		if (!LeverInput)
		{
			Use.Make(gameObject.transform, Host.F("Torch {0}", n), new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.8f, 0.7f), () => (!Solved) ? Host.F("Light the torch ({0})", number) : "", (Humanoid user) =>
			{
				Press(number);
				return true;
			});
		}
	}

	internal void Press(int n)
	{
		if (State == null || !State.Valid || Solved)
		{
			return;
		}
		State.Set(State.K(Id, "t" + n), RoomState.Now());
		int num = State.GetInt(State.K(Id, "p"));
		if (num >= Sequence.Length)
		{
			num = 0;
		}
		if (Sequence[num] - 48 == n)
		{
			num++;
			State.Set(State.K(Id, "p"), num);
			if (num >= Sequence.Length)
			{
				State.Set(State.K(Id, "done"), 1);
				State.Set(State.K(Id, "dt"), RoomState.Now());
			}
		}
		else
		{
			State.Set(State.K(Id, "p"), 0);
			State.Set(State.K(Id, "fail"), RoomState.Now());
		}
	}

	private float Out(int n, int p)
	{
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < Sequence.Length; i++)
		{
			if (Sequence[i] - 48 == n)
			{
				num++;
				if (i < p)
				{
					num2++;
				}
			}
		}
		if (num != 0)
		{
			return (float)num2 / (float)num;
		}
		return 0f;
	}

	private void OpenGates()
	{
		string key = State.K(Id, "opened");
		if (State.GetInt(key) != 1 && !(RoomState.Since(State.GetLong(State.K(Id, "dt"), 0L)) < (double)OpenDelay))
		{
			State.Set(key, 1);
			Mover.OpenSpec(GateId, Movers);
		}
	}

	private void Update()
	{
		if (State == null || !State.Valid)
		{
			return;
		}
		bool solved = Solved;
		if (solved)
		{
			OpenGates();
		}
		int p = State.GetInt(State.K(Id, "p"));
		for (int i = 1; i <= 4; i++)
		{
			Spot spot = spots[i];
			if (spot == null)
			{
				continue;
			}
			long num = State.GetLong(State.K(Id, Torch[i]), 0L);
			bool flag = solved || RoomState.Since(num) < 1.0;
			if (spot.Flame != null && spot.Flame.activeSelf != flag)
			{
				spot.Flame.SetActive(flag);
			}
			spot.Lamp.enabled = flag;
			if (spot.Glow != null)
			{
				spot.Glow.intensity = (flag ? 0.6f : 2.5f) * (0.8f + 0.2f * Mathf.Sin(Time.time * 2.2f + (float)i));
			}
			float num2 = (solved ? 1f : Out(i, p));
			float num3 = (0f - Sunk) * (1f - num2);
			if (float.IsNaN(spot.Height))
			{
				spot.Height = num3;
			}
			else
			{
				spot.Height = Mathf.MoveTowards(spot.Height, num3, ((num3 > spot.Height) ? 0.9f : 4f) * Time.deltaTime);
			}
			spot.Visual.localPosition = new Vector3(0f, spot.Height, 0f);
			if (!flag && !solved && (!SparksOnlyWhenUntouched || num2 == 0f) && Time.time >= spot.NextSpark)
			{
				spot.NextSpark = Time.time + Random.Range(1.6f, 3.2f);
				Vector3 vector = spot.Root.position + Vector3.up * (spot.Height + 1.4f);
				Fx.Play("vfx_HitSparks", vector, Quaternion.identity, 3f, 0.8f);
				Fx.Play("fx_ItemSparkles", vector + Vector3.up * 0.3f, Quaternion.identity, 4f);
			}
			if (num != spot.Seen)
			{
				spot.Seen = num;
				if (started && RoomState.Since(num) < 1.0)
				{
					Fx.Play("vfx_groundtorch_addFuel", spot.Root.position + Vector3.up * 1f, Quaternion.identity, 5f);
					Fx.Play("sfx_torch_swing", spot.Root.position, Quaternion.identity, 4f);
				}
			}
		}
		long num4 = State.GetLong(State.K(Id, "fail"), 0L);
		if (num4 != seenFail)
		{
			seenFail = num4;
			if (started && RoomState.Since(num4) < 1.0)
			{
				for (int j = 1; j <= 4; j++)
				{
					if (spots[j] != null)
					{
						Fx.Play("vfx_clubhit", spots[j].Root.position + Vector3.up * 0.4f, Quaternion.identity, 2f);
						Fx.Play("sfx_rock_hit", spots[j].Root.position, Quaternion.identity, 3f);
					}
				}
			}
		}
		if (solved && !wasDone && started)
		{
			Fx.Play("sfx_rock_wall_crumble", transform.position, Quaternion.identity, 8f);
		}
		wasDone = solved;
		started = true;
	}
}
