using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

internal static class WeaponAttachMirror
{
	private sealed class Def
	{
		internal readonly string PrefabName;
		internal readonly string MirrorAttachName;
		internal Def(string prefabName, string mirrorAttachName = "attach_mirror")
		{
			PrefabName = prefabName;
			MirrorAttachName = mirrorAttachName;
		}
	}

	private sealed class State
	{
		internal GameObject MirrorInstance;
		internal int CurrentRightItemHash;
		internal string CurrentPrefabName;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetRightHandEquipped")]
	private static class VisEquipment_SetRightHandEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, int hash)
		{
			try
			{
				RefreshMirrorVisual(__instance, hash);
				RegisterRightHandTrailFix(__instance, hash);
			}
			catch (Exception arg)
			{
				LogError("Patch", $"SetRightHandEquipped Postfix failed | hash={hash} | character={GetCharacterName(__instance)} | exception={arg}");
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetWeaponTrails")]
	private static class VisEquipment_SetWeaponTrails_Patch
	{
		private static void Postfix(VisEquipment __instance, bool enabled)
		{
			try
			{
				SetMirrorTrails(__instance, enabled);
			}
			catch (Exception arg)
			{
				LogError("Patch", $"SetWeaponTrails Postfix failed | enabled={enabled} | character={GetCharacterName(__instance)} | exception={arg}");
			}
		}
	}

	[HarmonyPatch(typeof(ItemStand), "SetVisualItem")]
	private static class ItemStand_SetVisualItem_Patch
	{
		private static void Postfix(ItemStand __instance, int itemHash, int variant, int quality)
		{
			try
			{
				RefreshItemStandMirror(__instance, itemHash, variant, quality);
			}
			catch (Exception arg)
			{
				LogError("ItemStand", $"SetVisualItem Postfix failed | hash={itemHash} | exception={arg}");
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetBackEquipped")]
	private static class VisEquipment_SetBackEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, int rightItem, int rightQuality)
		{
			try
			{
				RefreshBackMirror(__instance, rightItem, rightQuality);
			}
			catch (Exception arg)
			{
				LogError("Back", $"SetBackEquipped Postfix failed | hash={rightItem} | character={GetCharacterName(__instance)} | exception={arg}");
			}
		}
	}

	private const string SystemPrefix = "WG";
	private const bool EnableLogs = false;
	private static readonly ManualLogSource LogSource = BepInEx.Logging.Logger.CreateLogSource("WG:WeaponAttachMirror");
	private static readonly Def[] Definitions = new Def[12]
	{
		new Def("DaggerDualBone_DO"),
		new Def("DaggerDualBronze_DO"),
		new Def("DaggerDualIron_DO"),
		new Def("DaggerDualBlackmetal_DO"),
		new Def("DaggerDualFlametal_DO"),
		new Def("ClawDualBoneDO"),
		new Def("ClawDualIronDO"),
		new Def("ClawDualSilverDO"),
		new Def("ClawDualBlackmetalDO"),
		new Def("ClawDualFlametalDO"),
		new Def("SaberDualCaptain_DO"),
		new Def("SaberDualEmir_DO")
	};
	private static readonly ConditionalWeakTable<VisEquipment, State> States = new ConditionalWeakTable<VisEquipment, State>();
	private static bool TryGetDef(string prefabName, out Def def)
	{
		for (int i = 0; i < Definitions.Length; i++)
		{
			Def def2 = Definitions[i];
			if (string.Equals(def2.PrefabName, prefabName, StringComparison.Ordinal))
			{
				def = def2;
				return true;
			}
		}
		def = null;
		return false;
	}

	private static void RefreshMirrorVisual(VisEquipment visEquipment, int rightItemHash)
	{
		if (visEquipment == null)
		{
			return;
		}
		State orCreateValue = States.GetOrCreateValue(visEquipment);
		if (rightItemHash != 0 && orCreateValue.CurrentRightItemHash == rightItemHash && orCreateValue.MirrorInstance != null)
		{
			return;
		}
		ClearMirrorVisual(visEquipment, orCreateValue, (rightItemHash == 0) ? "RightItemRemoved" : "RightItemChanged");
		if (rightItemHash == 0)
		{
			return;
		}
		if (ObjectDB.instance == null)
		{
			LogWarning("Visual", $"ObjectDB is not available | hash={rightItemHash} | character={GetCharacterName(visEquipment)}");
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(rightItemHash);
		if (itemPrefab == null)
		{
			LogWarning("Visual", $"Item prefab was not found | hash={rightItemHash} | character={GetCharacterName(visEquipment)}");
			return;
		}
		string name = itemPrefab.name;
		if (!TryGetDef(name, out var def))
		{
			return;
		}
		if (visEquipment.m_leftHand == null)
		{
			LogWarning("Visual", "Left-hand joint is missing | prefab=" + name + " | character=" + GetCharacterName(visEquipment));
			return;
		}
		Transform transform = itemPrefab.transform.Find(def.MirrorAttachName);
		if (transform == null)
		{
			LogWarning("Visual", "Mirror attach was not found | prefab=" + name + " | expectedChild=" + def.MirrorAttachName);
			return;
		}
		GameObject gameObject;
		try
		{
			gameObject = UnityEngine.Object.Instantiate(transform.gameObject);
		}
		catch (Exception arg)
		{
			LogError("Visual", $"Failed to instantiate mirror visual | prefab={name} | exception={arg}");
			return;
		}
		if (gameObject == null)
		{
			LogWarning("Visual", "Instantiate returned null | prefab=" + name);
			return;
		}
		gameObject.name = "WG_WeaponAttachMirror_" + name;
		gameObject.transform.SetParent(visEquipment.m_leftHand, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one;
		gameObject.SetActive(value: true);
		DisableColliders(gameObject);
		EnableEquippedEffects(gameObject);
		SetupEquipmentVisuals(gameObject, 0);
		DirectionalTrailFix.RegisterVisual(gameObject, name);
		orCreateValue.MirrorInstance = gameObject;
		orCreateValue.CurrentRightItemHash = rightItemHash;
		orCreateValue.CurrentPrefabName = name;
		int num = gameObject.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true).Length;
		LogInfo("Visual", $"Mirror visual created | prefab={name} | hash={rightItemHash} | character={GetCharacterName(visEquipment)} | trails={num}");
	}

	private static void ClearMirrorVisual(VisEquipment visEquipment, State state, string reason)
	{
		if (state != null)
		{
			if (state.MirrorInstance != null)
			{
				string name = state.MirrorInstance.name;
				string text = state.CurrentPrefabName ?? "none";
				DirectionalTrailFix.UnregisterVisual(state.MirrorInstance);
				UnityEngine.Object.Destroy(state.MirrorInstance);
				LogInfo("Visual", "Mirror visual destroyed | prefab=" + text + " | instance=" + name + " | reason=" + reason + " | character=" + GetCharacterName(visEquipment));
			}
			state.MirrorInstance = null;
			state.CurrentRightItemHash = 0;
			state.CurrentPrefabName = null;
		}
	}

	private static void RegisterRightHandTrailFix(VisEquipment visEquipment, int rightItemHash)
	{
		if (!(visEquipment == null) && rightItemHash != 0 && !(visEquipment.m_rightItemInstance == null) && !(ObjectDB.instance == null))
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(rightItemHash);
			if (!(itemPrefab == null))
			{
				DirectionalTrailFix.RegisterVisual(visEquipment.m_rightItemInstance, itemPrefab.name);
			}
		}
	}

	private static void DisableColliders(GameObject instance)
	{
		Collider[] componentsInChildren = instance.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (collider != null)
			{
				collider.enabled = false;
			}
		}
		LogInfo("Visual", $"Mirror colliders disabled | instance={instance.name} | count={componentsInChildren.Length}");
	}

	private static void EnableEquippedEffects(GameObject instance)
	{
		Transform transform = instance.transform.Find("equiped");
		if (transform == null)
		{
			LogInfo("Visual", "No equiped child found | instance=" + instance.name);
			return;
		}
		transform.gameObject.SetActive(value: true);
		LogInfo("Visual", "Equipped effects enabled | instance=" + instance.name);
	}

	private static void SetupEquipmentVisuals(GameObject instance, int style)
	{
		MonoBehaviour[] componentsInChildren = instance.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		int num = 0;
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if (monoBehaviour == null)
			{
				continue;
			}
			Type type = monoBehaviour.GetType();
			Type type2 = FindEquipmentVisualInterface(type);
			if (type2 == null)
			{
				continue;
			}
			MethodInfo method = type2.GetMethod("Setup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				LogWarning("Visual", "IEquipmentVisual.Setup was not found | component=" + type.FullName);
				continue;
			}
			try
			{
				method.Invoke(monoBehaviour, new object[1] { style });
				num++;
			}
			catch (Exception arg)
			{
				LogWarning("Visual", $"IEquipmentVisual.Setup failed | component={type.FullName} | exception={arg}");
			}
		}
		if (num > 0)
		{
			LogInfo("Visual", $"Equipment visuals configured | instance={instance.name} | style={style} | count={num}");
		}
	}

