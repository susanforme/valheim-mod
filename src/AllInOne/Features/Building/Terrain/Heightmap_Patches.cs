using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal class Heightmap_Patches
{
	[HarmonyPatch(typeof(TerrainComp))]
	private static class Heightmap_Patch
	{
		[HarmonyPriority(400)]
		[HarmonyTranspiler]
		[HarmonyPatch(typeof(TerrainComp), "LevelTerrain")]
		public static IEnumerable<CodeInstruction> TerrainCompLevelTerrainTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			foreach (CodeInstruction instruction in instructions)
			{
				if (instruction.Is(OpCodes.Ldc_R4, -8f))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "Min"));
				}
				else if (instruction.Is(OpCodes.Ldc_R4, 8f))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "Max"));
				}
				else
				{
					yield return instruction;
				}
			}
		}

		[HarmonyPriority(400)]
		[HarmonyTranspiler]
		[HarmonyPatch(typeof(TerrainComp), "RaiseTerrain")]
		public static IEnumerable<CodeInstruction> TerrainCompRaiseTerrainTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			foreach (CodeInstruction instruction in instructions)
			{
				if (instruction.Is(OpCodes.Ldc_R4, -8f))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "Min"));
				}
				else if (instruction.Is(OpCodes.Ldc_R4, 8f))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "Max"));
				}
				else
				{
					yield return instruction;
				}
			}
		}

		[HarmonyPriority(400)]
		[HarmonyTranspiler]
		[HarmonyPatch(typeof(TerrainComp), "ApplyToHeightmap")]
		public static IEnumerable<CodeInstruction> TerrainCompApplyToHeightmapTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			int i = 0;
			foreach (CodeInstruction instruction in instructions)
			{
				if (instruction.Is(OpCodes.Ldc_R4, -8f))
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "Min"));
				}
				else if (instruction.Is(OpCodes.Ldc_R4, 8f))
				{
					if (i == 0)
					{
						yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "MinAbs"));
					}
					else
					{
						yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LandscapeTools), "Max"));
					}
					i++;
				}
				else
				{
					yield return instruction;
				}
			}
		}
	}

	[HarmonyPatch(typeof(TerrainComp), "PaintCleared")]
	private static class DeepNorthSnowPaint_Patch
	{
		private static void Prefix(Vector3 worldPos, TerrainOp.Settings settings, out Color? __state)
		{
			__state = null;
			if (LandscapeTools.Enabled && settings.m_paintType == TerrainModifier.PaintType.DeepSnow && WorldGenerator.IsDeepnorth(worldPos.x, worldPos.z))
			{
				__state = Heightmap.m_paintMaskDeepSnow;
				Heightmap.m_paintMaskDeepSnow = RampTerrain.DeepNorthSnow;
			}
		}

		private static void Finalizer(Color? __state)
		{
			if (__state.HasValue)
			{
				Heightmap.m_paintMaskDeepSnow = __state.Value;
			}
		}
	}

	// Older game builds have no natural snow regeneration. SetSnowMask is a manual
	// operation and must never be blocked in place of the newer coroutine.
	[HarmonyPatch]
	private static class SnowRegrowth_Patch
	{
		private static readonly MethodInfo Increment = typeof(TerrainComp)
			.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			.FirstOrDefault(method => method.Name == "IncrementSnowMask" && method.ReturnType == typeof(IEnumerator));

		private static bool Prepare() => Increment != null;

		private static MethodBase TargetMethod() => Increment;

		private static bool Prefix(ref IEnumerator __result)
		{
			if (!LandscapeTools.Enabled || LandscapeSettings.snowRegrowth.Value)
			{
				return true;
			}
			__result = Enumerable.Empty<object>().GetEnumerator();
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece", new Type[] { typeof(Piece) })]
	private static class SnowWrongBiome_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Player __instance, Piece piece, bool __result)
		{
			if (!__result && !(piece == null) && piece.name.StartsWith("mm_paint_snow") && __instance.GetPlacementStatus() == Player.PlacementStatus.WrongBiome)
			{
				__instance.Message(MessageHud.MessageType.Center, RampText.Get("snow_wrong_biome"));
			}
		}
	}
}
