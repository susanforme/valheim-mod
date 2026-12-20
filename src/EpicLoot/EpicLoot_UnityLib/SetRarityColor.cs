using System;
using System.Collections.Generic;
using EpicLoot;
using EpicLoot.LootBeams;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class SetRarityColor : MonoBehaviour
{
	public ItemRarity Rarity = (ItemRarity)(-1);

	public Graphic[] Graphics;

	private static readonly List<SetRarityColor> _instances = new List<SetRarityColor>();

	private readonly Dictionary<Graphic, Color> _defaultColors = new Dictionary<Graphic, Color>();

	private bool _awake;

	public void Awake()
	{
		Graphic[] graphics = Graphics;
		foreach (Graphic graphic in graphics)
		{
			_defaultColors.Add(graphic, graphic.color);
		}
		_awake = true;
		_instances.Add(this);
		Refresh();
	}

	public void OnDestroy()
	{
		_instances.Remove(this);
	}

	public static void RefreshAll()
	{
		foreach (SetRarityColor instance in _instances)
		{
			instance.Refresh();
		}
	}

	public void ReplaceGraphic(Graphic oldGraphic, Graphic newGraphic)
	{
		int num = ((oldGraphic != null) ? Array.IndexOf(Graphics, oldGraphic) : (-1));
		if (num < 0)
		{
			num = Graphics.Length;
			Array.Resize(ref Graphics, num + 1);
		}
		Graphics[num] = newGraphic;
		if (_awake)
		{
			Color value = ((oldGraphic != null && _defaultColors.TryGetValue(oldGraphic, out var value2)) ? value2 : newGraphic.color);
			if (oldGraphic != null)
			{
				_defaultColors.Remove(oldGraphic);
			}
			_defaultColors[newGraphic] = value;
			Refresh();
		}
	}

	public void SetRarity(ItemRarity rarity)
	{
		Rarity = rarity;
		Refresh();
	}

	public void Refresh()
	{
		if (Rarity >= ItemRarity.Magic)
		{
			Color rarityColorARGB = global::EpicLoot.EpicLoot.GetRarityColorARGB(Rarity);
			Graphic[] graphics = Graphics;
			for (int i = 0; i < graphics.Length; i++)
			{
				graphics[i].color = rarityColorARGB;
			}
			BeamColor.Apply(gameObject, rarityColorARGB);
		}
		else
		{
			Graphic[] graphics = Graphics;
			foreach (Graphic graphic in graphics)
			{
				graphic.color = _defaultColors[graphic];
			}
		}
	}
}
