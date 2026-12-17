using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

// Recheck at world entry, after plugins have installed their patches. These
// flags choose equivalent implementations, never enable gameplay features.
internal static class BaseCompatibility
{
	internal static bool PieceOnly { get; private set; }
	internal static bool UploadArray { get; private set; }
	internal static bool ReadPairs { get; private set; }

	internal static void Reset() => PieceOnly = UploadArray = ReadPairs = false;

	internal static void Check()
	{
		Reset();
		try { Inspect(); }
		catch (System.Exception e)
		{
			Reset();
			QueryHooks.Warn(typeof(WearNTear), "SetHealthVisual", e.GetType().Name);
		}
	}

	private static void Inspect()
	{
		var health = QueryHooks.Unique(typeof(WearNTear), "SetHealthVisual");
		PieceOnly = health != null && LocalHealth(Harmony.GetPatchInfo(health));
		UploadArray = true;
		// Both public overloads forward to further overloads with update flags.
		foreach (var method in typeof(Mesh).GetMethods(BindingFlags.Public | BindingFlags.Instance))
			if (method.Name == "SetUVs" && !Untouched(method)) { UploadArray = false; break; }
		ReadPairs = Untouched(typeof(Physics).GetMethod("IgnoreCollision",
			new[] { typeof(Collider), typeof(Collider), typeof(bool) })) &&
			Untouched(QueryHooks.Unique(typeof(Physics), "GetIgnoreCollision"));
		if (!PieceOnly) QueryHooks.Warn(typeof(WearNTear), "SetHealthVisual");
		if (!UploadArray) QueryHooks.Warn(typeof(Mesh), "SetUVs");
		if (!ReadPairs) QueryHooks.Warn(typeof(Physics), "IgnoreCollision");
	}

	private static bool Untouched(MethodInfo method) => method != null &&
		(Harmony.GetPatchInfo(method) is not { } info || info.Prefixes.Count + info.Postfixes.Count +
			info.Finalizers.Count + info.Transpilers.Count + info.ILManipulators.Count == 0);

	internal static bool LocalHealth(Patches info)
	{
		if (info == null) return true;
		if (info.Prefixes.Count != 0 || info.Finalizers.Count != 0 || info.ILManipulators.Count != 0) return false;
		foreach (var patch in info.Transpilers)
			if (patch.owner != AllInOnePlugin.PluginGuid ||
				patch.PatchMethod?.DeclaringType?.FullName != "AllInOne.CommunityPatch.LocalTransforms" ||
				patch.PatchMethod.Name != "Transpiler") return false;
		foreach (var patch in info.Postfixes)
		{
			var method = patch.PatchMethod;
			var type = method?.DeclaringType;
			if (patch.owner == AllInOnePlugin.PluginGuid && type?.FullName == "AllInOne.CommunityPatch.Client.BuildingBatch"
				&& method.Name == "AllInOne_Health") continue;
			// Seasons rechecks the cover controller for this same piece only.
			if (patch.owner != "shudnal.Seasons" || type?.FullName != "Seasons.WearNTear_SetHealthVisual_UpdateCoverStatus" ||
				method.Name != "Postfix" || !ModHooks.Matches(patch.owner, "1.11.0", type.Assembly) ||
				!method.IsStatic || method.ReturnType != typeof(void) || method.GetParameters() is not { Length: 1 } args ||
				args[0].ParameterType != typeof(WearNTear)) return false;
		}
		return true;
	}
}
