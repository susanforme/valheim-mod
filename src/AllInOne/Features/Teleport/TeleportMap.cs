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

	private static Texture2D _bg;

	private static Texture2D _fill;

	private static GUIStyle _text;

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
			if (!ConfigWindow.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && !Menu.IsActive() && !InventoryGui.IsVisible())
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
			_blocked = Loc.T("already_teleporting", "Already teleporting");
			return;
		}
		if (!IsExplored(point))
		{
			_blocked = Loc.T("not_explored", "You have not explored this area");
			return;
		}
		float num = Cooldowns.Remaining(SaveKeys.MapCooldown, AllInOnePlugin.TeleportMapCooldown.Value);
		if (num > 0f)
		{
			_blocked = Cooldowns.Message(num);
		}
		else if (AllInOnePlugin.TeleportMapBlockInCombat.Value && Time.time - TeleportHome.LastDamagedTime < 5f)
		{
			_blocked = Loc.T("while_combat", "Not while in combat");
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
		return ((text.Length > 0) ? (text + "  ·  ") : "") + num + "m";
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
		if (player.TeleportTo(target, player.transform.rotation, distantTeleport: true))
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
		if (PortalMapPolicy.Finite(point.x) && PortalMapPolicy.Finite(point.y))
		{
			return PortalMapPolicy.Finite(point.z);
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

	private static void EnsureStyles()
	{
		if (_bg == null)
		{
			_bg = Solid(new Color(0f, 0f, 0f, 0.75f));
			_fill = Solid(new Color(0.45f, 0.78f, 1f, 0.95f));
		}
		if (_text == null || _text.font != ConfigWindow.LabelStyle.font)
		{
			_text = new GUIStyle(ConfigWindow.LabelStyle);
			_text.fontSize = 13;
			_text.alignment = TextAnchor.MiddleLeft;
			_text.normal.textColor = Color.white;
		}
	}

	private static Texture2D Solid(Color color)
	{
		Texture2D texture2D = new Texture2D(1, 1);
		texture2D.SetPixel(0, 0, color);
		texture2D.Apply();
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		return texture2D;
	}

	internal static void Draw()
	{
		if (_held && Enabled)
		{
			ConfigWindow.EnsureStylesPublic();
			EnsureStyles();
			Vector2 vector = UiScale.Pointer();
			float num = vector.x + 20f;
			float y = vector.y;
			if (_blocked != null)
			{
				GUIStyle gUIStyle = new GUIStyle(_text);
				gUIStyle.normal.textColor = new Color(1f, 0.55f, 0.45f);
				Vector2 vector2 = gUIStyle.CalcSize(new GUIContent(_blocked));
				GUI.DrawTexture(new Rect(num - 4f, y - 11f, vector2.x + 8f, 22f), _bg);
				GUI.Label(new Rect(num, y - 10f, vector2.x, 20f), _blocked, gUIStyle);
			}
			else
			{
				float num2 = Mathf.Max(0.1f, AllInOnePlugin.TeleportMapHoldSeconds.Value);
				float num3 = Mathf.Clamp01((Time.time - _startTime) / num2);
				string text = _label ?? "";
				float num4 = Mathf.Max(140f, _text.CalcSize(new GUIContent(text)).x + 8f);
				GUI.DrawTexture(new Rect(num - 4f, y - 26f, num4 + 8f, 44f), _bg);
				GUI.Label(new Rect(num, y - 24f, num4, 20f), text, _text);
				GUI.DrawTexture(new Rect(num, y, num4, 8f), _bg);
				GUI.DrawTexture(new Rect(num, y, num4 * num3, 8f), _fill);
			}
		}
	}
}
