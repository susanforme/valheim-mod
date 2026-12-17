using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

internal static class BodyTrailSystem
{
	private enum BodyTrailTarget
	{
		LeftFoot,
		RightFoot,
		BothFeet,
		LeftHand,
		RightHand,
		BothHands
	}

	private sealed class BodyTrailDef
	{
		internal readonly string PrefabName;
		internal readonly BodyTrailTarget Target;
		internal BodyTrailDef(string prefabName, BodyTrailTarget target)
		{
			PrefabName = prefabName;
			Target = target;
		}
	}

	private sealed class State
	{
		internal int LeftItemHash;
		internal int RightItemHash;
		internal int CurrentSourceHash;
		internal int? CheckedFrame;
		internal List<MeleeWeaponTrail> Trails;
		internal BodyTrailDef CurrentDef;
		internal GameObject InstanceA;
		internal GameObject InstanceB;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLeftHandEquipped")]
	private static class VisEquipment_SetLeftHandEquipped_BodyTrail_Patch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_LeftBodyTrail(VisEquipment __instance, int hash, int variant)
		{
			try
			{
				if (!(__instance == null))
				{
					var state = States.GetOrCreateValue(__instance);
					if (state.LeftItemHash != hash) state.CheckedFrame = null;
					state.LeftItemHash = hash;
					RefreshBodyTrail(__instance, state);
				}
			}
			catch (Exception ex)
			{
				LogError("Patch", "SetLeftHandEquipped Postfix failed | hash=" + hash + " | character=" + GetCharacterName(__instance) + " | exception=" + ex);
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetRightHandEquipped")]
	private static class VisEquipment_SetRightHandEquipped_BodyTrail_Patch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_RightBodyTrail(VisEquipment __instance, int hash)
		{
			try
			{
				if (!(__instance == null))
				{
					var state = States.GetOrCreateValue(__instance);
					if (state.RightItemHash != hash) state.CheckedFrame = null;
					state.RightItemHash = hash;
					RefreshBodyTrail(__instance, state);
				}
			}
			catch (Exception ex)
			{
				LogError("Patch", "SetRightHandEquipped Postfix failed | hash=" + hash + " | character=" + GetCharacterName(__instance) + " | exception=" + ex);
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetWeaponTrails")]
	private static class VisEquipment_SetWeaponTrails_BodyTrail_Patch
	{
		private static void Postfix(VisEquipment __instance, bool enabled)
		{
			try
			{
				SetBodyTrails(__instance, enabled);
			}
			catch (Exception ex)
			{
				LogError("Patch", "SetWeaponTrails Postfix failed | enabled=" + enabled + " | character=" + GetCharacterName(__instance) + " | exception=" + ex);
			}
		}
	}

	private const string SystemPrefix = "HL";
	private const bool DebugLogging = false;
	private const string AttachName = "attach_trail_body";
	private static readonly ManualLogSource LogSource = BepInEx.Logging.Logger.CreateLogSource("HL:BodyTrailSystem");
	private static readonly BodyTrailDef[] Definitions = new BodyTrailDef[3]
	{
		new BodyTrailDef("BowEvoCoreBlackforest_DO", BodyTrailTarget.RightFoot),
		new BodyTrailDef("BowEvoCoreSwamp_DO", BodyTrailTarget.RightFoot),
		new BodyTrailDef("BowEvoCoreMountain_DO", BodyTrailTarget.RightFoot)
	};
	private static readonly ConditionalWeakTable<VisEquipment, State> States = new ConditionalWeakTable<VisEquipment, State>();
	private static bool TryGetDef(string prefabName, out BodyTrailDef def)
	{
		for (int i = 0; i < Definitions.Length; i++)
		{
			BodyTrailDef bodyTrailDef = Definitions[i];
			if (bodyTrailDef != null && string.Equals(bodyTrailDef.PrefabName, prefabName, StringComparison.Ordinal))
			{
				def = bodyTrailDef;
				return true;
			}
		}
		def = null;
		return false;
	}

	private static bool TryResolveDef(int hash, out GameObject itemPrefab, out BodyTrailDef def)
	{
		itemPrefab = null;
		def = null;
		if (hash == 0)
		{
			return false;
		}
		if (ObjectDB.instance == null)
		{
			return false;
		}
		itemPrefab = ObjectDB.instance.GetItemPrefab(hash);
		if (itemPrefab == null)
		{
			return false;
		}
		return TryGetDef(CleanPrefabName(itemPrefab.name), out def);
	}

	private static bool TryResolveCurrentDefinition(State state, out bool resolved, out int sourceHash, out GameObject itemPrefab, out BodyTrailDef def)
	{
		resolved = true;
		sourceHash = 0;
		itemPrefab = null;
		def = null;
		if (state == null)
		{
			return false;
		}
		if (TryResolveDef(state.LeftItemHash, out itemPrefab, out def))
		{
			sourceHash = state.LeftItemHash;
			return true;
		}
		resolved = state.LeftItemHash == 0 || itemPrefab != null;
		if (TryResolveDef(state.RightItemHash, out itemPrefab, out def))
		{
			sourceHash = state.RightItemHash;
			return true;
		}
		resolved &= state.RightItemHash == 0 || itemPrefab != null;
		return false;
	}

	private static string CleanPrefabName(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return prefabName;
		}
		return prefabName.Replace("(Clone)", "").Trim();
	}

	private static void RefreshBodyTrail(VisEquipment visEquipment, State state)
	{
		if (visEquipment == null)
		{
			return;
		}
		if (visEquipment.m_isArmorStand)
		{
			ClearBodyTrail(state);
			return;
		}
		// VisEquipment calls both setters in the same update, even on a no-op.
		// Never skip a retry when a bone, prefab or trail was missing.
		int frame = Time.frameCount;
		if (state.CheckedFrame == frame && (state.CurrentDef == null ||
			TargetRuntimeStateIsComplete(state, state.CurrentDef.Target))) return;
		if (!TryResolveCurrentDefinition(state, out var resolved, out var sourceHash, out var itemPrefab, out var def))
		{
			ClearBodyTrail(state);
			if (resolved) state.CheckedFrame = frame;
			return;
		}
		string text = def.PrefabName;
		if (state.CurrentSourceHash == sourceHash && state.CurrentDef == def && TargetRuntimeStateIsComplete(state, def.Target))
		{
			if (resolved) state.CheckedFrame = frame;
			return;
		}
		ClearBodyTrail(state);
		Transform transform = itemPrefab.transform.Find("attach_trail_body");
		if (transform == null)
		{
			LogWarning("Visual", "Body trail attach was not found | prefab=" + text + " | expectedChild=attach_trail_body | character=" + GetCharacterName(visEquipment));
			return;
		}
		Animator animator = FindAnimator(visEquipment);
		if (animator == null)
		{
			LogWarning("Visual", "Animator not found | prefab=" + text + " | character=" + GetCharacterName(visEquipment));
			return;
		}
		if (!animator.isHuman)
		{
			LogWarning("Visual", "Animator is not Humanoid | prefab=" + text + " | character=" + GetCharacterName(visEquipment));
			return;
		}
		state.CurrentSourceHash = sourceHash;
		state.CurrentDef = def;
		switch (def.Target)
		{
		case BodyTrailTarget.LeftFoot:
			state.InstanceA = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.LeftFoot, "LeftFoot");
			break;
		case BodyTrailTarget.RightFoot:
			state.InstanceA = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.RightFoot, "RightFoot");
			break;
		case BodyTrailTarget.BothFeet:
			state.InstanceA = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.LeftFoot, "LeftFoot");
			state.InstanceB = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.RightFoot, "RightFoot");
			break;
		case BodyTrailTarget.LeftHand:
			state.InstanceA = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.LeftHand, "LeftHand");
			break;
		case BodyTrailTarget.RightHand:
			state.InstanceA = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.RightHand, "RightHand");
			break;
		case BodyTrailTarget.BothHands:
			state.InstanceA = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.LeftHand, "LeftHand");
			state.InstanceB = CreateBodyTrailInstance(state, visEquipment, animator, transform, text, HumanBodyBones.RightHand, "RightHand");
			break;
		}
		if (state.InstanceA == null && state.InstanceB == null)
		{
			state.CurrentSourceHash = 0;
			state.CurrentDef = null;
			return;
		}
		if (resolved) state.CheckedFrame = frame;
	}

	private static bool TargetRuntimeStateIsComplete(State state, BodyTrailTarget target)
	{
		if (state == null)
		{
			return false;
		}
		if (target == BodyTrailTarget.BothFeet || target == BodyTrailTarget.BothHands)
		{
			if (state.InstanceA != null)
			{
				return state.InstanceB != null;
			}
			return false;
		}
		return state.InstanceA != null;
	}

	private static GameObject CreateBodyTrailInstance(State state, VisEquipment visEquipment, Animator animator, Transform sourceAttach, string prefabName, HumanBodyBones bone, string boneLabel)
	{
		Transform boneTransform = animator.GetBoneTransform(bone);
		if (boneTransform == null)
		{
			LogWarning("Visual", "Humanoid bone not found | prefab=" + prefabName + " | bone=" + boneLabel + " | character=" + GetCharacterName(visEquipment));
			return null;
		}
		GameObject gameObject;
		try
		{
			gameObject = UnityEngine.Object.Instantiate(sourceAttach.gameObject);
		}
		catch (Exception ex)
		{
			LogError("Visual", "Failed to instantiate body trail | prefab=" + prefabName + " | bone=" + boneLabel + " | exception=" + ex);
			return null;
		}
		if (gameObject == null)
		{
			LogWarning("Visual", "Instantiate returned null | prefab=" + prefabName + " | bone=" + boneLabel);
			return null;
		}
		gameObject.name = "HL_BodyTrail_" + prefabName + "_" + boneLabel;
		gameObject.transform.SetParent(boneTransform);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		DisableColliders(gameObject);
		SetInstanceTrails(state, gameObject, enabled: false);
		gameObject.SetActive(value: true);
		return gameObject;
	}

	private static Animator FindAnimator(VisEquipment visEquipment)
	{
		if (visEquipment == null)
		{
			return null;
		}
		try
		{
			Character component = visEquipment.GetComponent<Character>();
			if (component != null)
			{
				Animator componentInChildren = component.GetComponentInChildren<Animator>();
				if (componentInChildren != null)
				{
					return componentInChildren;
				}
			}
		}
		catch
		{
		}
		try
		{
			return visEquipment.GetComponentInChildren<Animator>();
		}
		catch
		{
			return null;
		}
	}

	private static void DisableColliders(GameObject instance)
	{
		if (instance == null)
		{
			return;
		}
		Collider[] componentsInChildren = instance.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (collider != null)
			{
				collider.enabled = false;
			}
		}
	}

	private static void SetBodyTrails(VisEquipment visEquipment, bool enabled)
	{
		if (visEquipment == null || !States.TryGetValue(visEquipment, out var state) || state.CurrentDef == null) return;
		SetInstanceTrails(state, state.InstanceA, enabled);
		SetInstanceTrails(state, state.InstanceB, enabled);
	}

	private static void SetInstanceTrails(State state, GameObject instance, bool enabled)
	{
		if (instance == null) return;
		// Keep dynamically added and inactive trails visible to the next toggle.
		var trails = state.Trails ??= new List<MeleeWeaponTrail>();
		instance.GetComponentsInChildren(true, trails);
		foreach (var trail in trails)
			if (trail != null) trail.Emit = enabled;
		trails.Clear();
	}

	private static void ClearBodyTrail(State state)
	{
		if (state.InstanceA != null)
		{
			SetInstanceTrails(state, state.InstanceA, enabled: false);
			UnityEngine.Object.Destroy(state.InstanceA);
		}
		if (state.InstanceB != null)
		{
			SetInstanceTrails(state, state.InstanceB, enabled: false);
			UnityEngine.Object.Destroy(state.InstanceB);
		}
		state.CheckedFrame = null;
		state.InstanceA = null;
		state.InstanceB = null;
		state.CurrentSourceHash = 0;
		state.CurrentDef = null;
	}

	private static string GetCharacterName(VisEquipment visEquipment)
	{
		if (visEquipment == null)
		{
			return "null";
		}
		Transform root = visEquipment.transform.root;
		if (!(root != null))
		{
			return visEquipment.gameObject.name;
		}
		return root.name;
	}

	private static void LogWarning(string section, string message)
	{
	}

	private static void LogError(string section, string message)
	{
	}
}
