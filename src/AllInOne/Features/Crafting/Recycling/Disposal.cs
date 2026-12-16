// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Reclaim;

[HarmonyPatch(typeof(InventoryGui), "UpdateItemDrag")]
internal static class UpdateItemDragPatch
{
	[HarmonyPostfix]
	private static void AllInOne_RecycleDrag(InventoryGui __instance, ItemDrop.ItemData ___m_dragItem, Inventory ___m_dragInventory, int ___m_dragAmount)
	{
		if (ReclaimModule.InventoryActive && ReclaimModule.hotKey.Value.IsDown() && !Storage.TrashModule.ClaimsDiscardKey() &&
			___m_dragItem != null && ___m_dragInventory != null && ___m_dragInventory.ContainsItem(___m_dragItem))
		{
			if (MultiUser.ChestModule.Remote(___m_dragInventory, out _))
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("Disposal.Move_items_from_the_shared_chest_to"));
				return;
			}
			ReclaimModule.AuthorizeDiscard(() =>
			{
				if (__instance == null || __instance.m_dragItem != ___m_dragItem ||
					__instance.m_dragAmount != ___m_dragAmount || __instance.m_dragInventory != ___m_dragInventory) return;
				Disposal.InventoryRecycleItem(___m_dragItem, ___m_dragAmount, ___m_dragInventory);
				__instance.SetupDragItem(null, null, 0);
				__instance.UpdateCraftingPanel(false);
			});
		}
	}
}

internal class ObjectDumper
{
	private readonly List<int> _hashListOfFoundElements;

	private readonly int _indentSize;

	private readonly StringBuilder _stringBuilder;

	private int _level;

	private ObjectDumper(int indentSize)
	{
		_indentSize = indentSize;
		_stringBuilder = new StringBuilder();
		_hashListOfFoundElements = new List<int>();
	}

	public static string Dump(object element, int indentSize = 2)
	{
		return new ObjectDumper(indentSize).DumpElement(element);
	}

	private string GetTypeName(Type type)
	{
		if (!IsAnonymousType(type))
		{
			return type.Name;
		}
		return "AnonymousType";
	}

	private string DumpElement(object element)
	{
		if ((element == null || element is ValueType || element is string) ? true : false)
		{
			Write(FormatValue(element));
		}
		else
		{
			Type type = element.GetType();
			if (!typeof(IEnumerable).IsAssignableFrom(type))
			{
				Write("{{{0}}}", GetTypeName(type));
				_hashListOfFoundElements.Add(element.GetHashCode());
				_level++;
			}
			if (element is IEnumerable enumerable)
			{
				foreach (object item in enumerable)
				{
					if (item is IEnumerable enumerable2 && !(enumerable2 is string))
					{
						_level++;
						DumpElement(item);
						_level--;
					}
					else if (!AlreadyTouched(item))
					{
						DumpElement(item);
					}
					else
					{
						Write("{{{0}}} <-- bidirectional reference found", GetTypeName(item.GetType()));
					}
				}
			}
			else
			{
				MemberInfo[] members = element.GetType().GetMembers(BindingFlags.Instance | BindingFlags.Public);
				foreach (MemberInfo memberInfo in members)
				{
					FieldInfo fieldInfo = memberInfo as FieldInfo;
					PropertyInfo propertyInfo = memberInfo as PropertyInfo;
					if (fieldInfo == null && propertyInfo == null)
					{
						continue;
					}
					Type type2 = ((fieldInfo != null) ? fieldInfo.FieldType : propertyInfo.PropertyType);
					object obj = ((fieldInfo != null) ? fieldInfo.GetValue(element) : propertyInfo.GetValue(element, null));
					if (type2.IsValueType || type2 == typeof(string))
					{
						Write("{0}: {1}", memberInfo.Name, FormatValue(obj));
						continue;
					}
					bool flag = typeof(IEnumerable).IsAssignableFrom(type2);
					Write("{0}: {1}", memberInfo.Name, flag ? "..." : "{ }");
					bool num = !flag && AlreadyTouched(obj);
					_level++;
					if (!num)
					{
						DumpElement(obj);
					}
					else
					{
						Write("{{{0}}} <-- bidirectional reference found", GetTypeName(obj.GetType()));
					}
					_level--;
				}
			}
			if (!typeof(IEnumerable).IsAssignableFrom(type))
			{
				_level--;
			}
		}
		return _stringBuilder.ToString();
	}

	private bool AlreadyTouched(object value)
	{
		if (value == null)
		{
			return false;
		}
		int hashCode = value.GetHashCode();
		for (int i = 0; i < _hashListOfFoundElements.Count; i++)
		{
			if (_hashListOfFoundElements[i] == hashCode)
			{
				return true;
			}
		}
		return false;
	}

