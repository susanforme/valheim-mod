using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.ShardStones;

namespace EpicLoot.Compendium;

public class ShardStoneTextInfo : MagicTextInfo
{
	private const string DimColor = "#c0c0c0ff";

	private const string FaintColor = "#808080";

	private static readonly Dictionary<ShardSlotCategory, List<ShardSlotCategory>> GroupMembers = (from ShardSlotCategory slot in Enum.GetValues(typeof(ShardSlotCategory))
		select new
		{
			slot = slot,
			@group = Shards.GroupOf(slot)
		} into x
		where x.@group.HasValue
		group x by x.@group.Value).ToDictionary(g => g.Key, g => g.Select(x => x.slot).ToList());

	public ShardStoneTextInfo(string topic)
		: base(topic)
	{
	}

	public override void Build(MagicPages instance)
	{
		List<KeyValuePair<ShardType, ShardDefinition>> list = (from x in Shards.ShardDefinitions.ShardEffects
			where x.Key != ShardType.None && x.Value != null
			orderby (int)x.Value.Category, (int)x.Key
			select x).ToList();
		if (list.Count == 0)
		{
			instance.MagicPagesTextArea.Add("$mod_epicloot_shardstones_none");
			return;
		}
		foreach (KeyValuePair<ShardType, ShardDefinition> item in list)
		{
			FormatShard(instance, item.Key, item.Value);
		}
	}

	private static void FormatShard(MagicPages instance, ShardType color, ShardDefinition def)
	{
		List<ItemRarity> list = def.Rarities.OrderBy((ItemRarity x) => (int)x).ToList();
		List<string> list2 = new List<string>();
		string rarityColor = EpicLoot.GetRarityColor((list.Count > 0) ? list[0] : ItemRarity.Magic);
		if (list.Count > 0)
		{
			IEnumerable<string> values = list.Select((ItemRarity r) => "<color=" + EpicLoot.GetRarityColor(r) + ">" + EpicLoot.GetRarityDisplayName(r) + "</color>");
			list2.Add(" <color=#c0c0c0ff>$mod_epicloot_shardstones_rarities:</color> " + string.Join(", ", values));
		}
		if (def.UniformEffect != null)
		{
			if (TryFormatEffect(def.UniformEffect, list, out var effectName, out var description))
			{
				list2.Add(" <color=#c0c0c0ff>$mod_epicloot_shard_allslots:</color> <color=" + rarityColor + ">" + effectName + "</color>");
				AddDescription(list2, description);
			}
		}
		else
		{
			list2.Add(" <color=#c0c0c0ff>$mod_epicloot_shard_supportedtypes</color>");
			foreach (KeyValuePair<ShardSlotCategory, ShardEffectDefinition> item in def.TypeEffects.OrderBy((KeyValuePair<ShardSlotCategory, ShardEffectDefinition> x) => (int)x.Key))
			{
				if (TryFormatEffect(item.Value, list, out var effectName2, out var description2))
				{
					list2.Add(" <color=#c0c0c0ff>" + Shards.GetCategoryDisplayName(item.Key) + GroupMemberSuffix(item.Key) + ":</color> <color=" + rarityColor + ">" + effectName2 + "</color>");
					AddDescription(list2, description2);
				}
			}
		}
		if (Shards.IsExclusive(def.Category))
		{
			list2.Add(" <color=#c0c0c0ff>$mod_epicloot_shard_" + Shards.ExclusiveCategorySlug(def.Category) + "exclusive</color>");
		}
		list2.Add("");
		string text = ShardTooltipSprites.GetSpriteTag(Shards.GetIconPrefabName(color));
		if (!string.IsNullOrEmpty(text))
		{
			text += " ";
		}
		instance.MagicPagesTextArea.Add($"<size={24}>{text}" + "<color=" + Shards.GetShardNameColor(color) + ">" + $"$mod_epicloot_shard_{color} $mod_epicloot_assets_shardstone</color></size> " + "<color=#c0c0c0ff>(" + Shards.GetCategoryDisplayName(def.Category) + ")</color>", list2.ToArray());
	}

	private static string GroupMemberSuffix(ShardSlotCategory slot)
	{
		if (!GroupMembers.TryGetValue(slot, out var value))
		{
			return string.Empty;
		}
		string text = string.Join(", ", value.Select((ShardSlotCategory m) => Shards.GetCategoryDisplayName(m)));
		return " <color=#808080>(" + text + ")</color>";
	}

	private static void AddDescription(List<string> content, string description)
	{
		if (!string.IsNullOrEmpty(description) && !description.StartsWith("["))
		{
			content.Add("    <color=#c0c0c0ff>" + description + "</color>");
		}
	}

	private static bool TryFormatEffect(ShardEffectDefinition effect, List<ItemRarity> rarities, out string effectName, out string description)
	{
		effectName = null;
		description = string.Empty;
		if (effect == null || string.IsNullOrEmpty(effect.EffectType) || effect.ValuesPerRarity == null)
		{
			return false;
		}
		if (!MagicItemEffectDefinitions.AllDefinitions.TryGetValue(effect.EffectType, out var value))
		{
			return false;
		}
		List<float> list = (from r in rarities.Where(effect.ValuesPerRarity.ContainsKey)
			select effect.ValuesPerRarity[r]).ToList();
		if (list.Count == 0)
		{
			return false;
		}
		MagicItemEffectDefinition.ValueDef values = new MagicItemEffectDefinition.ValueDef
		{
			MinValue = list.Min(),
			MaxValue = list.Max(),
			Increment = 0f
		};
		effectName = value.GetName();
		description = (string.IsNullOrEmpty(value.Description) ? string.Empty : MagicItem.GetEffectDescriptionRange(value, values));
		return true;
	}
}
