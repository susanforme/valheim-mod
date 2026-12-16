using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Mover : MonoBehaviour
{
	internal string Id = "";

	internal Vector3 Offset = Vector3.up * 4.2f;

	internal float Seconds = 2.5f;

	internal bool Sound = true;

	internal string SoundName = "sfx_stonedoor_sliding_open";

	internal float Turn;

	internal Vector3 Pivot;

	internal int Direction = 1;

	internal RoomState State;

	private long seen = -1L;

	private bool first = true;

	private Animator[] doors;

	private int shownState = int.MinValue;

	private float nextSound;

	private long movingFor = -1L;

	private long landedFor = -1L;

	internal string BurstName = "";

	internal Vector3 BurstAt;

	internal bool BurstAtEnd;

	internal bool IsOpen
	{
		get
		{
			if (State != null)
			{
				return State.GetInt(State.K(Id, "o")) == 1;
			}
			return false;
		}
	}

	private Vector3 Middle()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
		if (componentsInChildren.Length == 0)
		{
			return transform.position;
		}
		Bounds bounds = componentsInChildren[0].bounds;
		Renderer[] array = componentsInChildren;
		foreach (Renderer renderer in array)
		{
			bounds.Encapsulate(renderer.bounds);
		}
		return bounds.center;
	}

	internal void SetOpen(bool open)
	{
		SetOpen(open, Direction);
	}

	internal void SetOpen(bool open, int direction)
	{
		if (State != null && State.Valid && IsOpen != open)
		{
			State.Set(State.K(Id, "o"), open ? 1 : 0);
			State.Set(State.K(Id, "ot"), RoomState.Now());
			State.Set(State.K(Id, "dir"), (direction >= 0) ? 1 : (-1));
		}
	}

	internal static void OpenSpec(string spec, Dictionary<string, Mover> movers)
	{
		if (string.IsNullOrEmpty(spec) || movers == null)
		{
			return;
		}
		string[] array = spec.Split('|');
		foreach (string text in array)
		{
			bool flag = text.StartsWith("!", StringComparison.Ordinal);
			string[] array2 = (flag ? text.Substring(1) : text).Split(':');
			float result = 0f;
			if (array2.Length > 1)
			{
				float.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result);
			}
			if (array2[0].Length != 0 && movers.TryGetValue(array2[0], out var value))
			{
				if (flag)
				{
					value.SetOpen(open: false);
				}
				else
				{
					value.OpenAfter(result);
				}
			}
		}
	}

	internal void OpenAfter(float delay)
	{
		if (State != null && State.Valid && !IsOpen)
		{
			State.Set(State.K(Id, "o"), 1);
			State.Set(State.K(Id, "ot"), RoomState.Now() + (long)(Mathf.Max(0f, delay) * 10000000f));
			State.Set(State.K(Id, "dir"), (Direction >= 0) ? 1 : (-1));
		}
	}

	internal int AwayFrom(Vector3 from)
	{
		Animator animator = ((doors != null && doors.Length != 0) ? doors[0] : GetComponentInChildren<Animator>());
		if (animator == null)
		{
			return Direction;
		}
		if (!(Vector3.Dot(animator.transform.forward, from - animator.transform.position) < 0f))
		{
			return -1;
		}
		return 1;
	}

	private void UpdateDoors()
	{
		int num = State.GetInt(State.K(Id, "dir"), Direction);
		int num2 = (IsOpen ? ((num >= 0) ? 1 : (-1)) : 0);
		if (num2 == shownState)
		{
			return;
		}
		bool flag = shownState == int.MinValue;
		shownState = num2;
		Animator[] array = doors;
		foreach (Animator animator in array)
		{
			if (animator == null)
			{
				continue;
			}
			animator.SetInteger("state", num2);
			if (flag)
			{
				continue;
			}
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(animator.gameObject.name) : null);
			Door door = ((gameObject != null) ? gameObject.GetComponent<Door>() : null);
			EffectList effectList;
			if (door == null)
			{
				effectList = null;
			}
			else
			{
				effectList = ((num2 != 0) ? door.m_openEffects : door.m_closeEffects);
			}
			if (effectList == null || effectList.m_effectPrefabs == null)
			{
				continue;
			}
			EffectList.EffectData[] effectPrefabs = effectList.m_effectPrefabs;
			foreach (EffectList.EffectData effectData in effectPrefabs)
			{
				if (effectData != null && effectData.m_enabled && effectData.m_prefab != null)
				{
					Fx.Play(effectData.m_prefab.name, animator.transform.position, animator.transform.rotation, 4f);
				}
			}
		}
	}

	private void Update()
	{
		if (State == null || !State.Valid)
		{
			return;
		}
		if (doors == null)
		{
			doors = GetComponentsInChildren<Animator>(includeInactive: true);
		}
		if (doors.Length != 0)
		{
			UpdateDoors();
			return;
		}
		long num = State.GetLong(State.K(Id, "ot"), 0L);
		bool isOpen = IsOpen;
		double num2 = RoomState.Since(num);
		float num3 = ((num == 0L) ? 1f : Mathf.Clamp01((float)(num2 / (double)Seconds)));
		num3 = num3 * num3 * (3f - 2f * num3);
		float num4 = (isOpen ? num3 : (1f - num3));
		if (Turn != 0f)
		{
			Quaternion quaternion = Quaternion.AngleAxis(Turn * num4, Vector3.up);
			transform.localRotation = quaternion;
			transform.localPosition = Pivot - quaternion * Pivot + Offset * num4;
		}
		else
		{
			transform.localPosition = Offset * num4;
		}
		bool flag = SoundName.IndexOf("stone", StringComparison.OrdinalIgnoreCase) >= 0;
		if (num != seen && num2 >= 0.0)
		{
			seen = num;
			if (!first && num2 < (double)Seconds)
			{
				if (Sound)
				{
					Vector3 vector = ((Turn != 0f && transform.parent != null) ? transform.parent.TransformPoint(Pivot) : Middle());
					Fx.Play(SoundName, vector, Quaternion.identity);
					if (flag)
					{
						Fx.Shake(vector, 35f);
					}
					nextSound = Time.time + 2f;
				}
				if (BurstName.Length > 0 && !BurstAtEnd && transform.parent != null)
				{
					Fx.Play(BurstName, transform.parent.TransformPoint(BurstAt), Quaternion.identity);
				}
			}
			first = false;
		}
		else if ((Sound & flag) && num2 >= 0.0 && num2 < (double)Seconds - 0.5 && Time.time >= nextSound)
		{
			Vector3 vector2 = Middle();
			Fx.Play(SoundName, vector2, Quaternion.identity);
			Fx.Shake(vector2, 35f, 0.1f);
			nextSound = Time.time + 2f;
		}
		if (num2 >= 0.0 && num2 < (double)Seconds)
		{
			movingFor = num;
		}
		else if (num2 >= (double)Seconds && movingFor == num && landedFor != num)
		{
			landedFor = num;
			if (BurstName.Length > 0 && transform.parent != null)
			{
				Fx.Play(BurstName, transform.parent.TransformPoint(BurstAt), Quaternion.identity);
			}
			Fx.Play("sfx_rock_destroyed", Middle(), Quaternion.identity, 5f);
			Fx.Shake(Middle(), 30f, 0.12f);
		}
	}
}
