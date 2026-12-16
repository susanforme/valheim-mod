using System;
using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class ItemKit
{
	internal const string QuestPrefix = "IT_";

	private static readonly Dictionary<string, ItemRole> declared = new Dictionary<string, ItemRole>(StringComparer.Ordinal);

	internal static IEnumerable<KeyValuePair<string, ItemRole>> Declared => declared;

	internal static bool BelongsToQuests(string prefab)
	{
		return prefab?.StartsWith("IT_", StringComparison.Ordinal) ?? false;
	}

	internal static void Declare(string prefab, ItemRole role)
	{
		if (!string.IsNullOrEmpty(prefab))
		{
			declared[prefab] = role;
		}
	}

	internal static void Apply(ItemDrop.ItemData.SharedData shared, string prefab, ItemRole role)
	{
		if (shared != null)
		{
			shared.m_questItem = role == ItemRole.Quest;
		}
		Declare(prefab, role);
	}

	internal static bool TryDeclared(string prefab, out ItemRole role)
	{
		return declared.TryGetValue(prefab ?? "", out role);
	}

	internal static ItemRole? RoleOf(string prefab, ItemDrop.ItemData.SharedData shared)
	{
		if (!BelongsToQuests(prefab) || shared == null)
		{
			return null;
		}
		if (declared.TryGetValue(prefab, out var value))
		{
			return value;
		}
		if (RelicCatalog.Find(prefab) != null)
		{
			return ItemRole.Loot;
		}
		return (!shared.m_questItem) ? ItemRole.QuestCarried : ItemRole.Quest;
	}
}
