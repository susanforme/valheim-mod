using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace Vapok.Common.Managers;

public class ItemInfo : IEnumerable<CustomItemData>, IEnumerable
{
	public static HashSet<Type> ForceLoadTypes;

	private static Dictionary<Type, HashSet<Type>> typeInheritorsCache;

	private static HashSet<string> knownTypes;

	private Dictionary<string, CustomItemData> data = new Dictionary<string, CustomItemData>();

	private WeakReference<ItemInfo>? selfReference;

	internal HashSet<string> isCloned = new HashSet<string>();

	private static ItemDrop.ItemData? checkingForStackableItemData;

	private static Dictionary<string, string>? newValuesOnStackable;

	[ThreadStatic]
	private static bool _isCheckingStackable;

	private static ItemDrop.ItemData? currentlyUpgradingItem;

	private const string AppDomainHookKey = "Vapok.Common.ItemDataManager.Hooked";

	internal const string modGuid = AllInOne.SaveKeys.BagPrefix;

	public string Mod => modGuid;

	public ItemDrop.ItemData ItemData { get; private set; }

	public string? this[string key]
	{
		get
		{
			return Get<StringItemData>(key)?.Value;
		}
		set
		{
			GetOrCreate<StringItemData>(key).Value = value ?? "";
		}
	}

	internal static void addTypeToInheritorsCache(Type type, string typeKey)
	{
		if (!knownTypes.Contains(typeKey))
		{
			knownTypes.Add(typeKey);
			Type type2 = type;
			while (type2 != null)
			{
				AddInterfaces(type2);
				type2 = type2.BaseType;
			}
		}
		void AddInterfaces(Type baseType)
		{
			if (!typeInheritorsCache.TryGetValue(baseType, out HashSet<Type> value))
			{
				HashSet<Type> hashSet = (typeInheritorsCache[baseType] = new HashSet<Type>());
				value = hashSet;
			}
			value.Add(type);
			Type[] interfaces = baseType.GetInterfaces();
			for (int i = 0; i < interfaces.Length; i++)
			{
				AddInterfaces(interfaces[i]);
			}
		}
	}

	internal static string classKey(Type type, string key)
	{
		string text = type.FullName + ((type.Assembly != Assembly.GetExecutingAssembly()) ? ("," + type.Assembly.GetName().Name) : "");
		addTypeToInheritorsCache(type, text);
		return text + ((key == "") ? "" : ("#" + key));
	}

	internal static string dataKey(string key)
	{
		return modGuid + "#" + key;
	}

	internal ItemInfo(ItemDrop.ItemData itemData)
	{
		ItemData = itemData;
		if (ItemData == null || ItemData.m_customData == null)
		{
			return;
		}
		string text = dataKey("");
		foreach (string item in ItemData.m_customData.Keys.ToList())
		{
			if (!item.StartsWith(text))
			{
				continue;
			}
			string[] array = item.Substring(text.Length).Split(new char[1] { '#' }, 2);
			if (!knownTypes.Contains(array[0]))
			{
				Type type = Type.GetType(array[0]);
				if ((object)type != null && typeof(CustomItemData).IsAssignableFrom(type))
				{
					addTypeToInheritorsCache(type, array[0]);
				}
			}
		}
	}

	public T GetOrCreate<T>(string key = "") where T : CustomItemData, new()
	{
		return Add<T>(key) ?? Get<T>(key);
	}

	public T? Add<T>(string key = "") where T : CustomItemData, new()
	{
		if (ItemData == null || ItemData.m_customData == null)
		{
			return null;
		}
		string key2 = classKey(typeof(T), key);
		string key3 = dataKey(key2);
		if (ItemData.m_customData.ContainsKey(key3) || data.ContainsKey(key2))
		{
			return null;
		}
		ItemData.m_customData[key3] = "";
		T val = new T
		{
			info = (selfReference ?? (selfReference = new WeakReference<ItemInfo>(this))),
			Key = key
		};
		data[key2] = val;
		val.Value = "";
		val.FirstLoad();
		return val;
	}

