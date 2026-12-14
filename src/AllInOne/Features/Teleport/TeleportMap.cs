// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

internal static class TeleportMap
{
	private static MethodInfo _isExplored;

	private const bool AllowUnexplored = false;

	private static MethodInfo _screenToWorld;

	private static bool _held;

	private static float _startTime;

	private static Vector3 _target;

	private static string _label;

	private static string _blocked;

	private static bool Enabled
	{
		get
		{
			if (!PortalMap.Enabled && AllInOnePlugin.TeleportMapEnabled != null)
			{
				return AllInOnePlugin.TeleportMapEnabled.Value;
			}
			return false;
		}
	}

	internal static bool InputBlocked
	{
		get
		{
			if (!GameplayWindows.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && !Menu.IsActive() && !InventoryGui.IsVisible())
			{
				if (ZNet.instance != null)
				{
					return Game.IsPaused();
				}
				return false;
			}
			return true;
		}
	}

	private static void Clear()
	{
		_held = false;
		_blocked = null;
		_label = null;
	}

	internal static void HandleInput()
	{
		if (!Enabled)
		{
			Clear();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			Clear();
			return;
		}
		if (Minimap.instance == null || Minimap.instance.m_mode != Minimap.MapMode.Large)
		{
			Clear();
			return;
		}
		if (InputBlocked)
		{
			Clear();
			return;
		}
		if (!AllInOnePlugin.TeleportMapKey.Value.IsPressed())
		{
			Clear();
			return;
		}
		if (!PointUnderCursor(out var point))
		{
			Clear();
			return;
		}
		if (!_held || new Vector2(point.x - _target.x, point.z - _target.z).sqrMagnitude > 400f)
		{
			_held = true;
			_startTime = Time.time;
			_target = point;
			Evaluate(localPlayer, point);
		}
		if (_blocked == null)
		{
			float num = Mathf.Max(0.1f, AllInOnePlugin.TeleportMapHoldSeconds.Value);
			if (!(Time.time - _startTime < num))
			{
				Execute(localPlayer);
				Clear();
			}
		}
	}

	private static void Evaluate(Player player, Vector3 point)
	{
		_blocked = null;
		_label = null;
		if (player.IsTeleporting())
		{
			_blocked = Loc.T("already_teleporting");
			return;
		}
		if (!IsExplored(point))
		{
			_blocked = Loc.T("not_explored");
			return;
		}
		float num = Cooldowns.Remaining(SaveKeys.MapCooldown, AllInOnePlugin.TeleportMapCooldown.Value);
		if (num > 0f)
		{
			_blocked = Cooldowns.Message(num);
		}
		else if (AllInOnePlugin.TeleportMapBlockInCombat.Value && Time.time - TeleportHome.LastDamagedTime < 5f)
		{
			_blocked = Loc.T("while_combat");
		}
		else
		{
			_label = Describe(player, point);
		}
	}

	private static string Describe(Player player, Vector3 point)
	{
		string text = "";
		if (WorldGenerator.instance != null)
		{
			Heightmap.Biome biome = WorldGenerator.instance.GetBiome(point.x, point.z);
			text = Localization.instance.Localize(BiomeSector.GetBiomeName(biome));
		}
		Vector3 position = player.transform.position;
		int num = Mathf.RoundToInt(new Vector2(point.x - position.x, point.z - position.z).magnitude);
		return text.Length > 0 ? Loc.T("teleport.map.destination", text, num) : Loc.T("teleport.map.distance", num);
	}

	private static void Execute(Player player)
	{
		Evaluate(player, _target);
		if (_blocked != null)
		{
			return;
		}
		Vector3 target = _target;
		if (WorldGenerator.instance != null)
		{
			target.y = WorldGenerator.instance.GetHeight(target.x, target.z) + 2f;
		}
		if (TransportModule.Travel(player, target, player.transform.rotation, distantTeleport: true))
		{
			Cooldowns.MarkUsed(SaveKeys.MapCooldown);
			if (Minimap.instance != null && Minimap.instance.m_mode == Minimap.MapMode.Large)
			{
				Minimap.instance.SetMapMode(Minimap.MapMode.Small);
			}
			AllInOnePlugin.Log.LogInfo("Map teleport: " + target.x.ToString("0") + ", " + target.z.ToString("0"));
		}
	}

	private static bool PointUnderCursor(out Vector3 point)
	{
		point = Vector3.zero;
		RawImage mapImageLarge = Minimap.instance.m_mapImageLarge;
		if (mapImageLarge == null || !RectTransformUtility.RectangleContainsScreenPoint(mapImageLarge.rectTransform, ZInput.pointerPosition, null))
		{
			return false;
		}
		if (_screenToWorld == null)
		{
			_screenToWorld = AccessTools.Method(typeof(Minimap), "ScreenToWorldPoint");
		}
		if (_screenToWorld == null)
		{
			return false;
		}
		object obj = _screenToWorld.Invoke(Minimap.instance, new object[1] { ZInput.pointerPosition });
		if (!(obj is Vector3))
		{
			return false;
		}
		point = (Vector3)obj;
		if (WorldRange.Finite(point.x) && WorldRange.Finite(point.y))
		{
			return WorldRange.Finite(point.z);
		}
		return false;
	}

	private static bool IsExplored(Vector3 point)
	{
		if (_isExplored == null)
		{
			_isExplored = AccessTools.Method(typeof(Minimap), "IsExplored");
		}
		if (_isExplored == null)
		{
			return false;
		}
		object obj = _isExplored.Invoke(Minimap.instance, new object[1] { point });
		if (obj is bool)
		{
			return (bool)obj;
		}
		return false;
	}

	internal static void Draw()
	{
		if (!_held || !Enabled) return;
		float duration = Mathf.Max(.1f, AllInOnePlugin.TeleportMapHoldSeconds.Value);
		GameplayWindows.Progress(_label, _blocked, (Time.time - _startTime) / duration);
	}
}
