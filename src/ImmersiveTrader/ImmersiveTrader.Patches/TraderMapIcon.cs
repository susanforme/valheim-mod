using System;
using UnityEngine;

namespace ImmersiveTrader.Patches;

internal static class TraderMapIcon
{
	internal const string LocationPrefix = "ImmersiveTrader_Location_";

	private static Sprite? _sprite;

	private static bool _warned;

	internal static Sprite? Sprite => _sprite;

	internal static Sprite? For(Minimap map)
	{
		if (_sprite != null)
		{
			return _sprite;
		}
		_sprite = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.TraderMapIcon.png", "ImmersiveTraderIcon", null, "Trader map icon resource missing; using Hildir's icon.");
		if (_sprite != null)
		{
			return _sprite;
		}
		foreach (Minimap.LocationSpriteData locationIcon in map.m_locationIcons)
		{
			if (!(locationIcon.m_icon == null) && locationIcon.m_name != null && locationIcon.m_name.IndexOf("Hildir", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				_sprite = UnityEngine.Object.Instantiate(locationIcon.m_icon);
				_sprite.name = "ImmersiveTraderIcon";
				return _sprite;
			}
		}
		if (!_warned)
		{
			Plugin.Log.LogWarning("No map icon available; trader camps get no map icon.");
		}
		_warned = true;
		return null;
	}
}
