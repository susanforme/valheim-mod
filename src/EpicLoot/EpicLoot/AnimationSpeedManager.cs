using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

internal class AnimationSpeedManager
{
	public delegate double Handler(Character character, double speed);

	private static readonly Harmony harmony = new Harmony("AnimationSpeedManager");

	private static bool hasMarkerPatch = false;

	private static readonly MethodInfo method = AccessTools.DeclaredMethod(typeof(CharacterAnimEvent), "CustomFixedUpdate");

	private static int index = 0;

	private static bool changed = false;

	private static Handler[][] handlers = Array.Empty<Handler[]>();

	private static readonly Dictionary<int, List<Handler>> handlersPriorities = new Dictionary<int, List<Handler>>();

	private static bool? _useExternal;

	private static MethodInfo _externalAdd;

	private static Type _externalHandler;

	public static void Add(Handler handler, int priority = 400)
	{
		bool valueOrDefault = _useExternal == true;
		if (!_useExternal.HasValue)
		{
			valueOrDefault = ResolveExternal();
			_useExternal = valueOrDefault;
		}
		if (_useExternal == true)
		{
			try
			{
				Delegate obj = Delegate.CreateDelegate(_externalHandler, handler.Target, handler.Method);
				_externalAdd.Invoke(null, new object[2] { obj, priority });
				return;
			}
			catch (Exception ex)
			{
				EpicLoot.LogWarning("Failed to forward attack-speed handler to external AnimationSpeedManager, falling back to bundled copy: " + ex.Message);
				_useExternal = false;
			}
		}
		if (!hasMarkerPatch)
		{
			harmony.Patch(method, null, null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(AnimationSpeedManager), "markerPatch")), null);
			hasMarkerPatch = true;
		}
		if (!handlersPriorities.TryGetValue(priority, out var value))
		{
			handlersPriorities.Add(priority, value = new List<Handler>());
			harmony.Patch(method, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(AnimationSpeedManager), "wrapper")));
		}
		value.Add(handler);
		handlers = (from kv in handlersPriorities
			orderby kv.Key
			select kv.Value.ToArray()).ToArray();
	}

	private static bool ResolveExternal()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			try
			{
				Type type = assembly.GetType("AnimationSpeedManager", throwOnError: false);
				if (type == null || type.Assembly == typeof(AnimationSpeedManager).Assembly)
				{
					continue;
				}
				Type nestedType = type.GetNestedType("Handler", BindingFlags.Public | BindingFlags.NonPublic);
				MethodInfo methodInfo = type.GetMethod("Add", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (!(nestedType == null) && !(methodInfo == null))
				{
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length >= 1 && !(parameters[0].ParameterType != nestedType))
					{
						_externalHandler = nestedType;
						_externalAdd = methodInfo;
						EpicLoot.Log("Routing attack-speed handlers into external AnimationSpeedManager from " + assembly.GetName().Name);
						return true;
					}
				}
			}
			catch
			{
			}
		}
		return false;
	}

	private static void wrapper(Character ___m_character, Animator ___m_animator)
	{
		double num = (double)___m_animator.speed * 10000000.0 % 100.0;
		if ((!(num > 10.0) || !(num < 30.0)) && !(___m_animator.speed <= 0.001f))
		{
			double num2 = ___m_animator.speed;
			double num3 = handlers[index++].Aggregate(num2, (double current, Handler handler) => handler(___m_character, current));
			if (num3 != num2)
			{
				___m_animator.speed = (float)(num3 - num3 % 1E-05);
				changed = true;
			}
		}
	}

	private static void markerPatch(Animator ___m_animator)
	{
		if (changed)
		{
			double num = (double)___m_animator.speed * 10000000.0 % 100.0;
			if ((num < 10.0 || num > 30.0) ? true : false)
			{
				___m_animator.speed += 1.9E-06f;
			}
			changed = false;
		}
		index = 0;
	}
}