	private static Type FindEquipmentVisualInterface(Type componentType)
	{
		Type[] interfaces = componentType.GetInterfaces();
		foreach (Type type in interfaces)
		{
			if (type.Name == "IEquipmentVisual")
			{
				return type;
			}
		}
		return null;
	}

	private static void SetMirrorTrails(VisEquipment visEquipment, bool enabled)
	{
		if (visEquipment == null || !States.TryGetValue(visEquipment, out var value) || value.MirrorInstance == null)
		{
			return;
		}
		MeleeWeaponTrail[] componentsInChildren = value.MirrorInstance.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		foreach (MeleeWeaponTrail meleeWeaponTrail in componentsInChildren)
		{
			if (meleeWeaponTrail != null)
			{
				meleeWeaponTrail.Emit = enabled;
			}
		}
		LogInfo("Trail", string.Format("Mirror trails updated | prefab={0} | enabled={1} | count={2} | character={3}", value.CurrentPrefabName ?? "none", enabled, componentsInChildren.Length, GetCharacterName(visEquipment)));
	}

	private static void RefreshItemStandMirror(ItemStand itemStand, int itemHash, int variant, int quality)
	{
		if (itemStand == null || itemHash == 0 || ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemHash);
		if (itemPrefab == null || !TryGetDef(itemPrefab.name, out var def))
		{
			return;
		}
		Transform transform = itemPrefab.transform.Find("attach");
		Transform transform2 = itemPrefab.transform.Find(def.MirrorAttachName);
		if (transform == null || transform2 == null)
		{
			LogWarning("ItemStand", "Missing attach | prefab=" + itemPrefab.name);
			return;
		}
		GameObject gameObject = AccessTools.FieldRefAccess<ItemStand, GameObject>("m_visualItem")(itemStand);
		if (gameObject == null || gameObject.transform.Find("WG_ItemStandMirror") != null)
		{
			return;
		}
		GameObject attachGameObject = ItemStand.GetAttachGameObject(transform2.gameObject);
		if (attachGameObject == null)
		{
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(attachGameObject, gameObject.transform);
		gameObject2.name = "WG_ItemStandMirror";
		Transform transform3 = ItemStand.GetAttachGameObject(transform.gameObject).transform;
		Transform transform4 = attachGameObject.transform;
		Matrix4x4 matrix4x = transform3.worldToLocalMatrix * transform4.localToWorldMatrix;
		Vector3 localPosition = matrix4x.GetColumn(3);
		Vector3 forward = matrix4x.MultiplyVector(Vector3.forward);
		Vector3 upwards = matrix4x.MultiplyVector(Vector3.up);
		Quaternion localRotation = Quaternion.LookRotation(forward, upwards);
		Vector3 lossyScale = transform3.lossyScale;
		Vector3 lossyScale2 = transform4.lossyScale;
		Vector3 localScale = new Vector3((Mathf.Abs(lossyScale.x) > 1E-05f) ? (lossyScale2.x / lossyScale.x) : 1f, (Mathf.Abs(lossyScale.y) > 1E-05f) ? (lossyScale2.y / lossyScale.y) : 1f, (Mathf.Abs(lossyScale.z) > 1E-05f) ? (lossyScale2.z / lossyScale.z) : 1f);
		gameObject2.transform.localPosition = localPosition;
		gameObject2.transform.localRotation = localRotation;
		gameObject2.transform.localScale = localScale;
		gameObject2.SetActive(value: true);
		DisableColliders(gameObject2);
		MeleeWeaponTrail[] componentsInChildren = gameObject2.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i] != null)
			{
				componentsInChildren[i].enabled = false;
			}
		}
		SetupEquipmentVisuals(gameObject2, variant);
		LogInfo("ItemStand", $"Mirror created | prefab={itemPrefab.name} | quality={quality}");
	}

	private static void RefreshBackMirror(VisEquipment visEquipment, int rightItemHash, int quality)
	{
		if (visEquipment == null || rightItemHash == 0 || ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(rightItemHash);
		if (itemPrefab == null || !TryGetDef(itemPrefab.name, out var def))
		{
			return;
		}
		GameObject gameObject = AccessTools.FieldRefAccess<VisEquipment, GameObject>("m_rightBackItemInstance")(visEquipment);
		if (gameObject == null || gameObject.transform.Find("WG_BackMirror") != null)
		{
			return;
		}
		Transform transform = itemPrefab.transform.Find("attach");
		Transform transform2 = itemPrefab.transform.Find(def.MirrorAttachName);
		if (transform == null || transform2 == null)
		{
			LogWarning("Back", "Missing attach | prefab=" + itemPrefab.name);
			return;
		}
		Transform transform3 = itemPrefab.transform.Find("attach_back");
		Transform transform4 = ((transform3 != null) ? transform3 : transform);
		Transform transform5 = itemPrefab.transform.Find("attach_mirror_back");
		Transform transform6 = ((transform3 != null && transform5 != null) ? transform5 : transform2);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(transform6.gameObject, gameObject.transform);
		if (gameObject2 == null)
		{
			return;
		}
		gameObject2.name = "WG_BackMirror";
		Matrix4x4 matrix4x = transform4.worldToLocalMatrix * transform6.localToWorldMatrix;
		Vector3 localPosition = matrix4x.GetColumn(3);
		Vector3 forward = matrix4x.MultiplyVector(Vector3.forward);
		Vector3 upwards = matrix4x.MultiplyVector(Vector3.up);
		Quaternion localRotation = Quaternion.LookRotation(forward, upwards);
		Vector3 lossyScale = transform4.lossyScale;
		Vector3 lossyScale2 = transform6.lossyScale;
		Vector3 localScale = new Vector3((Mathf.Abs(lossyScale.x) > 1E-05f) ? (lossyScale2.x / lossyScale.x) : 1f, (Mathf.Abs(lossyScale.y) > 1E-05f) ? (lossyScale2.y / lossyScale.y) : 1f, (Mathf.Abs(lossyScale.z) > 1E-05f) ? (lossyScale2.z / lossyScale.z) : 1f);
		gameObject2.transform.localPosition = localPosition;
		gameObject2.transform.localRotation = localRotation;
		gameObject2.transform.localScale = localScale;
		gameObject2.SetActive(value: true);
		DisableColliders(gameObject2);
		MeleeWeaponTrail[] componentsInChildren = gameObject2.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i] != null)
			{
				componentsInChildren[i].Emit = false;
				componentsInChildren[i].enabled = false;
			}
		}
		SetupEquipmentVisuals(gameObject2, 0);
		ParticleIntensityScaler[] componentsInChildren2 = gameObject2.GetComponentsInChildren<ParticleIntensityScaler>(includeInactive: true);
		for (int j = 0; j < componentsInChildren2.Length; j++)
		{
			if (componentsInChildren2[j] != null)
			{
				componentsInChildren2[j].SetQuality(quality);
			}
		}
		LogInfo("Back", $"Mirror created | prefab={itemPrefab.name} | quality={quality} | character={GetCharacterName(visEquipment)}");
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
