using System;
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
		internal string CurrentPrefabName;
		internal BodyTrailDef CurrentDef;
		internal GameObject InstanceA;
		internal GameObject InstanceB;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLeftHandEquipped")]
	private static class VisEquipment_SetLeftHandEquipped_BodyTrail_Patch
	{
		private static void Postfix(VisEquipment __instance, int hash, int variant)
		{
			try
			{
				if (!(__instance == null))
				{
					States.GetOrCreateValue(__instance).LeftItemHash = hash;
					RefreshBodyTrail(__instance, "LeftItemChanged");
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
		private static void Postfix(VisEquipment __instance, int hash)
		{
			try
			{
				if (!(__instance == null))
				{
					States.GetOrCreateValue(__instance).RightItemHash = hash;
					RefreshBodyTrail(__instance, "RightItemChanged");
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

	private static bool TryResolveCurrentDefinition(State state, out int sourceHash, out GameObject itemPrefab, out BodyTrailDef def)
	{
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
		if (TryResolveDef(state.RightItemHash, out itemPrefab, out def))
		{
			sourceHash = state.RightItemHash;
			return true;
		}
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

	private static void RefreshBodyTrail(VisEquipment visEquipment, string reason)
	{
		if (visEquipment == null)
		{
			return;
		}
		State orCreateValue = States.GetOrCreateValue(visEquipment);
		if (visEquipment.m_isArmorStand)
		{
			ClearBodyTrail(visEquipment, orCreateValue, "ArmorStand");
			return;
		}
		if (!TryResolveCurrentDefinition(orCreateValue, out var sourceHash, out var itemPrefab, out var def))
		{
			ClearBodyTrail(visEquipment, orCreateValue, "NoMatchingDefinition");
			return;
		}
		string text = CleanPrefabName(itemPrefab.name);
		if (orCreateValue.CurrentSourceHash == sourceHash && orCreateValue.CurrentDef == def && orCreateValue.InstanceA != null && TargetRuntimeStateIsComplete(orCreateValue, def.Target))
		{
			return;
		}
		ClearBodyTrail(visEquipment, orCreateValue, reason);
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
		orCreateValue.CurrentSourceHash = sourceHash;
		orCreateValue.CurrentPrefabName = text;
		orCreateValue.CurrentDef = def;
		switch (def.Target)
		{
		case BodyTrailTarget.LeftFoot:
			orCreateValue.InstanceA = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.LeftFoot, "LeftFoot");
			break;
		case BodyTrailTarget.RightFoot:
			orCreateValue.InstanceA = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.RightFoot, "RightFoot");
			break;
		case BodyTrailTarget.BothFeet:
			orCreateValue.InstanceA = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.LeftFoot, "LeftFoot");
			orCreateValue.InstanceB = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.RightFoot, "RightFoot");
			break;
		case BodyTrailTarget.LeftHand:
			orCreateValue.InstanceA = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.LeftHand, "LeftHand");
			break;
		case BodyTrailTarget.RightHand:
			orCreateValue.InstanceA = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.RightHand, "RightHand");
			break;
		case BodyTrailTarget.BothHands:
			orCreateValue.InstanceA = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.LeftHand, "LeftHand");
			orCreateValue.InstanceB = CreateBodyTrailInstance(visEquipment, animator, transform, text, HumanBodyBones.RightHand, "RightHand");
			break;
		}
		if (orCreateValue.InstanceA == null && orCreateValue.InstanceB == null)
		{
			orCreateValue.CurrentSourceHash = 0;
			orCreateValue.CurrentPrefabName = null;
			orCreateValue.CurrentDef = null;
			return;
		}
		int num = CountTrails(orCreateValue);
		LogInfo("Visual", "Body trail ready | prefab=" + text + " | target=" + def.Target.ToString() + " | trails=" + num + " | character=" + GetCharacterName(visEquipment));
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

	private static GameObject CreateBodyTrailInstance(VisEquipment visEquipment, Animator animator, Transform sourceAttach, string prefabName, HumanBodyBones bone, string boneLabel)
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
		MeleeWeaponTrail[] componentsInChildren = gameObject.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		foreach (MeleeWeaponTrail meleeWeaponTrail in componentsInChildren)
		{
			if (meleeWeaponTrail != null)
			{
				meleeWeaponTrail.Emit = false;
			}
		}
		gameObject.SetActive(value: true);
		LogInfo("Visual", "Body trail instance created | prefab=" + prefabName + " | bone=" + boneLabel + " | trails=" + componentsInChildren.Length + " | character=" + GetCharacterName(visEquipment));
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
		if (componentsInChildren.Length != 0)
		{
			LogInfo("Visual", "Body trail colliders disabled | instance=" + instance.name + " | count=" + componentsInChildren.Length);
		}
	}

	private static void SetBodyTrails(VisEquipment visEquipment, bool enabled)
	{
		if (!(visEquipment == null) && States.TryGetValue(visEquipment, out var value) && value.CurrentDef != null)
		{
			int num = 0;
			num += SetInstanceTrails(value.InstanceA, enabled);
			num += SetInstanceTrails(value.InstanceB, enabled);
			if (num > 0)
			{
				LogInfo("Trail", "Body trails updated | prefab=" + (value.CurrentPrefabName ?? "none") + " | target=" + value.CurrentDef.Target.ToString() + " | enabled=" + enabled + " | count=" + num + " | character=" + GetCharacterName(visEquipment));
			}
		}
	}

	private static int SetInstanceTrails(GameObject instance, bool enabled)
	{
		if (instance == null)
		{
			return 0;
		}
		MeleeWeaponTrail[] componentsInChildren = instance.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		int num = 0;
		foreach (MeleeWeaponTrail meleeWeaponTrail in componentsInChildren)
		{
			if (!(meleeWeaponTrail == null))
			{
				meleeWeaponTrail.Emit = enabled;
				num++;
			}
		}
		return num;
	}

	private static int CountTrails(State state)
	{
		if (state == null)
		{
			return 0;
		}
		int num = 0;
		if (state.InstanceA != null)
		{
			num += state.InstanceA.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true).Length;
		}
		if (state.InstanceB != null)
		{
			num += state.InstanceB.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true).Length;
		}
		return num;
	}

	private static void ClearBodyTrail(VisEquipment visEquipment, State state, string reason)
	{
		if (state != null)
		{
			bool num = state.InstanceA != null || state.InstanceB != null;
			string text = state.CurrentPrefabName ?? "none";
			if (state.InstanceA != null)
			{
				SetInstanceTrails(state.InstanceA, enabled: false);
				UnityEngine.Object.Destroy(state.InstanceA);
			}
			if (state.InstanceB != null)
			{
				SetInstanceTrails(state.InstanceB, enabled: false);
				UnityEngine.Object.Destroy(state.InstanceB);
			}
			state.InstanceA = null;
			state.InstanceB = null;
			state.CurrentSourceHash = 0;
			state.CurrentPrefabName = null;
			state.CurrentDef = null;
			if (num)
			{
				LogInfo("Visual", "Body trail destroyed | prefab=" + text + " | reason=" + reason + " | character=" + GetCharacterName(visEquipment));
			}
		}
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

	private static void LogInfo(string section, string message)
	{
	}

	private static void LogWarning(string section, string message)
	{
	}

	private static void LogError(string section, string message)
	{
	}
}
