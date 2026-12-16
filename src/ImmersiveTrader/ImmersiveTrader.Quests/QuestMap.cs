using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestMap
{
	private static Minimap.PinData pin;

	private static Minimap owner;

	private static Vector3 pos;

	private static float size;

	private static readonly FieldInfo Pins = AccessTools.Field(typeof(Minimap), "m_pins");

	private static bool OnMap()
	{
		return ((Pins != null && (bool)Minimap.instance) ? (Pins.GetValue(Minimap.instance) as List<Minimap.PinData>) : null)?.Contains(pin) ?? true;
	}

	internal static void Set(Vector3? center, float radius)
	{
		if (!Minimap.instance)
		{
			pin = null;
			owner = null;
			return;
		}
		if (owner != Minimap.instance)
		{
			pin = null;
			owner = Minimap.instance;
		}
		if (pin != null && !OnMap())
		{
			pin = null;
		}
		if (!center.HasValue)
		{
			Remove();
		}
		else if (pin != null && (pos - center.Value).sqrMagnitude < 1f)
		{
			if (!Mathf.Approximately(size, radius * 2f))
			{
				pin.m_worldSize = radius * 2f;
				size = radius * 2f;
			}
		}
		else
		{
			Remove();
			pin = Minimap.instance.AddPin(center.Value, Minimap.PinType.EventArea, "", save: false, isChecked: false, 0L);
			pin.m_worldSize = radius * 2f;
			pos = center.Value;
			size = radius * 2f;
		}
	}

	internal static void Remove()
	{
		if (pin != null && (bool)Minimap.instance && owner == Minimap.instance)
		{
			Minimap.instance.RemovePin(pin);
		}
		pin = null;
	}

	internal static float Widen(float radius, Vector3 centre, Vector3 player)
	{
		Vector3 vector = centre - player;
		vector.y = 0f;
		float num = vector.magnitude - 400f;
		if (!(num <= 0f))
		{
			return Mathf.Min(radius + num * 0.25f, 3000f);
		}
		return radius;
	}
}
