using System;
using System.Diagnostics;
using System.Reflection;
using EpicLoot.LegendarySystem;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

internal static class SetEffectWarmup
{
	[HarmonyPatch(typeof(Player), "OnSpawned")]
	private static class Player_OnSpawned_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				Run("SpiritAnimal", () =>
				{
					SpiritAnimal.WarmupForPlayer(__instance, Drawn);
				});
			}
		}
	}

	private static readonly Type[] CompiledTypes = new Type[56]
	{
		typeof(Earthshaker),
		typeof(FreyjaWings),
		typeof(KineticQuake),
		typeof(KineticQuakeRocks),
		typeof(KineticQuakeHud),
		typeof(Firebrand),
		typeof(Frostwalker),
		typeof(SE_Frostwalker),
		typeof(FrostwalkerIceField),
		typeof(FrostwalkerSnow),
		typeof(FloeTemplate),
		typeof(SpiritAnimal),
		typeof(SpiritAnimalVisual),
		typeof(EitrBarrier),
		typeof(SE_EitrBarrier),
		typeof(EitrInfusion),
		typeof(SE_EitrInfusion),
		typeof(EitrInfusionAura),
		typeof(AuraFade),
		typeof(HelsHarvest),
		typeof(Vanish),
		typeof(LifeSiphon),
		typeof(LifeSiphonAura),
		typeof(QuarryMark),
		typeof(QuarryMarker),
		typeof(ConjuredArrows),
		typeof(ElementalArchery),
		typeof(PiercingBolts),
		typeof(Interconnected),
		typeof(DeepWell),
		typeof(ConvertHealthToEitr),
		typeof(Sniper),
		typeof(SniperVisuals),
		typeof(SniperCharge),
		typeof(SniperArrowFx),
		typeof(SniperArrowMarker),
		typeof(LightPulse),
		typeof(OverwhelmingLaunch),
		typeof(LaunchedWeaponVisual),
		typeof(Artillery),
		typeof(Assassin),
		typeof(AssassinChargeHud),
		typeof(LocalFx),
		typeof(SetAbilityKeyHint),
		typeof(WeaponAuraKit),
		typeof(SetVisuals),
		typeof(FallingLeaves),
		typeof(SetDrawArrow),
		typeof(ShieldThrow),
		typeof(ThrownShieldVisual),
		typeof(SetGaugeBar),
		typeof(ReduceStaggerTaken),
		typeof(HomingMissile),
		typeof(HomingProjectile),
		typeof(HomingWisp),
		typeof(HomingWispBall)
	};

	private static bool _compiled;

	private static bool Drawn => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

	internal static void OnPrefabsRegistered()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		bool drawn = Drawn;
		Run("Earthshaker", () =>
		{
			Earthshaker.WarmupAtLoad(drawn);
		});
		Run("Frostwalker", () =>
		{
			Frostwalker.WarmupAtLoad(drawn);
		});
		Run("KineticQuake", () =>
		{
			if (drawn)
			{
				KineticQuake.WarmupFx();
			}
		});
		Run("QuarryMark", () =>
		{
			QuarryMark.WarmupAtLoad(drawn);
		});
		Run("EitrBarrier", () =>
		{
			EitrBarrier.WarmupAtLoad(drawn);
		});
		Run("EitrInfusion", () =>
		{
			EitrInfusion.WarmupAtLoad(drawn);
		});
		Run("SpiritAnimal", () =>
		{
			SpiritAnimal.WarmupAtLoad(drawn);
		});
		Run("SniperVisuals", () =>
		{
			SniperVisuals.WarmupAtLoad(drawn);
		});
		Run("SetVisuals", () =>
		{
			SetVisuals.WarmupAtLoad(drawn);
		});
		Run("HomingWisp", () =>
		{
			HomingWisp.WarmupAtLoad(drawn);
		});
		long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
		int compiled = 0;
		if (!_compiled)
		{
			_compiled = true;
			Run("compile", () =>
			{
				Type[] compiledTypes = CompiledTypes;
				foreach (Type type in compiledTypes)
				{
					compiled += Compile(type);
				}
			});
		}
		EpicLoot.Log($"[SetEffectWarmup] set effect assets in {elapsedMilliseconds} ms, {compiled} methods compiled in " + $"{stopwatch.ElapsedMilliseconds - elapsedMilliseconds} ms.");
	}

	private static void Run(string name, Action step)
	{
		try
		{
			step();
		}
		catch (Exception arg)
		{
			EpicLoot.LogWarning($"[SetEffectWarmup] {name}: {arg}");
		}
	}

	private static int Compile(Type type)
	{
		if (type.ContainsGenericParameters)
		{
			return 0;
		}
		int num = 0;
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			if (TryCompile(methods[i]))
			{
				num++;
			}
		}
		ConstructorInfo[] constructors = type.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < constructors.Length; i++)
		{
			if (TryCompile(constructors[i]))
			{
				num++;
			}
		}
		Type[] nestedTypes = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
		foreach (Type type2 in nestedTypes)
		{
			num += Compile(type2);
		}
		return num;
	}

	private static bool TryCompile(MethodBase method)
	{
		if (method.IsAbstract || method.ContainsGenericParameters || method.GetMethodBody() == null)
		{
			return false;
		}
		try
		{
			method.MethodHandle.GetFunctionPointer();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