	public T? Get<T>(string key = "") where T : class
	{
		if (!typeInheritorsCache.TryGetValue(typeof(T), out HashSet<Type> value))
		{
			if (!typeof(CustomItemData).IsAssignableFrom(typeof(T)) || typeof(T) == typeof(CustomItemData))
			{
				throw new Exception("Trying to get value from ItemDataManager for class not inheriting from ItemData");
			}
			return null;
		}
		if (ItemData == null || ItemData.m_customData == null)
		{
			return null;
		}
		foreach (Type item in value)
		{
			string key2 = classKey(item, key);
			if (data.TryGetValue(key2, out CustomItemData value2))
			{
				return (T)(object)value2;
			}
			string key3 = dataKey(key2);
			if (ItemData.m_customData.ContainsKey(key3) || data.ContainsKey(key2))
			{
				return (T)(object)constructDataObj(key2);
			}
		}
		return null;
	}

	public Dictionary<string, T> GetAll<T>() where T : CustomItemData
	{
		LoadAll();
		return data.Values.Where((CustomItemData o) => o is T).ToDictionary((CustomItemData o) => o.Key, (CustomItemData o) => (T)o);
	}

	public bool Remove(string key = "")
	{
		return Remove<StringItemData>(key);
	}

	public bool Remove<T>(string key = "") where T : CustomItemData
	{
		if (ItemData == null || ItemData.m_customData == null)
		{
			return false;
		}
		string key2 = classKey(typeof(T), key);
		string key3 = dataKey(key2);
		if (ItemData.m_customData.Remove(key3))
		{
			if (data.TryGetValue(key2, out CustomItemData value))
			{
				value.Unload();
				data.Remove(key2);
			}
			return true;
		}
		return false;
	}

	public bool Remove<T>(T itemData) where T : CustomItemData
	{
		return Remove<T>(itemData.Key);
	}

	private CustomItemData? constructDataObj(string key)
	{
		string[] array = key.Split(new char[1] { '#' }, 2);
		Type type = Type.GetType(array[0]);
		if ((object)type == null || !typeof(CustomItemData).IsAssignableFrom(type))
		{
			return null;
		}
		CustomItemData customItemData = (CustomItemData)Activator.CreateInstance(type);
		data[key] = customItemData;
		customItemData.info = selfReference ?? new WeakReference<ItemInfo>(this);
		customItemData.Key = ((array.Length > 1) ? array[1] : "");
		customItemData.Load();
		return customItemData;
	}

	public void Save()
	{
		foreach (CustomItemData value in data.Values)
		{
			value.Save();
		}
	}

	public void LoadAll()
	{
		if (ItemData == null || ItemData.m_customData == null)
		{
			return;
		}
		string text = dataKey("");
		foreach (string item in ItemData.m_customData.Keys.ToList())
		{
			if (item.StartsWith(text))
			{
				string key = item.Substring(text.Length);
				if (!data.ContainsKey(key))
				{
					constructDataObj(key);
				}
			}
		}
	}

