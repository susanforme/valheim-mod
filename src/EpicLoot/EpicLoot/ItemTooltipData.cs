using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class ItemTooltipData
{
	public const int CurrentSchema = 1;

	public int Schema = 1;

	public int Quality;

	public bool IncludeDetails;

	public string Kind = "Mundane";

	public bool IsMagic;

	public string Title = "";

	public string DisplayName = "";

	public int Rarity = -1;

	public string RarityName = "";

	public string RarityColor = "";

	public string ItemTypeName = "";

	public string SetLabel;

	public string SetColor = "";

	public string UniqueLabel;

	public string UniqueColor = "";

	public int MaterialRarity = -1;

	public string Description = "";

	public List<TooltipStat> Stats = new List<TooltipStat>();

	public List<TooltipEffect> Effects = new List<TooltipEffect>();

	public TooltipSockets Sockets;

	public List<TooltipSet> Sets = new List<TooltipSet>();

	public TooltipShardPreview ShardPreview;

	public TooltipSetRune SetRune;

	public List<TooltipHint> Hints = new List<TooltipHint>();

	public List<TooltipLine> Extra = new List<TooltipLine>();

	public TooltipStat GetStat(string id, string variant = null)
	{
		foreach (TooltipStat stat in Stats)
		{
			if (stat != null && stat.Id == id && stat.Variant == variant)
			{
				return stat;
			}
		}
		return null;
	}

	internal void Normalize()
	{
		Stats.RemoveAll((TooltipStat x) => x == null);
		Effects.RemoveAll((TooltipEffect x) => x == null);
		Sockets?.Entries.RemoveAll((TooltipSocket x) => x == null);
		Sets.RemoveAll((TooltipSet x) => x == null);
		foreach (TooltipSet set in Sets)
		{
			set.Pieces.RemoveAll((TooltipSetPiece x) => x == null);
			set.Bonuses.RemoveAll((TooltipSetBonus x) => x == null);
		}
		ShardPreview?.Slots.RemoveAll((TooltipShardSlot x) => x == null);
		SetRune?.Pieces.RemoveAll((TooltipSetRunePiece x) => x == null);
		SetRune?.Bonuses.RemoveAll((TooltipSetBonus x) => x == null);
		Hints.RemoveAll((TooltipHint x) => x == null);
		Extra.RemoveAll((TooltipLine x) => x == null);
	}

	internal void Localize(Func<string, string> localize)
	{
		Title = L(Title);
		DisplayName = L(DisplayName);
		RarityName = L(RarityName);
		ItemTypeName = L(ItemTypeName);
		SetLabel = L(SetLabel);
		UniqueLabel = L(UniqueLabel);
		Description = L(Description);
		foreach (TooltipEffect effect in Effects)
		{
			effect.Text = L(effect.Text);
			effect.Detail = L(effect.Detail);
		}
		if (Sockets != null)
		{
			foreach (TooltipSocket entry in Sockets.Entries)
			{
				entry.Text = L(entry.Text);
				entry.Detail = L(entry.Detail);
			}
		}
		foreach (TooltipSet set in Sets)
		{
			set.Name = L(set.Name);
			foreach (TooltipSetPiece piece in set.Pieces)
			{
				piece.Name = L(piece.Name);
			}
			LocalizeBonuses(set.Bonuses, L);
		}
		if (ShardPreview != null)
		{
			ShardPreview.Exclusive = L(ShardPreview.Exclusive);
			foreach (TooltipShardSlot slot in ShardPreview.Slots)
			{
				slot.Name = L(slot.Name);
				slot.Text = L(slot.Text);
				slot.Detail = L(slot.Detail);
			}
		}
		if (SetRune != null)
		{
			SetRune.Name = L(SetRune.Name);
			SetRune.Rarities = L(SetRune.Rarities);
			foreach (TooltipSetRunePiece piece2 in SetRune.Pieces)
			{
				piece2.Name = L(piece2.Name);
				piece2.Requirements = L(piece2.Requirements);
			}
			LocalizeBonuses(SetRune.Bonuses, L);
		}
		foreach (TooltipHint hint in Hints)
		{
			hint.Text = L(hint.Text);
		}
		foreach (TooltipLine item in Extra)
		{
			item.Text = L(item.Text);
		}
		string L(string text)
		{
			if (!string.IsNullOrEmpty(text))
			{
				return localize(text);
			}
			return text;
		}
	}

	private static void LocalizeBonuses(List<TooltipSetBonus> bonuses, Func<string, string> localize)
	{
		foreach (TooltipSetBonus bonuse in bonuses)
		{
			bonuse.Text = localize(bonuse.Text);
			bonuse.Detail = localize(bonuse.Detail);
			bonuse.ActivationKey = localize(bonuse.ActivationKey);
		}
	}
}