	private void Write(string value, params object[] args)
	{
		string text = new string(' ', _level * _indentSize);
		if (args != null)
		{
			value = string.Format(value, args);
		}
		_stringBuilder.AppendLine(text + value);
	}

	private string FormatValue(object o)
	{
		if (o != null)
		{
			if (!(o is DateTime dateTime))
			{
				if (!(o is string))
				{
					if (o is char)
					{
						if ((char)o == '\0')
						{
							return string.Empty;
						}
					}
					else if (!(o is ValueType))
					{
						if (o is IEnumerable)
						{
							return "...";
						}
						return "{ }";
					}
					return o.ToString();
				}
				return $"\"{o}\"";
			}
			return dateTime.ToShortDateString();
		}
		return "null";
	}

	private static bool IsAnonymousType(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		if (Attribute.IsDefined(type, typeof(CompilerGeneratedAttribute), inherit: false) && type.IsGenericType && type.Name.Contains("AnonymousType") && (type.Name.StartsWith("<>") || type.Name.StartsWith("VB$")))
		{
			return type.Attributes.HasFlag(TypeAttributes.NotPublic);
		}
		return false;
	}
}

internal static class Disposal
{
	public static Texture2D LoadTextureFromResources(string name)
	{
		using var stream = typeof(ReclaimModule).Assembly.GetManifestResourceStream(ReclaimModule.Resources + name);
		var texture = new Texture2D(2, 2);
		if (stream != null)
		{
			using var reader = new BinaryReader(stream);
			UiImages.LoadImage(texture, reader.ReadBytes((int)stream.Length));
		}
		return texture;
	}

