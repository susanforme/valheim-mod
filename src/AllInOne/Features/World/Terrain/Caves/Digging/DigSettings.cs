using UnityEngine;

namespace AllInOne.Terrain.Caves.Digging;

internal static class DigSettings
{
	public const float MinPlayerRadius = 1f;

	private static bool _dirty;

	private static DigProfile _pending;

	private static ItemDrop.ItemData.SharedData? _lastShared;

	private static bool _lastWasDigTool;

	public static bool CustomizationAllowed => CaveSettings.AllowDigCustomization.IsOn();

	public static float MaxRadius => Mathf.Clamp(CaveSettings.MaxPlayerCarveRadius.Value, 1f, 8f);

	public static float Radius
	{
		get
		{
			if (!CustomizationAllowed)
			{
				return CaveSettings.CarveRadius.Value;
			}
			float value = _dirty ? _pending.Radius : CaveSettings.SavedDigRadius.Value;
			return Mathf.Clamp((value > 0f) ? value : CaveSettings.CarveRadius.Value, 1f, MaxRadius);
		}
	}

	public static CaveSettings.DigShape Shape
	{
		get
		{
			if (CustomizationAllowed && _dirty) return _pending.Shape;
			if (!CustomizationAllowed || !(CaveSettings.SavedDigRadius.Value > 0f))
			{
				return CaveSettings.CarveShape.Value;
			}
			return CaveSettings.SavedDigShape.Value;
		}
	}

	public static CaveSettings.DigStyle Mode
	{
		get
		{
			if (CustomizationAllowed && _dirty) return _pending.Mode;
			if (!CustomizationAllowed || !(CaveSettings.SavedDigRadius.Value > 0f))
			{
				return CaveSettings.DigMode.Value;
			}
			return CaveSettings.SavedDigMode.Value;
		}
	}

	public static DigProfile Current => new DigProfile(Radius, Shape, Mode);

	public static float CutVolume(float radius, CaveSettings.DigShape shape, CaveSettings.DigStyle mode)
	{
		bool flag = shape == CaveSettings.DigShape.Cube;
		if (mode != CaveSettings.DigStyle.Gradual)
		{
			if (!flag)
			{
				return 4.1887903f * radius * radius * radius;
			}
			return 8f * radius * radius * radius;
		}
		float num = Mathf.Clamp(CaveSettings.DigDepthPerHit.Value, 0.25f, 2f);
		if (!flag)
		{
			return 4.1887903f * radius * radius * num;
		}
		return 4f * radius * radius * (2f * num);
	}

	private static float VolumeRatio(float volume, float exponent)
	{
		if (exponent <= 0f)
		{
			return 1f;
		}
		float num = CutVolume(CaveSettings.CarveRadius.Value, CaveSettings.CarveShape.Value, CaveSettings.DigMode.Value);
		if (num <= 0.0001f)
		{
			return 1f;
		}
		return Mathf.Clamp(Mathf.Pow(volume / num, exponent / 3f), 0.05f, 100f);
	}

	private static float CutVolume(DigProfile p)
	{
		return CutVolume(p.Radius, p.Shape, p.Mode);
	}

	public static float YieldMultiplier(DigProfile profile, float bonusVolume = 0f)
	{
		return Mathf.Max(1f, VolumeRatio(CutVolume(profile) + Mathf.Max(0f, bonusVolume), CaveSettings.DigYieldScaling.Value));
	}

	public static float CostFor(DigProfile profile)
	{
		if (!CustomizationAllowed)
		{
			return 1f;
		}
		return VolumeRatio(CutVolume(profile), CaveSettings.RadiusCostScaling.Value);
	}

	// Stage wheel input in memory. Do not turn off saving for unrelated modules
	// while the modifier is held or persist server-controlled gameplay settings.
	public static void Flush()
	{
		if (!_dirty) return;
		_dirty = false;
		var file = CaveSettings.SavedDigRadius.ConfigFile;
		bool save = file.SaveOnConfigSet;
		try
		{
			file.SaveOnConfigSet = false;
			CaveSettings.SavedDigShape.Value = _pending.Shape;
			CaveSettings.SavedDigMode.Value = _pending.Mode;
			CaveSettings.SavedDigRadius.Value = _pending.Radius;
		}
		finally { file.SaveOnConfigSet = save; }
		if (save) file.Save();
	}

	internal static void Reset()
	{
		Flush();
		_lastShared = null;
		_pending = default;
	}

	public static bool AdjustRadius(float delta, float radiusCap)
	{
		if (!CustomizationAllowed) return false;
		float upper = Mathf.Max(MinPlayerRadius, Mathf.Min(MaxRadius, radiusCap));
		float previous = Mathf.Min(Radius, upper);
		float radius = Mathf.Clamp(previous + delta, MinPlayerRadius, upper);
		if (Mathf.Approximately(radius, previous)) return false;
		_pending = new DigProfile(radius, Shape, Mode);
		return _dirty = true;
	}

	public static bool CycleShape()
	{
		if (!CustomizationAllowed) return false;
		var shape = Shape == CaveSettings.DigShape.Cube ? CaveSettings.DigShape.Sphere : CaveSettings.DigShape.Cube;
		_pending = new DigProfile(Radius, shape, Mode);
		return _dirty = true;
	}

	public static bool CycleMode()
	{
		if (!CustomizationAllowed) return false;
		var mode = Mode == CaveSettings.DigStyle.Blast ? CaveSettings.DigStyle.Gradual : CaveSettings.DigStyle.Blast;
		_pending = new DigProfile(Radius, Shape, mode);
		return _dirty = true;
	}

	public static bool IsDigTool(ItemDrop.ItemData? item)
	{
		ItemDrop.ItemData.SharedData sharedData = item?.m_shared;
		if (sharedData == null)
		{
			return false;
		}
		if (sharedData == _lastShared)
		{
			return _lastWasDigTool;
		}
		_lastShared = sharedData;
		_lastWasDigTool = sharedData.m_spawnOnHitTerrain != null && sharedData.m_spawnOnHitTerrain.GetComponentInChildren<TerrainOp>(includeInactive: true) != null;
		return _lastWasDigTool;
	}

	public static ItemDrop.ItemData? EquippedDigTool(Player? player)
	{
		if (player == null)
		{
			return null;
		}
		ItemDrop.ItemData rightItem = player.GetRightItem();
		if (!IsDigTool(rightItem))
		{
			return null;
		}
		return rightItem;
	}
}
