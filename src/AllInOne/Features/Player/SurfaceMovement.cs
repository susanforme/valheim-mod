// Adapted for AllInOne from Nextek-SpeedyPaths. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AllInOne
{

	[HarmonyPatch]
	internal static class SurfaceMovement
	{
		public enum GroundType
		{
			Untamed,
			PathDirt,
			PathStone,
			Cultivated,
			StructureWood,
			StructureHardWood,
			StructureStone,
			StructureIron,
			StructureMarble,
			StructureGrausten
		}

		private static Dictionary<GroundType, ConfigEntry<float>> _speedModifiers = new Dictionary<GroundType, ConfigEntry<float>>();

		private static Dictionary<GroundType, ConfigEntry<float>> _staminaModifiers = new Dictionary<GroundType, ConfigEntry<float>>();

		private static Dictionary<Heightmap.Biome, ConfigEntry<float>> _untamedSpeedModifiers = new Dictionary<Heightmap.Biome, ConfigEntry<float>>();

		private static Dictionary<Heightmap.Biome, ConfigEntry<float>> _untamedStaminaModifiers = new Dictionary<Heightmap.Biome, ConfigEntry<float>>();

		private static ConfigEntry<bool> _showHudStatus;

		private static ConfigEntry<string> _hudStatusText;

		private static ConfigEntry<bool> _hudDynamicStatusText;

		private static ConfigEntry<bool> _hudShowEffectPercent;

		private static List<ConfigEntry<float>> _hudPosIconThresholds = new List<ConfigEntry<float>>();

		private static List<ConfigEntry<float>> _hudNegIconThresholds = new List<ConfigEntry<float>>();

		private static ConfigEntry<float> _groundSensorUpdateInterval;

		private static ConfigEntry<int> _groundSensorRadius;

		private static Dictionary<GroundType, ConfigEntry<string>> _groundTypeStrings = new Dictionary<GroundType, ConfigEntry<string>>();

		private static Dictionary<Heightmap.Biome, ConfigEntry<string>> _biomeTypeStrings = new Dictionary<Heightmap.Biome, ConfigEntry<string>>();

		private static int m_pieceLayer;

		private static object[] _worldToVertexArgs = new object[3]
		{
			Vector3.zero,
			null,
			null
		};

		private static List<Sprite> _speedSprites = new List<Sprite>();

		private static float m_sensorTime;

		private static GroundType m_cachedGroundType;

		public static ManualLogSource Logger;

		private static ConfigEntry<bool> enabled;
		private static bool Active => AllInOne.Settings.Ready && enabled.Value;

		private static float _activeSpeedModifier = 1f;

		private static float _activeStaminaModifier = 1f;

		private static string _activeStatusText;

		private static Sprite _activeStatusSprite;

		private static StatusEffect _pathBuffSEDummy;

		private static float _prevModValue = 1f;

		internal static void ResetSession()
		{
			m_sensorTime = 0;
			m_cachedGroundType = default;
			_activeSpeedModifier = _activeStaminaModifier = _prevModValue = 1f;
			_activeStatusText = null;
			_activeStatusSprite = null;
			_pathBuffSEDummy = null;
		}

		internal static void Bind()
		{
			Logger = AllInOne.AllInOnePlugin.Log;
			enabled = AllInOne.Settings.Bind("Paths - General", "Enabled", true, Loc.T("SurfaceMovement.Enabled"), Loc.T("config.SurfaceMovement.Enabled.help"));
			_hudDynamicStatusText = AllInOne.Settings.Bind("Paths - Hud", "EnableDynamicStatusText", true, Loc.T("SurfaceMovement.Enable_Dynamic_Status_Text"), Loc.T("config.SurfaceMovement.EnableDynamicStatusText.help"));
			_hudShowEffectPercent = AllInOne.Settings.Bind("Paths - Hud", "ShowStatusEffectPercent", true, Loc.T("SurfaceMovement.Show_Status_Effect_Percent"), Loc.T("config.SurfaceMovement.ShowStatusEffectPercent.help"));
			_showHudStatus = AllInOne.Settings.Bind("Paths - Hud", "ShowStatusIcon", true, Loc.T("SurfaceMovement.Show_Status_Icon"), Loc.T("config.SurfaceMovement.ShowStatusIcon.help"));
			_hudStatusText = AllInOne.Settings.Bind("Paths - Hud", "StatusText", Loc.T("SurfaceMovement.Speedy_Path"), Loc.T("SurfaceMovement.Status_Text"), Loc.T("config.SurfaceMovement.StatusText.help"));
			_hudPosIconThresholds.Add(AllInOne.Settings.Bind("Paths - Hud", "BuffIcon +1", 1f, Loc.T("SurfaceMovement.Buff_Icon_1"), Loc.T("config.SurfaceMovement.BuffIcon_1.help")));
			_hudPosIconThresholds.Add(AllInOne.Settings.Bind("Paths - Hud", "BuffIcon +2", 1.39f, Loc.T("SurfaceMovement.Buff_Icon_2"), Loc.T("config.SurfaceMovement.BuffIcon_2.help")));
			_hudNegIconThresholds.Add(AllInOne.Settings.Bind("Paths - Hud", "DebuffIcon -1", 1f, Loc.T("SurfaceMovement.Debuff_Icon_1"), Loc.T("config.SurfaceMovement.DebuffIcon_1.help")));
			_hudNegIconThresholds.Add(AllInOne.Settings.Bind("Paths - Hud", "DebuffIcon -2", 0.79f, Loc.T("SurfaceMovement.Debuff_Icon_2"), Loc.T("config.SurfaceMovement.DebuffIcon_2.help")));
			_groundSensorUpdateInterval = AllInOne.Settings.Bind("Paths - Performance", "Ground Sensor Interval", 1f, Loc.T("SurfaceMovement.Ground_Sensor_Interval"), Loc.T("config.SurfaceMovement.Ground_Sensor_Interval.help"));
			_groundSensorRadius = AllInOne.Settings.Bind("Paths - Performance", "Ground Sensor Radius", 1, Loc.T("SurfaceMovement.Ground_Sensor_Radius"), Loc.T("config.SurfaceMovement.Ground_Sensor_Radius.help"));
			_speedModifiers[GroundType.PathDirt] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "DirtPathSpeed", 1.15f, Loc.T("SurfaceMovement.Dirt_Path_Speed"), Loc.T("config.SurfaceMovement.DirtPathSpeed.help"));
			_speedModifiers[GroundType.PathStone] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StonePathSpeed", 1.4f, Loc.T("SurfaceMovement.Stone_Path_Speed"), Loc.T("config.SurfaceMovement.StonePathSpeed.help"));
			_speedModifiers[GroundType.Cultivated] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "CultivatedSpeed", 1f, Loc.T("SurfaceMovement.Cultivated_Speed"), Loc.T("config.SurfaceMovement.CultivatedSpeed.help"));
			_speedModifiers[GroundType.StructureWood] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StructureWoodSpeed", 1.15f, Loc.T("SurfaceMovement.Structure_Wood_Speed"), Loc.T("config.SurfaceMovement.StructureWoodSpeed.help"));
			_speedModifiers[GroundType.StructureHardWood] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StructureHardWoodSpeed", 1.15f, Loc.T("SurfaceMovement.Structure_Hard_Wood_Speed"), Loc.T("config.SurfaceMovement.StructureHardWoodSpeed.help"));
			_speedModifiers[GroundType.StructureStone] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StructureStoneSpeed", 1.4f, Loc.T("SurfaceMovement.Structure_Stone_Speed"), Loc.T("config.SurfaceMovement.StructureStoneSpeed.help"));
			_speedModifiers[GroundType.StructureIron] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StructureIronSpeed", 1.4f, Loc.T("SurfaceMovement.Structure_Iron_Speed"), Loc.T("config.SurfaceMovement.StructureIronSpeed.help"));
			_speedModifiers[GroundType.StructureMarble] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StructureMarbleSpeed", 1.4f, Loc.T("SurfaceMovement.Structure_Marble_Speed"), Loc.T("config.SurfaceMovement.StructureMarbleSpeed.help"));
			_speedModifiers[GroundType.StructureGrausten] = AllInOne.Settings.Bind("Paths - SpeedModifiers", "StructureGraustenSpeed", 1.4f, Loc.T("SurfaceMovement.Structure_Grausten_Speed"), Loc.T("config.SurfaceMovement.StructureGraustenSpeed.help"));
			_staminaModifiers[GroundType.PathDirt] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "DirtPathStamina", 0.8f, Loc.T("SurfaceMovement.Dirt_Path_Stamina"), Loc.T("config.SurfaceMovement.DirtPathStamina.help"));
			_staminaModifiers[GroundType.PathStone] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StonePathStamina", 0.7f, Loc.T("SurfaceMovement.Stone_Path_Stamina"), Loc.T("config.SurfaceMovement.StonePathStamina.help"));
			_staminaModifiers[GroundType.Cultivated] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "CultivatedStamina", 1f, Loc.T("SurfaceMovement.Cultivated_Stamina"), Loc.T("config.SurfaceMovement.CultivatedStamina.help"));
			_staminaModifiers[GroundType.StructureWood] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StructureWoodStamina", 0.8f, Loc.T("SurfaceMovement.Structure_Wood_Stamina"), Loc.T("config.SurfaceMovement.StructureWoodStamina.help"));
			_staminaModifiers[GroundType.StructureHardWood] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StructureHardWoodStamina", 0.8f, Loc.T("SurfaceMovement.Structure_Hard_Wood_Stamina"), Loc.T("config.SurfaceMovement.StructureHardWoodStamina.help"));
			_staminaModifiers[GroundType.StructureStone] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StructureStoneStamina", 0.7f, Loc.T("SurfaceMovement.Structure_Stone_Stamina"), Loc.T("config.SurfaceMovement.StructureStoneStamina.help"));
			_staminaModifiers[GroundType.StructureIron] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StructureIronStamina", 0.7f, Loc.T("SurfaceMovement.Structure_Iron_Stamina"), Loc.T("config.SurfaceMovement.StructureIronStamina.help"));
			_staminaModifiers[GroundType.StructureMarble] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StructureMarbleStamina", 0.7f, Loc.T("SurfaceMovement.Structure_Marble_Stamina"), Loc.T("config.SurfaceMovement.StructureMarbleStamina.help"));
			_staminaModifiers[GroundType.StructureGrausten] = AllInOne.Settings.Bind("Paths - StaminaModifiers", "StructureGraustenStamina", 0.7f, Loc.T("SurfaceMovement.Structure_Grausten_Stamina"), Loc.T("config.SurfaceMovement.StructureGraustenStamina.help"));
			foreach (Heightmap.Biome value in Enum.GetValues(typeof(Heightmap.Biome)))
			{
				_untamedSpeedModifiers[value] = AllInOne.Settings.Bind("Paths - SpeedModifiers_Biomes", "Untamed_" + value.ToString() + "_Speed", 1f, Loc.T("surface.speed", AllInOne.ConfigLabels.Biome(value)), Loc.T("config.SurfaceMovement.Untamed.help"));
				_untamedStaminaModifiers[value] = AllInOne.Settings.Bind("Paths - StaminaModifiers_Biomes", "Untamed_" + value.ToString() + "_Stamina", 1f, Loc.T("surface.stamina", AllInOne.ConfigLabels.Biome(value)), Loc.T("SurfaceMovement.Running_stamina_cost_on_unpaved_ground_in"));
				_biomeTypeStrings[value] = AllInOne.Settings.Bind("Paths - Strings", "Biome_" + value, "default", Loc.T("surface.name", AllInOne.ConfigLabels.Biome(value)), Loc.T("config.SurfaceMovement.Biome.help"));
			}
			_groundTypeStrings[GroundType.PathDirt] = AllInOne.Settings.Bind("Paths - Strings", "PathDirt", Loc.T("SurfaceMovement.Dirt_Path"), Loc.T("SurfaceMovement.Path_Dirt"), Loc.T("config.SurfaceMovement.PathDirt.help"));
			_groundTypeStrings[GroundType.PathStone] = AllInOne.Settings.Bind("Paths - Strings", "PathStone", Loc.T("SurfaceMovement.Stone_Path"), Loc.T("SurfaceMovement.Path_Stone"), Loc.T("config.SurfaceMovement.PathStone.help"));
			_groundTypeStrings[GroundType.Cultivated] = AllInOne.Settings.Bind("Paths - Strings", "Cultivated", Loc.T("SurfaceMovement.Cultivated_2"), Loc.T("SurfaceMovement.Cultivated"), Loc.T("config.SurfaceMovement.Cultivated.help"));
			_groundTypeStrings[GroundType.StructureWood] = AllInOne.Settings.Bind("Paths - Strings", "StructureWood", Loc.T("SurfaceMovement.Wood"), Loc.T("SurfaceMovement.Structure_Wood"), Loc.T("config.SurfaceMovement.StructureWood.help"));
			_groundTypeStrings[GroundType.StructureHardWood] = AllInOne.Settings.Bind("Paths - Strings", "StructureHardWood", Loc.T("SurfaceMovement.Hardwood"), Loc.T("SurfaceMovement.Structure_Hard_Wood"), Loc.T("config.SurfaceMovement.StructureHardWood.help"));
			_groundTypeStrings[GroundType.StructureStone] = AllInOne.Settings.Bind("Paths - Strings", "StructureStone", Loc.T("SurfaceMovement.Stone"), Loc.T("SurfaceMovement.Structure_Stone"), Loc.T("config.SurfaceMovement.StructureStone.help"));
			_groundTypeStrings[GroundType.StructureIron] = AllInOne.Settings.Bind("Paths - Strings", "StructureIron", Loc.T("SurfaceMovement.Iron"), Loc.T("SurfaceMovement.Structure_Iron"), Loc.T("config.SurfaceMovement.StructureIron.help"));
			_groundTypeStrings[GroundType.StructureMarble] = AllInOne.Settings.Bind("Paths - Strings", "StructureMarble", Loc.T("SurfaceMovement.Marble"), Loc.T("SurfaceMovement.Structure_Marble"), Loc.T("config.SurfaceMovement.StructureMarble.help"));
			_groundTypeStrings[GroundType.StructureGrausten] = AllInOne.Settings.Bind("Paths - Strings", "StructureGrausten", Loc.T("SurfaceMovement.Grausten"), Loc.T("SurfaceMovement.Structure_Grausten"), Loc.T("config.SurfaceMovement.StructureGrausten.help"));
			if (AllInOne.Settings.Dedicated) return;
			m_pieceLayer = LayerMask.NameToLayer("piece");
			foreach (int level in new[] { 1, 2, -1, -2 }) _speedSprites.Add(CreateIcon(level));
			m_sensorTime = 0f;
			m_cachedGroundType = GroundType.Untamed;

		}

		private static Sprite CreateIcon(int level)
		{
			var image = new Texture2D(32, 32, TextureFormat.RGBA32, false);
			var color = level > 0 ? new Color(0.4f, 1f, 0.55f) : new Color(1f, 0.48f, 0.32f);
			for (int x = 0; x < 32; x++)
			for (int y = 0; y < 32; y++)
			{
				int height = (level > 0 ? y : 31 - y) + Math.Abs(x - 16);
				bool arrow = Math.Abs(x - 16) < 12 && ((height >= 22 && height < 27) ||
					(Math.Abs(level) == 2 && height >= 14 && height < 19));
				image.SetPixel(x, y, arrow ? color : Color.clear);
			}
			image.Apply();
			return Sprite.Create(image, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
		}

		[HarmonyPatch(typeof(Player), "FixedUpdate")]
		[HarmonyPrefix]
		private static void UpdateModifiers(Player __instance)
		{
			if (!Active || Player.m_localPlayer != __instance || __instance.IsDead())
			{
				return;
			}
			m_sensorTime -= Time.fixedDeltaTime;
			UpdateGroundTypeCache(__instance);
			_activeSpeedModifier = GetSpeedyPathModifier(__instance);
			_activeStaminaModifier = GetSpeedyPathStaminaModifier(__instance);
			if (_activeSpeedModifier > 1f)
			{
				for (int i = 0; i < _hudPosIconThresholds.Count; i++)
				{
					if (_activeSpeedModifier > _hudPosIconThresholds[i].Value)
					{
						_activeStatusSprite = _speedSprites[i];
					}
				}
				return;
			}
			for (int j = 0; j < _hudNegIconThresholds.Count; j++)
			{
				if (_activeSpeedModifier < _hudNegIconThresholds[j].Value)
				{
					_activeStatusSprite = _speedSprites[_hudPosIconThresholds.Count + j];
				}
			}
		}

		[HarmonyPatch(typeof(Player), "CheckRun")]
		[HarmonyPrefix]
		private static void CheckRunPrefixStaminaMod(Player __instance, out float __state)
		{
			__state = __instance.m_runStaminaDrain;
			if (Active && __instance == Player.m_localPlayer) __instance.m_runStaminaDrain *= _activeStaminaModifier;
		}

		[HarmonyPatch(typeof(Player), "CheckRun")]
		[HarmonyPostfix]
		private static void CheckRunPostfixStaminaMod(Player __instance, float __state)
		{
			__instance.m_runStaminaDrain = __state;
		}

		[HarmonyPatch(typeof(Player), "GetJogSpeedFactor")]
		[HarmonyPostfix]
		private static void JogSpeedPathFactor(Player __instance, ref float __result)
		{
			if (Active && __instance == Player.m_localPlayer) __result *= _activeSpeedModifier;
		}

		[HarmonyPatch(typeof(Player), "GetRunSpeedFactor")]
		[HarmonyPostfix]
		private static void RunSpeedPathFactor(Player __instance, ref float __result)
		{
			if (Active && __instance == Player.m_localPlayer) __result *= _activeSpeedModifier;
		}

		[HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
		[HarmonyPrefix]
		private static void UpdatePathIcon(Hud __instance, List<StatusEffect> statusEffects)
		{
			if (!Active || !Player.m_localPlayer || Player.m_localPlayer.IsDead() || !_showHudStatus.Value || _activeSpeedModifier == 1f)
			{
				return;
			}
			if (_pathBuffSEDummy == null)
			{
				_pathBuffSEDummy = ScriptableObject.CreateInstance(typeof(StatusEffect)) as StatusEffect;
			}
			_pathBuffSEDummy.m_name = (_hudDynamicStatusText.Value ? _activeStatusText : _hudStatusText.Value);
			_pathBuffSEDummy.m_icon = _activeStatusSprite;
			if (_activeSpeedModifier != 1f)
			{
				if (_activeSpeedModifier != _prevModValue)
				{
					_pathBuffSEDummy.m_isNew = true;
				}
				statusEffects.Add(_pathBuffSEDummy);
			}
			_prevModValue = _activeSpeedModifier;
		}

		[HarmonyPatch(typeof(StatusEffect), "GetIconText")]
		[HarmonyPostfix]
		private static void SpeedyPathsStatusEffect_GetIconText(StatusEffect __instance, ref string __result)
		{
			if (__instance == _pathBuffSEDummy && _hudShowEffectPercent.Value)
			{
				__result = (_activeSpeedModifier - 1f).ToString("P0");
			}
		}

		private static float GetSpeedyPathModifier(Player player)
		{
			if (!player.IsSwimming() && !player.InInterior())
			{
				if (_speedModifiers.ContainsKey(m_cachedGroundType))
				{
					_activeStatusText = _groundTypeStrings[m_cachedGroundType].Value;
					return _speedModifiers[m_cachedGroundType].Value;
				}
				Heightmap.Biome key = player.GetCurrentBiome();
				if (!_untamedSpeedModifiers.ContainsKey(key))
				{
					Logger.LogWarning("New biome " + key.ToString() + ". Unsure how to Handle. Falling back to None.");
					key = Heightmap.Biome.None;
				}
				_activeStatusText = "$biome_" + key.ToString().ToLower();
				if (_biomeTypeStrings.ContainsKey(key) && _biomeTypeStrings[key].Value != "default")
				{
					_activeStatusText = _biomeTypeStrings[key].Value;
				}
				return _untamedSpeedModifiers[key].Value;
			}
			return 1f;
		}

		private static float GetSpeedyPathStaminaModifier(Player player)
		{
			if (!player.IsSwimming() && !player.InInterior())
			{
				if (_staminaModifiers.ContainsKey(m_cachedGroundType))
				{
					return _staminaModifiers[m_cachedGroundType].Value;
				}
				Heightmap.Biome key = player.GetCurrentBiome();
				if (!_untamedStaminaModifiers.ContainsKey(key))
				{
					Logger.LogWarning("New biome " + key.ToString() + ". Unsure how to Handle. Falling back to None.");
					key = Heightmap.Biome.None;
				}
				return _untamedStaminaModifiers[key].Value;
			}
			return 1f;
		}

		private static void UpdateGroundTypeCache(Player player)
		{
			if (m_sensorTime > 0f)
			{
				return;
			}
			m_sensorTime = _groundSensorUpdateInterval.Value;
			Collider lastGroundCollider = player.GetLastGroundCollider();
			if ((bool)lastGroundCollider)
			{
				if (lastGroundCollider.gameObject.layer == m_pieceLayer)
				{
					WearNTear componentInParent = lastGroundCollider.GetComponentInParent<WearNTear>();
					if ((bool)componentInParent)
					{
						switch (componentInParent.m_materialType)
						{
						case WearNTear.MaterialType.Wood:
							m_cachedGroundType = GroundType.StructureWood;
							return;
						case WearNTear.MaterialType.Stone:
							m_cachedGroundType = GroundType.StructureStone;
							return;
						case WearNTear.MaterialType.HardWood:
							m_cachedGroundType = GroundType.StructureHardWood;
							return;
						case WearNTear.MaterialType.Iron:
							m_cachedGroundType = GroundType.StructureIron;
							return;
						case WearNTear.MaterialType.Marble:
							m_cachedGroundType = GroundType.StructureMarble;
							return;
						case WearNTear.MaterialType.Ashstone:
							m_cachedGroundType = GroundType.StructureGrausten;
							return;
						}
					}
				}
				Heightmap component = lastGroundCollider.GetComponent<Heightmap>();
				if (component != null)
				{
					Texture2D texture2D = Traverse.Create(component).Field("m_paintMask").GetValue() as Texture2D;
					_worldToVertexArgs[0] = Traverse.Create(player).Field("m_lastGroundPoint").GetValue() as Vector3?;
					AccessTools.Method(typeof(Heightmap), "WorldToVertex").Invoke(component, _worldToVertexArgs);
					int value = _groundSensorRadius.Value;
					Color color = default(Color);
					int num = Math.Max((int)_worldToVertexArgs[1] - value, 0);
					int num2 = value * 2;
					if (num2 + (int)_worldToVertexArgs[1] >= texture2D.width)
					{
						num2 = texture2D.width - num - 1;
					}
					int num3 = Math.Max((int)_worldToVertexArgs[2] - value, 0);
					int num4 = value * 2;
					if (num4 + (int)_worldToVertexArgs[2] >= texture2D.height)
					{
						num4 = texture2D.height - num3 - 1;
					}
					Color[] pixels = texture2D.GetPixels(num, num3, num2, num4, 0);
					Color[] array = pixels;
					foreach (Color color2 in array)
					{
						color += color2;
					}
					color = new Color(color.r / (float)pixels.Length, color.g / (float)pixels.Length, color.b / (float)pixels.Length);
					if (color.b > 0.4f)
					{
						m_cachedGroundType = GroundType.PathStone;
						return;
					}
					if (color.r > 0.4f)
					{
						m_cachedGroundType = GroundType.PathDirt;
						return;
					}
					if (color.g > 0.4f)
					{
						m_cachedGroundType = GroundType.Cultivated;
						return;
					}
				}
			}
			m_cachedGroundType = GroundType.Untamed;
		}
	}
}