	public static GameObject FindItemPrefab(ItemDrop.ItemData rItemData)
	{
		if (ObjectDB.instance.TryGetItemPrefab(rItemData.m_shared, out var prefab) && prefab != null)
		{
			return prefab;
		}
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if (!(item == null))
			{
				ItemDrop component = item.GetComponent<ItemDrop>();
				if (!(component == null) && component.m_itemData?.m_shared != null && component.m_itemData.m_shared.m_name == rItemData.m_shared.m_name)
				{
					return item;
				}
			}
		}
		return null;
	}

	public static IEnumerable<int> SpentQualityLevels(Piece.Requirement req, ItemDrop.ItemData item)
	{
		int maxQuality = item.m_shared.m_maxQuality;
		if (!req.m_upgraderResource)
		{
			return Enumerable.Range(1, Math.Max(0, Math.Min(item.m_quality, maxQuality)));
		}
		return Enumerable.Range(maxQuality + 1, Math.Max(0, item.m_quality - maxQuality));
	}

	public static void InventoryRecycleItem(ItemDrop.ItemData itemToRecycle, int quantity, Inventory source)
	{
		if (!ReclaimModule.InventoryActive || !ReclaimModule.CanWrite(source) ||
			itemToRecycle?.m_dropPrefab == null || quantity <= 0 || quantity > itemToRecycle.m_stack ||
			!source.ContainsItem(itemToRecycle)) return;
		if (Reclaimer.ProtectedSlot(itemToRecycle) || GroupUtils.IsPrefabExcludedInInventory(itemToRecycle.m_dropPrefab.name))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, ReclaimModule.Localize("$allinone_reclaim_excluded", itemToRecycle.m_dropPrefab.name));
			return;
		}
		var refunds = new List<(GameObject prefab, int amount)>();
		if (ReclaimModule.returnResources.Value > 0f)
		{
			Recipe recipe = ObjectDB.instance.GetRecipe(itemToRecycle);
			if (recipe != null && !MaterialBudget.Refundable(recipe.m_enabled, recipe.m_requireOnlyOneIngredient))
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("cannot_be_broken_down"));
				return;
			}
			if (recipe != null && recipe.m_amount > 0 && (ReclaimModule.returnUnknownResources.Value.IsOn() || Player.m_localPlayer.IsRecipeKnown(itemToRecycle.m_shared.m_name)))
			{
				ReclaimModule.Log.LogDebug($"Recipe stack: {recipe.m_amount} num of stacks: {quantity / recipe.m_amount}");
				List<Piece.Requirement> list = recipe.m_resources.ToList();
				if (ReclaimModule.HasEpicLoot && ReclaimModule.returnEnchantedResources.Value.IsOn() && itemToRecycle.IsMagicItem() && itemToRecycle.TryGetRarity(out var rarity))
				{
					foreach (ItemAmount enchantCost in itemToRecycle.GetEnchantCosts(rarity))
					{
						ItemDrop itemDrop = ObjectDB.instance.GetItemPrefab(enchantCost.Item)?.GetComponent<ItemDrop>();
						if (!(itemDrop == null))
						{
							Recipe recipe2 = ObjectDB.instance.GetRecipe(itemDrop.m_itemData);
							bool flag = recipe2 == null || Player.m_localPlayer.IsRecipeKnown(itemDrop.m_itemData.m_shared.m_name);
							bool flag2 = Player.m_localPlayer.m_knownMaterial.Contains(itemDrop.m_itemData.m_shared.m_name);
							if (ReclaimModule.returnUnknownResources.Value.IsOff() && (!flag || !flag2))
							{
								Player.m_localPlayer.Message(MessageHud.MessageType.Center, ReclaimModule.Localize("$allinone_reclaim_no_material_recipes"));
								return;
							}
							list.Add(new Piece.Requirement
							{
								m_amount = ((recipe2 != null) ? recipe2.m_amount : enchantCost.Amount),
								m_resItem = itemDrop
							});
						}
					}
				}
				if (Jewels.IsLoaded() && ReclaimModule.returnEnchantedResources.Value.IsOn() && Jewels.GetGems(itemToRecycle).Any())
				{
					foreach (KeyValuePair<ItemDrop, ItemDrop.ItemData> item in (from gem in Jewels.GetGems(itemToRecycle)
						where gem != null
						select ObjectDB.instance.GetItemPrefab(gem.gemPrefab)?.GetComponent<ItemDrop>() into itemDrop2
						where itemDrop2 != null
						select new KeyValuePair<ItemDrop, ItemDrop.ItemData>(itemDrop2, itemDrop2.m_itemData)))
					{
						Recipe recipe3 = ObjectDB.instance.GetRecipe(item.Value);
						bool flag3 = recipe3 == null || Player.m_localPlayer.IsRecipeKnown(item.Value.m_shared.m_name);
						bool flag4 = Player.m_localPlayer.m_knownMaterial.Contains(item.Value.m_shared.m_name);
						if (ReclaimModule.returnUnknownResources.Value.IsOff() && (!flag3 || !flag4))
						{
							Player.m_localPlayer.Message(MessageHud.MessageType.Center, ReclaimModule.Localize("$allinone_reclaim_no_material_recipes"));
							return;
						}
						list.Add(new Piece.Requirement
						{
							m_amount = ((recipe3 != null) ? recipe3.m_amount : item.Value.m_stack),
							m_resItem = item.Key
						});
					}
				}
				int batches = quantity / recipe.m_amount;
				foreach (var requirement in list)
				{
					if (requirement?.m_resItem?.m_itemData == null) continue;
					var prefab = FindItemPrefab(requirement.m_resItem.m_itemData);
					if (!prefab || GroupUtils.IsPrefabExcludedInInventory(global::Utils.GetPrefabName(prefab))) continue;
					int total = 0;
					foreach (var level in SpentQualityLevels(requirement, itemToRecycle))
						total += Mathf.RoundToInt(requirement.GetAmount(level) * ReclaimModule.returnResources.Value);
					if (total > 0 && batches > 0) refunds.Add((prefab, checked(total * batches)));
				}
			}
		}

		// Prepare all yields before touching the source. Duplicate requests cannot grant a second refund.
		var player = Player.m_localPlayer;
		if (quantity == itemToRecycle.m_stack)
		{
			player.RemoveEquipAction(itemToRecycle);
			player.UnequipItem(itemToRecycle, triggerEquipEffects: false);
		}
		if (!ReclaimModule.CanWrite(source) || !source.RemoveItem(itemToRecycle, quantity)) return;
		bool credit = ReclaimModule.ApplyCraftedBy.Value.IsOn();
		foreach (var (prefab, amount) in refunds)
		{
			var template = prefab.GetComponent<ItemDrop>().m_itemData;
			int remaining = amount;
			while (remaining > 0)
			{
				int chunk = Math.Min(remaining, Math.Max(1, template.m_shared.m_maxStackSize));
				remaining -= chunk;
				var inventory = player.GetInventory();
				int before = inventory.CountItems(template.m_shared.m_name, template.m_quality);
				var granted = inventory.AddItem(prefab.name, chunk, template.m_quality, template.m_variant,
					credit ? player.GetPlayerID() : 0L, credit ? player.GetPlayerName() : "", cheated: false);
				if (granted != null) continue;
				// A partial stack can be filled even when AddItem reports failure.
				chunk = MaterialBudget.Uncredited(chunk, before, inventory.CountItems(template.m_shared.m_name, template.m_quality));
				if (chunk == 0) continue;
				var place = player.transform;
				var drop = UnityEngine.Object.Instantiate(prefab, place.position + place.forward + place.up, place.rotation).GetComponent<ItemDrop>();
				drop.m_itemData = template.Clone();
				drop.m_itemData.m_dropPrefab = prefab;
				drop.m_itemData.m_stack = chunk;
				drop.Save();
			}
		}
	}
}
