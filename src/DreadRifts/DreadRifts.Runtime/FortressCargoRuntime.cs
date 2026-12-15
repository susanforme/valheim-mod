using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class FortressCargoRuntime
{
	[HarmonyPatch(typeof(ZDO), "Deserialize")]
	private static class RefreshChangedShell
	{
		private static void Prefix(ZDO __instance, out long __state)
		{
			__state = ((long)__instance.GetPrefab() << 32) | (uint)__instance.GetInt("dr_cargo_revision");
		}

		private static void Postfix(ZDO __instance, long __state)
		{
			long num = ((long)__instance.GetPrefab() << 32) | (uint)__instance.GetInt("dr_cargo_revision");
			if (__instance.GetInt("dr_cargo_prefab") != 0 && __state != num)
			{
				Changed(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(ZNetView), "HandleRoutedRPC")]
	private static class PackedObjectHasNoInteractions
	{
		private static bool Prefix(ZNetView __instance)
		{
			if (__instance.IsValid())
			{
				return __instance.GetZDO().GetPrefab() != "DreadRifts_PackedFurniture".GetStableHashCode();
			}
			return true;
		}
	}

	internal const string Shell = "DreadRifts_PackedFurniture";
	internal const string FortKey = "dr_cargo_fort";
	internal const string Key = "dr_cargo_key";
	internal const string Original = "dr_cargo_prefab";
	private const string CargoRevision = "dr_cargo_revision";
	private static readonly Queue<ZDO> refresh = new Queue<ZDO>();
	private static readonly HashSet<ZDO> queued = new HashSet<ZDO>();
	private static readonly MethodInfo unload = AccessTools.Method(typeof(ZNetScene), "OnZDODestroyed");
	internal static void Register()
	{
		PrefabManager instance = PrefabManager.Instance;
		GameObject gameObject = instance.CreateClonedPrefab("DreadRifts_PackedFurniture", "piece_chest_wood");
		gameObject.SetActive(value: false);
		Transform[] array = gameObject.transform.Cast<Transform>().ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			Object.DestroyImmediate(array[i].gameObject);
		}
		foreach (Component item in gameObject.GetComponents<Component>().Reverse())
		{
			if ((bool)item && !(item is Transform) && !(item is ZNetView))
			{
				Object.DestroyImmediate(item);
			}
		}
		gameObject.GetComponent<ZNetView>().m_persistent = true;
		instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		gameObject.SetActive(value: true);
	}

	internal static void Reset()
	{
		refresh.Clear();
		queued.Clear();
	}

	internal static void Changed(ZDO zdo)
	{
		if ((bool)ZNetScene.instance)
		{
			ZNetView zNetView = ZNetScene.instance.FindInstance(zdo);
			if ((bool)zNetView)
			{
				MonoBehaviour[] componentsInChildren = zNetView.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
				foreach (MonoBehaviour monoBehaviour in componentsInChildren)
				{
					if ((bool)monoBehaviour && monoBehaviour != zNetView)
					{
						monoBehaviour.enabled = false;
					}
				}
				Collider[] componentsInChildren2 = zNetView.GetComponentsInChildren<Collider>(includeInactive: true);
				for (int i = 0; i < componentsInChildren2.Length; i++)
				{
					componentsInChildren2[i].enabled = false;
				}
				Renderer[] componentsInChildren3 = zNetView.GetComponentsInChildren<Renderer>(includeInactive: true);
				for (int i = 0; i < componentsInChildren3.Length; i++)
				{
					componentsInChildren3[i].enabled = false;
				}
			}
		}
		if (queued.Add(zdo))
		{
			refresh.Enqueue(zdo);
		}
	}

	internal static void Tick()
	{
		if (!ZNetScene.instance)
		{
			Reset();
			return;
		}
		for (int i = 0; i < 24; i++)
		{
			if (refresh.Count <= 0)
			{
				break;
			}
			ZDO zDO = refresh.Dequeue();
			queued.Remove(zDO);
			if ((bool)ZNetScene.instance.FindInstance(zDO))
			{
				unload.Invoke(ZNetScene.instance, new object[1] { zDO });
			}
		}
	}
}