	public IEnumerator<CustomItemData> GetEnumerator()
	{
		LoadAll();
		return data.Values.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	private static void SavePrefix(ItemDrop.ItemData __instance)
	{
		if (__instance != null)
		{
			SaveItem(__instance);
		}
	}

	private static void SaveInventoryPrefix(Inventory __instance)
	{
		if (__instance?.m_inventory == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData item in __instance.m_inventory)
		{
			if (item != null)
			{
				try
				{
					SaveItem(item);
				}
				catch (Exception ex)
				{
					LogManager.Log.Warning("[CustomDataManager] Failed to save item data for " + (item.m_shared?.m_name ?? "item") + ": " + ex.Message);
				}
			}
		}
	}

	private static void SaveItem(ItemDrop.ItemData? item)
	{
		if (item == null)
		{
			return;
		}
		try
		{
			if (ItemExtensions.itemInfo.TryGetValue(item, out ItemInfo value))
			{
				value.Save();
			}
		}
		catch (Exception ex)
		{
			LogManager.Log.Warning("[CustomDataManager] Error saving ItemInfo for " + (item.m_shared?.m_name ?? "item") + ": " + ex.Message);
		}
	}

	public Dictionary<string, string>? IsStackableWithOtherInfo(ItemInfo? info)
	{
		LoadAll();
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		if (info != null)
		{
			info.LoadAll();
			foreach (string item in new HashSet<string>(info.data.Keys.Intersect(data.Keys)))
			{
				string text = data[item].TryStack(info.data[item]);
				if (text == null)
				{
					return null;
				}
				dictionary[item] = text;
			}
			foreach (KeyValuePair<string, CustomItemData> datum in info.data)
			{
				if (!dictionary.ContainsKey(datum.Key))
				{
					string text2 = info.data[datum.Key].TryStack(null);
					if (text2 == null)
					{
						return null;
					}
					dictionary[datum.Key] = text2;
				}
			}
		}
		foreach (KeyValuePair<string, CustomItemData> datum2 in data)
		{
			if (!dictionary.ContainsKey(datum2.Key))
			{
				string text3 = data[datum2.Key].TryStack(null);
				if (text3 == null)
				{
					return null;
				}
				dictionary[datum2.Key] = text3;
			}
		}
		return dictionary.ToDictionary((KeyValuePair<string, string> kv) => dataKey(kv.Key), (KeyValuePair<string, string> kv) => kv.Value);
	}

	private static void RegisterForceLoadedTypesAddItem(ItemDrop.ItemData? __result)
	{
		if (__result != null)
		{
			RegisterForceLoadedTypes(__result);
		}
	}

	private static void RegisterForceLoadedTypes(ItemDrop.ItemData? itemData)
	{
		if (itemData == null || itemData.m_customData == null || ForceLoadTypes.Count == 0)
		{
			return;
		}
		foreach (Type forceLoadType in ForceLoadTypes)
		{
			string key = classKey(forceLoadType, "");
			string key2 = dataKey(key);
			if (itemData.m_customData.ContainsKey(key2))
			{
				itemData.Data().constructDataObj(key);
			}
		}
	}

	private static void ItemDropAwake(ItemDrop __instance)
	{
		if (__instance == null || __instance.m_itemData == null)
		{
			return;
		}
		GameObject dropPrefab = __instance.m_itemData.m_dropPrefab;
		if (!(dropPrefab != null))
		{
			return;
		}
		ItemDrop component = dropPrefab.GetComponent<ItemDrop>();
		if (component != null && component.m_itemData != null && ItemExtensions.itemInfo.TryGetValue(component.m_itemData, out ItemInfo value))
		{
			__instance.m_itemData.Data().isCloned = new HashSet<string>(value.data.Values.Select((CustomItemData i) => i.CustomDataKey));
		}
	}

	private static void ItemDropAwakeDelayed(ItemDrop __instance)
	{
		if (__instance != null && __instance.m_itemData != null && !ZNetView.m_forceDisableInit)
		{
			RegisterForceLoadedTypes(__instance.m_itemData);
		}
	}

	private static void ItemDataClonePrefix(ItemDrop.ItemData __instance, ItemDrop.ItemData __result)
	{
		if (__instance != null)
		{
			SaveItem(__instance);
		}
	}

	private static void ItemDataClonePostfix(ItemDrop.ItemData __instance, ItemDrop.ItemData __result)
	{
		if (__instance != null && __result != null && ItemExtensions.itemInfo.TryGetValue(__instance, out ItemInfo value))
		{
			__result.Data().isCloned = new HashSet<string>(value.data.Values.Select((CustomItemData i) => i.CustomDataKey));
		}
	}

	private static void ItemDataClonePostfixDelayed(ItemDrop.ItemData __result)
	{
		if (__result != null)
		{
			RegisterForceLoadedTypes(__result);
		}
	}

	private static void RegisterForceLoadedTypesOnPlayerLoaded(Player __instance)
	{
		if (__instance == null || __instance.m_foods == null || ObjectDB.instance == null)
		{
			return;
		}
		foreach (Player.Food food in __instance.m_foods)
		{
			if (food == null || food.m_item == null)
			{
				continue;
			}
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(food.m_name);
			if (itemPrefab != null)
			{
				ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
				if (component != null && component.m_itemData == food.m_item)
				{
					food.m_item = food.m_item.Clone();
					food.m_item.m_dropPrefab = itemPrefab;
				}
			}
			RegisterForceLoadedTypes(food.m_item);
		}
	}

	private static void SaveCheckingForStackableItemData(ItemDrop.ItemData item)
	{
		checkingForStackableItemData = item;
	}

	private static void ResetCheckingForStackableItemData()
	{
		checkingForStackableItemData = null;
	}

	private static IEnumerable<CodeInstruction> CheckStackableInFindFreeStackMethods(IEnumerable<CodeInstruction> instructionsEnumerable)
	{
		CodeInstruction[] instructions = instructionsEnumerable.ToArray();
		Label target = (Label)instructions.First((CodeInstruction codeInstruction) => codeInstruction.opcode == OpCodes.Br || codeInstruction.opcode == OpCodes.Br_S).operand;
		CodeInstruction targetedInstr = instructions.First((CodeInstruction codeInstruction) => codeInstruction.labels.Contains(target));
		CodeInstruction lastBranch = ((IEnumerable<CodeInstruction>)instructions).Reverse().First((CodeInstruction code) => code.Branches(out var label) && targetedInstr.labels.Contains(label.Value));
		CodeInstruction loadingInstruction = null;
		int i = 0;
		while (i < instructions.Length)
		{
			yield return instructions[i];
			if (loadingInstruction == null && instructions[i].opcode == OpCodes.Call && ((MethodInfo)instructions[i].operand).Name == "get_Current")
			{
				loadingInstruction = instructions[i + 1].Clone();
				loadingInstruction.opcode = new Dictionary<OpCode, OpCode>
				{
					{
						OpCodes.Stloc_0,
						OpCodes.Ldloc_0
					},
					{
						OpCodes.Stloc_1,
						OpCodes.Ldloc_1
					},
					{
						OpCodes.Stloc_2,
						OpCodes.Ldloc_2
					},
					{
						OpCodes.Stloc_3,
						OpCodes.Ldloc_3
					},
					{
						OpCodes.Stloc_S,
						OpCodes.Ldloc_S
					}
				}[loadingInstruction.opcode];
			}
			if (instructions[i] == lastBranch)
			{
				yield return loadingInstruction;
				yield return new CodeInstruction(OpCodes.Ldsfld, AccessTools.DeclaredField(typeof(ItemInfo), "checkingForStackableItemData"));
				yield return new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ItemInfo), "CheckItemDataIsStackableFindFree"));
				yield return new CodeInstruction(OpCodes.Brfalse, target);
			}
			int num = i + 1;
			i = num;
		}
	}

	private static bool CheckItemDataIsStackableFindFree(ItemDrop.ItemData item, ItemDrop.ItemData? target)
	{
		if (target == null)
		{
			return true;
		}
		Dictionary<string, string> dictionary = IsStackable(item, target);
		if (dictionary != null)
		{
			newValuesOnStackable = dictionary;
			return true;
		}
		return false;
	}

	private static void ResetNewValuesOnStackable()
	{
		newValuesOnStackable = null;
	}

	private static void ApplyNewValuesOnStackable(ItemDrop.ItemData? __result)
	{
		if (__result == null || newValuesOnStackable == null)
		{
			return;
		}
		foreach (KeyValuePair<string, string> item in newValuesOnStackable)
		{
			__result.m_customData[item.Key] = item.Value;
		}
	}

	private static Dictionary<string, string>? IsStackable(ItemDrop.ItemData a, ItemDrop.ItemData b)
	{
		ItemInfo itemInfo = a.Data();
		if (itemInfo != null)
		{
			return itemInfo.IsStackableWithOtherInfo(b.Data());
		}
		ItemInfo itemInfo2 = b.Data();
		if (itemInfo2 != null)
		{
			return itemInfo2.IsStackableWithOtherInfo(null);
		}
		return new Dictionary<string, string>();
	}

	private static bool CheckItemDataStackableAddItem(Inventory __instance, ItemDrop.ItemData item, int x, int y, ref Dictionary<string, string>? __state, ref bool __result)
	{
		if (__instance == null || item == null || _isCheckingStackable)
		{
			return true;
		}
		_isCheckingStackable = true;
		try
		{
			ItemDrop.ItemData itemAt = __instance.GetItemAt(x, y);
			if (itemAt != null)
			{
				Dictionary<string, string> dictionary = IsStackable(item, itemAt);
				if (dictionary == null)
				{
					__result = false;
					return false;
				}
				__state = dictionary;
			}
			return true;
		}
		finally
		{
			_isCheckingStackable = false;
		}
	}

	private static void ApplyCustomItemDataStackableAddItem(Inventory __instance, int x, int y, Dictionary<string, string>? __state, bool __result)
	{
		if (!__result || __state == null || __instance == null)
		{
			return;
		}
		ItemDrop.ItemData itemAt = __instance.GetItemAt(x, y);
		if (itemAt == null || itemAt.m_customData == null)
		{
			return;
		}
		foreach (KeyValuePair<string, string> item in __state)
		{
			itemAt.m_customData[item.Key] = item.Value;
		}
	}

	private static void ApplyCustomItemDataStackableAutoStack(ItemDrop item, Dictionary<string, string> customData)
	{
		item.m_itemData.m_customData = customData;
	}

	private static Dictionary<string, string>? IsStackableItemDrop(ItemDrop drop, ItemDrop.ItemData item)
	{
		return IsStackable(drop.m_itemData, item);
	}

	private static IEnumerable<CodeInstruction> HandleAutostackableItems(IEnumerable<CodeInstruction> instructionList, ILGenerator ilg)
	{
		List<CodeInstruction> list = instructionList.ToList();
		FieldInfo field = AccessTools.DeclaredField(typeof(ItemDrop.ItemData), "m_stack");
		FieldInfo field2 = AccessTools.DeclaredField(typeof(ItemDrop), "m_itemData");
		for (int i = 0; i < list.Count; i++)
		{
			if (!list[i].StoresField(field))
			{
				continue;
			}
			for (int num = i; num > 0; num--)
			{
				if (list[num].Branches(out var label))
				{
					for (int num2 = num; num2 > 0; num2--)
					{
						if (list[num2].LoadsField(field2))
						{
							LocalBuilder localBuilder = ilg.DeclareLocal(typeof(Dictionary<string, string>));
							LocalBuilder localBuilder2 = ilg.DeclareLocal(typeof(ItemDrop.ItemData));
							list.Insert(i + 1, new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ItemInfo), "ApplyCustomItemDataStackableAutoStack")));
							list.Insert(i + 1, new CodeInstruction(OpCodes.Ldloc, localBuilder.LocalIndex));
							list.Insert(i + 1, new CodeInstruction(OpCodes.Ldarg_0));
							list.Insert(num + 1, new CodeInstruction(OpCodes.Brfalse, label));
							list.Insert(num + 1, new CodeInstruction(OpCodes.Stloc, localBuilder.LocalIndex));
							list.Insert(num + 1, new CodeInstruction(OpCodes.Dup, localBuilder.LocalIndex));
							list.Insert(num + 1, new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ItemInfo), "IsStackableItemDrop")));
							list.Insert(num + 1, new CodeInstruction(OpCodes.Ldloc, localBuilder2.LocalIndex));
							list.Insert(num + 1, new CodeInstruction(OpCodes.Ldarg_0));
							list.Insert(num2 + 1, new CodeInstruction(OpCodes.Stloc, localBuilder2.LocalIndex));
							list.Insert(num2 + 1, new CodeInstruction(OpCodes.Dup));
							return list;
						}
					}
				}
			}
		}
		throw new Exception("Found no stack store in a branch");
	}

	private static IEnumerable<CodeInstruction> TransferCustomItemDataOnUpgrade(IEnumerable<CodeInstruction> instructions, ILGenerator ilg)
	{
		MethodInfo itemDeleter = AccessTools.DeclaredMethod(typeof(Inventory), "RemoveItem", new Type[1] { typeof(ItemDrop.ItemData) });
		foreach (CodeInstruction instruction in instructions)
		{
			if (instruction.opcode == OpCodes.Callvirt && instruction.OperandIs(itemDeleter))
			{
				yield return new CodeInstruction(OpCodes.Dup);
				yield return new CodeInstruction(OpCodes.Stsfld, AccessTools.DeclaredField(typeof(ItemInfo), "currentlyUpgradingItem"));
			}
			yield return instruction;
		}
	}

	private static void ResetCurrentlyUpgradingItem()
	{
		currentlyUpgradingItem = null;
	}

	private static void CopyCustomDataFromUpgradedItem(ItemDrop item)
	{
		if (item == null || item.m_itemData == null)
		{
			return;
		}
		if (currentlyUpgradingItem != null)
		{
			item.m_itemData.m_customData = currentlyUpgradingItem.m_customData;
			if (ItemExtensions.itemInfo.TryGetValue(item.m_itemData, out ItemInfo value))
			{
				value.ItemData = item.m_itemData;
				ItemExtensions.itemInfo.Remove(currentlyUpgradingItem);
				ItemExtensions.itemInfo.Add(item.m_itemData, value);
				foreach (CustomItemData value2 in value.data.Values)
				{
					value2.Upgraded();
				}
			}
			currentlyUpgradingItem = null;
			return;
		}
		GameObject dropPrefab = item.m_itemData.m_dropPrefab;
		if ((object)dropPrefab == null || (item.m_itemData.m_customData != null && item.m_itemData.m_customData.Count != 0))
		{
			return;
		}
		ZNetView component = item.GetComponent<ZNetView>();
		ZDO zDO = (((bool)component && component.IsValid()) ? component.GetZDO() : null);
		if (zDO == null)
		{
			return;
		}
		if (!ZDOExtraData.s_ints.ContainsKey(zDO.m_uid))
		{
			LogManager.Log.Debug($"s_ints does not contain m_uid [{zDO.m_uid}] Adding.");
			ZDOExtraData.s_ints.Add(zDO.m_uid, new BinarySearchDictionary<int, int>());
		}
		if (ZDOExtraData.s_ints[zDO.m_uid].ContainsKey("dataCount".GetStableHashCode()))
		{
			return;
		}
		ItemDrop component2 = dropPrefab.GetComponent<ItemDrop>();
		if (!(component2 != null) || component2.m_itemData == null || component2.m_itemData.m_customData == null)
		{
			return;
		}
		item.m_itemData.m_customData = new Dictionary<string, string>(component2.m_itemData.m_customData);
		int num = 0;
		zDO.Set("dataCount", item.m_itemData.m_customData.Count);
		foreach (KeyValuePair<string, string> customDatum in item.m_itemData.m_customData)
		{
			zDO.Set($"data_{num}", customDatum.Key);
			zDO.Set($"data__{num++}", customDatum.Value);
		}
	}

	private static IEnumerable<CodeInstruction> ImportCustomDataOnUpgrade(IEnumerable<CodeInstruction> instructionList)
	{
		List<CodeInstruction> list = instructionList.ToList();
		foreach (CodeInstruction instruction in list)
		{
			yield return instruction;
			if (instruction.opcode == OpCodes.Stfld && instruction.OperandIs(AccessTools.DeclaredField(typeof(ItemDrop.ItemData), "m_dropPrefab")))
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ItemInfo), "CopyCustomDataFromUpgradedItem"));
			}
		}
	}

	private static void SafePatch(Harmony harmony, MethodBase? original, HarmonyMethod? prefix = null, HarmonyMethod? postfix = null, HarmonyMethod? transpiler = null, HarmonyMethod? finalizer = null, HarmonyMethod? ilmanipulator = null)
	{
		if (original == null)
		{
			return;
		}
		if ((prefix != null && prefix.method == null) || (postfix != null && postfix.method == null) || (transpiler != null && transpiler.method == null) || (finalizer != null && finalizer.method == null))
		{
			LogManager.Log.Warning("[CustomDataManager] Skipping patch for " + original.DeclaringType?.Name + "." + original.Name + ": one or more patch methods could not be resolved.");
			return;
		}
		if (transpiler != null)
		{
			Patches patchInfo = Harmony.GetPatchInfo(original);
			if (patchInfo != null && patchInfo.Transpilers.Any((Patch p) => p.owner == harmony.Id || p.owner == "org.bepinex.helpers.ItemDataManager"))
			{
				transpiler = null;
			}
		}
		if (prefix == null && postfix == null && transpiler == null && finalizer == null && ilmanipulator == null)
		{
			return;
		}
		try
		{
			harmony.Patch(original, prefix, postfix, transpiler, finalizer, ilmanipulator);
		}
		catch (Exception ex)
		{
			LogManager.Log.Warning("[CustomDataManager] Failed to patch " + original.DeclaringType?.Name + "." + original.Name + ": " + ex.Message);
		}
	}

	static ItemInfo()
	{
		ForceLoadTypes = new HashSet<Type>();
		typeInheritorsCache = new Dictionary<Type, HashSet<Type>>();
		knownTypes = new HashSet<string>();
		if (AppDomain.CurrentDomain.GetData("Vapok.Common.ItemDataManager.Hooked") != null)
		{
			return;
		}
		AppDomain.CurrentDomain.SetData("Vapok.Common.ItemDataManager.Hooked", true);
		try
		{
			Harmony harmony = new Harmony("vapok.common.ItemDataManager");
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Inventory), "Save"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "SaveInventoryPrefix"), 800));
			Type[] array = new Type[2]
			{
				typeof(ItemDrop),
				typeof(ItemDrop.ItemData)
			};
			for (int i = 0; i < array.Length; i++)
			{
				foreach (MethodInfo item in from m in array[i].GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
					where m.Name == "SaveToZDO"
					select m)
				{
					SafePatch(harmony, item, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "SavePrefix"), 800));
				}
			}
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Inventory), "AddItem", new Type[5]
			{
				typeof(ItemDrop.ItemData),
				typeof(int),
				typeof(int),
				typeof(int),
				typeof(bool)
			}), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "CheckItemDataStackableAddItem")), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ApplyCustomItemDataStackableAddItem")));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Inventory), "CanAddItem", new Type[2]
			{
				typeof(ItemDrop.ItemData),
				typeof(int)
			}), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "SaveCheckingForStackableItemData")), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ResetCheckingForStackableItemData")));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Inventory), "AddItem", new Type[1] { typeof(ItemDrop.ItemData) }), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "SaveCheckingForStackableItemData")), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ResetCheckingForStackableItemData")));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Inventory), "FindFreeStackSpace"), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "CheckStackableInFindFreeStackMethods")));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Inventory), "FindFreeStackItem"), transpiler: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "CheckStackableInFindFreeStackMethods")), prefix: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ResetNewValuesOnStackable")), postfix: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ApplyNewValuesOnStackable")));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(ItemDrop), "AutoStackItems"), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "HandleAutostackableItems")));
			if (!GUIManager.IsHeadless())
			{
				SafePatch(harmony, AccessTools.DeclaredMethod(typeof(InventoryGui), "DoCrafting"), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "TransferCustomItemDataOnUpgrade")), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ResetCurrentlyUpgradingItem")));
			}
			array = new Type[2]
			{
				typeof(ItemDrop),
				typeof(ItemDrop.ItemData)
			};
			for (int i = 0; i < array.Length; i++)
			{
				foreach (MethodInfo item2 in from m in array[i].GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
					where m.Name == "LoadFromZDO"
					select m)
				{
					SafePatch(harmony, item2, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "RegisterForceLoadedTypes")));
				}
			}
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(Player), "Load"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "RegisterForceLoadedTypesOnPlayerLoaded"), 700));
			foreach (MethodInfo item3 in from m in typeof(Inventory).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				where m.Name == "AddItem" && m.ReturnType == typeof(ItemDrop.ItemData)
				select m)
			{
				SafePatch(harmony, item3, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "RegisterForceLoadedTypesAddItem"), 800));
			}
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(ItemDrop), "Awake"), null, transpiler: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ImportCustomDataOnUpgrade"), 800), postfix: new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ItemDropAwake"), 800));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(ItemDrop), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ItemDropAwakeDelayed"), 799));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(ItemDrop.ItemData), "Clone"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ItemDataClonePrefix")), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ItemDataClonePostfix"), 500));
			SafePatch(harmony, AccessTools.DeclaredMethod(typeof(ItemDrop.ItemData), "Clone"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ItemInfo), "ItemDataClonePostfixDelayed"), 499));
		}
		catch (Exception ex)
		{
			LogManager.Log.Error("[CustomDataManager] Failed to initialize ItemInfo patches: " + ex.Message);
		}
	}
}
