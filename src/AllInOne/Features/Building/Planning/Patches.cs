using System;
using System.Collections;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using PlanBuild.Blueprints.Components;
using PlanBuild.Plans;
using UnityEngine;

namespace PlanBuild;

internal static class Patches
{
	internal const string AzuCraftyBoxesGUID = "Azumatt.AzuCraftyBoxes";
	private const string GizmoGUID = "bruce.valheim.comfymods.gizmo";
	private const string ValheimRaftGUID = "BepIn.Sarcen.ValheimRAFT";

	internal static readonly Harmony Harmony = new Harmony("AllInOne.Planning");

	internal static void Apply()
	{
		Harmony.PatchAll(typeof(PlanAuthority));
		Harmony.PatchAll(typeof(PlanPiece));
		if (Chainloader.PluginInfos.ContainsKey(ValheimRaftGUID))
			Harmony.PatchAll(typeof(Raft));
		if (!AllInOne.Settings.Dedicated && Chainloader.PluginInfos.ContainsKey(GizmoGUID))
			Gizmo.Apply();
	}

	private static class Raft
	{
		private static readonly Type Root = AccessTools.TypeByName("ValheimRAFT.MoveableBaseRootComponent");
		private static readonly MethodInfo Attach = Root == null ? null : AccessTools.Method(Root, "AddNewPiece");
		private static readonly MethodInfo Placed = AccessTools.Method("ValheimRAFT.Patches.ValheimRAFT_Patch:PlacedPiece");

		[HarmonyPatch(typeof(PlanPiece), nameof(PlanPiece.CalculateSupported)), HarmonyPrefix]
		private static bool Supported(PlanPiece __instance, ref bool __result)
		{
			if (Root == null || !__instance.GetComponentInParent(Root)) return true;
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(PlanPiece), nameof(PlanPiece.OnPieceReplaced)), HarmonyPrefix]
		private static void Replaced(GameObject originatingPiece, GameObject placedPiece)
		{
			if (Root == null) return;
			var root = originatingPiece.GetComponentInParent(Root);
			if (root) Attach?.Invoke(root, new object[] { placedPiece.GetComponent<Piece>() });
		}

		[HarmonyPatch(typeof(PlacementComponent), nameof(PlacementComponent.OnPiecePlaced)), HarmonyPrefix]
		private static void PiecePlaced(GameObject placedPiece) =>
			Placed?.Invoke(null, new object[] { Player.m_localPlayer, placedPiece });
	}

	private static class Gizmo
	{
		private static readonly Type Type = AccessTools.TypeByName("ComfyGizmo.Gizmos");
		private static readonly FieldInfo Instances = AccessTools.Field(Type, "_gizmoInstances");
		private static readonly FieldInfo Root = AccessTools.Field(Type, "_gizmoRoot");
		private static readonly MethodInfo Hide = AccessTools.Method(Type, "Hide");
		private static readonly MethodInfo Position = AccessTools.Method(Type, "SetPosition");

		internal static void Apply()
		{
			var update = AccessTools.Method("ComfyGizmo.PlayerPatch:UpdatePlacementPostfix");
			if (update == null || Instances == null || Root == null) return;
			Harmony.Patch(update, prefix: new HarmonyMethod(typeof(Gizmo), nameof(Before)));
			Harmony.PatchAll(typeof(Gizmo));
		}

		private static void ForEach(MethodInfo method, params object[] args)
		{
			if (Instances.GetValue(null) is not IEnumerable items) return;
			foreach (var item in items)
				if (Root.GetValue(item) is UnityEngine.Object root && root) method?.Invoke(item, args);
		}

		private static bool Before()
		{
			var player = Player.m_localPlayer;
			if (!player || !player.m_buildPieces || !player.m_placementGhost) return true;
			if (ToolComponentBase.TryGetActive(out var tool) && tool.SuppressGizmo ||
				player.m_buildPieces.name.StartsWith("_PlanHammerPieceTable", StringComparison.Ordinal) &&
				player.m_placementGhost.name.StartsWith("piece_plan_delete", StringComparison.Ordinal))
			{
				ForEach(Hide);
				return false;
			}
			return !player.m_buildPieces.name.StartsWith("_BlueprintPieceTable", StringComparison.Ordinal) ||
				!(ZInput.GetButton(Config.ShiftModifierButton.Name) || ZInput.GetButton(Config.CtrlModifierButton.Name) ||
					ZInput.GetButton(Config.AltModifierButton.Name));
		}

		[HarmonyPatch(typeof(Player), "UpdatePlacementGhost"), HarmonyPostfix]
		private static void Update(Player __instance)
		{
			if (__instance == Player.m_localPlayer && ToolComponentBase.TryGetActive(out var tool))
				ForEach(Position, tool.transform.position);
		}
	}
}
