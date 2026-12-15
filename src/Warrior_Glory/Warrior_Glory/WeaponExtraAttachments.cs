using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

internal static class WeaponExtraAttachments
{
	private sealed class Source
	{
		internal Transform Attach;
		internal string Bone;
	}

	private readonly record struct Slot(int Hash, int Variant, int Quality, bool Held);
	private sealed class Visual
	{
		internal Slot Slot;
		internal readonly List<GameObject> Objects = new List<GameObject>();
		internal readonly List<bool> OriginalEffects = new List<bool>();
	}

	private sealed class State
	{
		internal readonly Slot[] Previous = new Slot[4];
		internal readonly Slot[] Desired = new Slot[4];
		internal readonly Visual[] Current = new Visual[4];
		internal readonly Visual[] Next = new Visual[4];
		internal readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>(StringComparer.Ordinal);
		internal ObjectDB Database;
		internal bool Ready;
	}

	[HarmonyPatch(typeof(ItemStand), "SetVisualItem")]
	private static class ItemStandVisualPatch
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(ItemStand), "GetAttachPrefab", new Type[1] { typeof(GameObject) });
			MethodInfo methodInfo2 = AccessTools.Method(typeof(WeaponExtraAttachments), "GetStandAttachPrefab");
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			int num = 0;
			foreach (CodeInstruction item in list)
			{
				if (item.opcode == OpCodes.Call && object.Equals(item.operand, methodInfo))
				{
					num++;
				}
			}
			if (methodInfo == null || methodInfo2 == null || num != 1)
			{
				Log.LogWarning("ItemStand source selection changed; attach_stand support skipped.");
				return list;
			}
			foreach (CodeInstruction item2 in list)
			{
				if (item2.opcode == OpCodes.Call && object.Equals(item2.operand, methodInfo))
				{
					item2.operand = methodInfo2;
				}
			}
			return list;
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "UpdateEquipmentVisuals")]
	private static class UpdateEquipmentVisualsPatch
	{
		private static void Postfix(VisEquipment __instance, bool ___m_isPlayer, bool ___m_isArmorStand, GameObject ___m_visual, int ___m_currentLeftItemHash, int ___m_currentRightItemHash, int ___m_currentLeftBackItemHash, int ___m_currentRightBackItemHash, int ___m_currentLeftItemVariant, int ___m_currentLeftBackItemVariant, int ___m_currentLeftItemQuality, int ___m_currentRightItemQuality, int ___m_currentLeftBackItemQuality, int ___m_currentRightBackItemQuality)
		{
			if ((!___m_isPlayer | ___m_isArmorStand) || ___m_visual == null || ObjectDB.instance == null)
			{
				return;
			}
			try
			{
				ObjectDB instance = ObjectDB.instance;
				if (cachedDatabase != instance)
				{
					Cache.Clear();
					cachedDatabase = instance;
				}
				State orCreateValue = States.GetOrCreateValue(__instance);
				if (orCreateValue.Database != instance)
				{
					Visual[] current = orCreateValue.Current;
					for (int i = 0; i < current.Length; i++)
					{
						DestroyVisual(current[i]);
					}
					Array.Clear(orCreateValue.Current, 0, 4);
					orCreateValue.Bones.Clear();
					orCreateValue.Database = instance;
					orCreateValue.Ready = false;
				}
				orCreateValue.Desired[0] = new Slot(___m_currentLeftItemHash, ___m_currentLeftItemVariant, ___m_currentLeftItemQuality, Held: true);
				orCreateValue.Desired[1] = new Slot(___m_currentRightItemHash, 0, ___m_currentRightItemQuality, Held: true);
				orCreateValue.Desired[2] = new Slot(___m_currentLeftBackItemHash, ___m_currentLeftBackItemVariant, ___m_currentLeftBackItemQuality, Held: false);
				orCreateValue.Desired[3] = new Slot(___m_currentRightBackItemHash, 0, ___m_currentRightBackItemQuality, Held: false);
				if (!orCreateValue.Ready || !(orCreateValue.Previous[0] == orCreateValue.Desired[0]) || !(orCreateValue.Previous[1] == orCreateValue.Desired[1]) || !(orCreateValue.Previous[2] == orCreateValue.Desired[2]) || !(orCreateValue.Previous[3] == orCreateValue.Desired[3]))
				{
					Reconcile(__instance, ___m_visual, orCreateValue);
				}
			}
			catch (Exception ex)
			{
				Report(ex.ToString());
			}
		}
	}

	private const bool EnableLogs = false;
	private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("WG:WeaponExtraAttachments");
	private static readonly ConditionalWeakTable<VisEquipment, State> States = new ConditionalWeakTable<VisEquipment, State>();
	private static readonly Dictionary<int, Source[]> Cache = new Dictionary<int, Source[]>();
	private static ObjectDB cachedDatabase;
	private static readonly MethodInfo UpdateLod = AccessTools.Method(typeof(VisEquipment), "UpdateLodgroup");
	private static readonly MethodInfo RefreshSnow = AccessTools.Method(typeof(VisEquipment), "RefreshSnowLevel");
	private static void Report(string message)
	{
	}

	private static bool TryGetSources(int hash, out Source[] sources)
	{
		if (Cache.TryGetValue(hash, out sources))
		{
			return true;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(hash);
		if (itemPrefab == null)
		{
			return false;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		string text = ((component == null) ? "" : component.m_itemData.m_shared.m_itemType.ToString());
		if (text != "OneHandedWeapon" && text != "TwoHandedWeapon" && text != "TwoHandedWeaponLeft" && text != "Bow" && text != "Shield")
		{
			Cache[hash] = (sources = Array.Empty<Source>());
			return true;
		}
		List<Source> list = new List<Source>();
		for (int i = 0; i < itemPrefab.transform.childCount; i++)
		{
			Transform child = itemPrefab.transform.GetChild(i);
			string name = child.name;
			if (name.StartsWith("attach_", StringComparison.Ordinal) && name.Length > 7)
			{
				switch (name)
				{
				case "attach_skin":
				case "attach_back":
				case "attach_mirror":
				case "attach_mirror_back":
				case "attach_stand":
					continue;
				}
				list.Add(new Source
				{
					Attach = child,
					Bone = name.Substring(7)
				});
			}
		}
		Cache[hash] = (sources = list.ToArray());
		return true;
	}

	private static void SetupVisual(GameObject instance, int variant, int quality)
	{
		Collider[] componentsInChildren = instance.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		ParticleIntensityScaler[] componentsInChildren2 = instance.GetComponentsInChildren<ParticleIntensityScaler>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].SetQuality(quality);
		}
		MonoBehaviour[] componentsInChildren3 = instance.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren3)
		{
			if (monoBehaviour == null)
			{
				continue;
			}
			Type[] interfaces = monoBehaviour.GetType().GetInterfaces();
			foreach (Type type in interfaces)
			{
				if (!(type.Name != "IEquipmentVisual"))
				{
					type.GetMethod("Setup")?.Invoke(monoBehaviour, new object[1] { variant });
					break;
				}
			}
		}
	}

	private static void SetHeld(Visual visual, bool held)
	{
		for (int i = 0; i < visual.Objects.Count; i++)
		{
			GameObject gameObject = visual.Objects[i];
			if (!(gameObject == null))
			{
				Transform transform = gameObject.transform.Find("equiped");
				if (transform != null)
				{
					transform.gameObject.SetActive(held || visual.OriginalEffects[i]);
				}
			}
		}
	}

	private static void DestroyVisual(Visual visual)
	{
		if (visual == null)
		{
			return;
		}
		foreach (GameObject @object in visual.Objects)
		{
			if (!(@object == null))
			{
				@object.SetActive(value: false);
				UnityEngine.Object.Destroy(@object);
			}
		}
	}

	private static Visual CreateVisual(State state, GameObject root, Slot slot, Source[] sources)
	{
		Visual visual = new Visual
		{
			Slot = slot
		};
		try
		{
			foreach (Source source in sources)
			{
				if (!state.Bones.TryGetValue(source.Bone, out var value) || value == null)
				{
					value = Utils.FindChild(root.transform, source.Bone);
					if (value == null)
					{
						Report($"Missing joint {source.Bone} | hash={slot.Hash}");
						continue;
					}
					state.Bones[source.Bone] = value;
				}
				GameObject gameObject = UnityEngine.Object.Instantiate(source.Attach.gameObject);
				visual.Objects.Add(gameObject);
				gameObject.transform.SetParent(value, worldPositionStays: true);
				Transform transform = gameObject.transform.Find("equiped");
				visual.OriginalEffects.Add(transform != null && transform.gameObject.activeSelf);
				gameObject.name = "WG_Extra_" + source.Attach.name;
				gameObject.transform.localPosition = Vector3.zero;
				gameObject.transform.localRotation = Quaternion.identity;
				gameObject.SetActive(value: true);
				SetupVisual(gameObject, slot.Variant, slot.Quality);
			}
			SetHeld(visual, slot.Held);
			return visual;
		}
		catch
		{
			DestroyVisual(visual);
			throw;
		}
	}

	private static bool SameItem(Slot a, Slot b)
	{
		if (a.Hash == b.Hash && a.Variant == b.Variant)
		{
			return a.Quality == b.Quality;
		}
		return false;
	}

	private static void Reconcile(VisEquipment equipment, GameObject root, State state)
	{
		bool flag = false;
		bool ready = true;
		Array.Clear(state.Next, 0, 4);
		for (int i = 0; i < 4; i++)
		{
			Slot b = state.Desired[i];
			if (b.Hash != 0)
			{
				Visual visual = state.Current[i];
				if (visual != null && SameItem(visual.Slot, b))
				{
					state.Next[i] = visual;
					state.Current[i] = null;
				}
			}
		}
		for (int j = 0; j < 4; j++)
		{
			Slot b2 = state.Desired[j];
			if (b2.Hash == 0 || state.Next[j] != null)
			{
				continue;
			}
			for (int k = 0; k < 4; k++)
			{
				Visual visual2 = state.Current[k];
				if (visual2 != null && SameItem(visual2.Slot, b2))
				{
					state.Next[j] = visual2;
					state.Current[k] = null;
					break;
				}
			}
		}
		for (int l = 0; l < 4; l++)
		{
			if (state.Current[l] != null)
			{
				DestroyVisual(state.Current[l]);
				flag = true;
			}
			state.Current[l] = state.Next[l];
			state.Next[l] = null;
		}
		for (int m = 0; m < 4; m++)
		{
			Slot slot = state.Desired[m];
			if (slot.Hash == 0)
			{
				continue;
			}
			Visual visual3 = state.Current[m];
			Source[] sources;
			if (visual3 != null)
			{
				if (visual3.Slot.Held != slot.Held)
				{
					SetHeld(visual3, slot.Held);
				}
				visual3.Slot = slot;
			}
			else if (!TryGetSources(slot.Hash, out sources))
			{
				ready = false;
			}
			else if (sources.Length != 0)
			{
				try
				{
					state.Current[m] = CreateVisual(state, root, slot, sources);
					flag = true;
				}
				catch (Exception ex)
				{
					Report(ex.ToString());
				}
			}
		}
		Array.Copy(state.Desired, state.Previous, 4);
		state.Ready = ready;
		if (flag)
		{
			UpdateLod?.Invoke(equipment, null);
			RefreshSnow?.Invoke(equipment, null);
		}
	}

	private static GameObject GetStandAttachPrefab(GameObject item)
	{
		if (item != null)
		{
			Transform transform = item.transform.Find("attach_stand");
			if (transform != null)
			{
				Transform transform2 = transform.Find("attachobj");
				if (transform2 != null && transform2.gameObject.activeSelf)
				{
					return transform.gameObject;
				}
				if (transform2 == null && transform.gameObject.activeSelf)
				{
					return transform.gameObject;
				}
				Report("Invalid attach_stand setup | prefab=" + item.name);
			}
		}
		return ItemStand.GetAttachPrefab(item);
	}
}
