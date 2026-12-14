using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class KitchenMastery
{
	private sealed class StationRuntime
	{
		internal float SkillFactor;

		internal readonly RestoreState Restore = new RestoreState();
	}

	private sealed class RestoreState
	{
		internal readonly List<RestoreEntry> Entries = new List<RestoreEntry>(8);

		internal bool Restored;
	}

	private struct RestoreEntry
	{
		internal object Target;

		internal FieldInfo Field;

		internal float Value;
	}

	private enum FloatFieldKind : byte
	{
		CookTime,
		BurnTime
	}

	private struct FloatFieldPlan
	{
		internal FieldInfo Field;

		internal FloatFieldKind Kind;
	}

	private sealed class TypePlan
	{
		internal readonly FloatFieldPlan[] Floats;

		internal readonly FieldInfo[] ConversionCollections;

		internal TypePlan(FloatFieldPlan[] floats, FieldInfo[] conversionCollections)
		{
			Floats = floats;
			ConversionCollections = conversionCollections;
		}
	}

	[HarmonyPatch(typeof(CookingStation), "Interact")]
	private static class InteractPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CookingStation __instance, Humanoid __0)
		{
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (__instance == null || settings == null || !settings.KitchenMasteryEnabled.Value)
			{
				return;
			}
			Player player = __0 as Player;
			if (!(player == null) && !(player != Player.m_localPlayer))
			{
				if (!StationState.TryGetValue(__instance, out var value))
				{
					value = new StationRuntime();
					StationState.Add(__instance, value);
				}
				value.SkillFactor = SkillRuntime.SignedFactor(player, Skills.SkillType.Cooking);
			}
		}
	}

	[HarmonyPatch(typeof(CookingStation), "UpdateCooking")]
	private static class UpdateCookingPatch
	{
		[HarmonyPrefix]
		private static void Prefix(CookingStation __instance, out RestoreState __state)
		{
			__state = null;
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (__instance == null || settings == null || !settings.KitchenMasteryEnabled.Value || !StationState.TryGetValue(__instance, out var value) || Mathf.Approximately(value.SkillFactor, 0f))
			{
				return;
			}
			float num = Mathf.Clamp(settings.KitchenMasterySpeedAt100.Value * value.SkillFactor, -0.5f, 0.5f);
			float num2 = Mathf.Clamp(settings.KitchenMasteryBurnGraceAt100.Value * value.SkillFactor, -0.9f, 2f);
			if (!Mathf.Approximately(num, 0f) || !Mathf.Approximately(num2, 0f))
			{
				RestoreState restore = value.Restore;
				restore.Entries.Clear();
				restore.Restored = false;
				ApplyRecursive(__instance, num, num2, restore);
				if (restore.Entries.Count > 0)
				{
					__state = restore;
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(RestoreState __state)
		{
			Restore(__state);
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(RestoreState __state, Exception __exception)
		{
			Restore(__state);
			return __exception;
		}
	}

	private static readonly ConditionalWeakTable<CookingStation, StationRuntime> StationState = new ConditionalWeakTable<CookingStation, StationRuntime>();

	private static readonly Dictionary<Type, TypePlan> TypePlans = new Dictionary<Type, TypePlan>();

	private static void ApplyRecursive(object root, float speed, float grace, RestoreState state)
	{
		if (root == null || state == null)
		{
			return;
		}
		TypePlan plan = GetPlan(root.GetType());
		FloatFieldPlan[] floats = plan.Floats;
		for (int i = 0; i < floats.Length; i++)
		{
			FloatFieldPlan floatFieldPlan = floats[i];
			float num;
			try
			{
				num = (float)floatFieldPlan.Field.GetValue(root);
			}
			catch
			{
				continue;
			}
			float num2 = ((floatFieldPlan.Kind == FloatFieldKind.CookTime) ? Mathf.Max(0.1f, 1f - speed) : Mathf.Max(0.1f, 1f + grace));
			float num3 = num * num2;
			if (!Mathf.Approximately(num3, num))
			{
				state.Entries.Add(new RestoreEntry
				{
					Target = root,
					Field = floatFieldPlan.Field,
					Value = num
				});
				try
				{
					floatFieldPlan.Field.SetValue(root, num3);
				}
				catch
				{
					state.Entries.RemoveAt(state.Entries.Count - 1);
				}
			}
		}
		FieldInfo[] conversionCollections = plan.ConversionCollections;
		for (int j = 0; j < conversionCollections.Length; j++)
		{
			object value;
			try
			{
				value = conversionCollections[j].GetValue(root);
			}
			catch
			{
				continue;
			}
			if (!(value is IEnumerable enumerable))
			{
				continue;
			}
			foreach (object item in enumerable)
			{
				if (item != null)
				{
					Type type = item.GetType();
					if (type.Name.IndexOf("Conversion", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						ApplyRecursive(item, speed, grace, state);
					}
				}
			}
		}
	}

	private static TypePlan GetPlan(Type type)
	{
		if (type == null)
		{
			return new TypePlan(new FloatFieldPlan[0], new FieldInfo[0]);
		}
		if (TypePlans.TryGetValue(type, out var value))
		{
			return value;
		}
		FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		List<FloatFieldPlan> list = new List<FloatFieldPlan>();
		List<FieldInfo> list2 = new List<FieldInfo>();
		foreach (FieldInfo fieldInfo in fields)
		{
			if (fieldInfo.FieldType == typeof(float))
			{
				string text = fieldInfo.Name.ToLowerInvariant();
				if (text.Contains("cooktime"))
				{
					list.Add(new FloatFieldPlan
					{
						Field = fieldInfo,
						Kind = FloatFieldKind.CookTime
					});
				}
				else if ((text.Contains("burn") || text.Contains("overcook")) && text.Contains("time"))
				{
					list.Add(new FloatFieldPlan
					{
						Field = fieldInfo,
						Kind = FloatFieldKind.BurnTime
					});
				}
			}
			else if (fieldInfo.FieldType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(fieldInfo.FieldType) && CouldContainConversion(fieldInfo))
			{
				list2.Add(fieldInfo);
			}
		}
		value = new TypePlan(list.ToArray(), list2.ToArray());
		TypePlans[type] = value;
		return value;
	}

	private static bool CouldContainConversion(FieldInfo field)
	{
		if (field == null)
		{
			return false;
		}
		string text = field.Name ?? string.Empty;
		if (text.IndexOf("conversion", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		Type fieldType = field.FieldType;
		if (fieldType.IsArray)
		{
			Type elementType = fieldType.GetElementType();
			return elementType != null && elementType.Name.IndexOf("Conversion", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		if (fieldType.IsGenericType)
		{
			Type[] genericArguments = fieldType.GetGenericArguments();
			for (int i = 0; i < genericArguments.Length; i++)
			{
				if (genericArguments[i].Name.IndexOf("Conversion", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void Restore(RestoreState state)
	{
		if (state == null || state.Restored)
		{
			return;
		}
		state.Restored = true;
		List<RestoreEntry> entries = state.Entries;
		for (int num = entries.Count - 1; num >= 0; num--)
		{
			RestoreEntry restoreEntry = entries[num];
			try
			{
				restoreEntry.Field.SetValue(restoreEntry.Target, restoreEntry.Value);
			}
			catch
			{
			}
		}
		entries.Clear();
	}
}
