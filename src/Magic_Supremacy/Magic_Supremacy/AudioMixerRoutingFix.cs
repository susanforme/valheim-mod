using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;

namespace Magic_Supremacy;

public static class AudioMixerRoutingFix
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Details = false;
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static class ZNetScene_Awake_Patch
	{
		private static void Postfix(ZNetScene __instance)
		{
			Apply(__instance);
		}
	}

	private const float GlobalVolumeMultiplier = 1.5f;
	private static readonly string[] ManagedPrefabs = new string[154]
	{
		"MagicWeaver_DO", "EssenceCauldron_DO", "EncounterCreatureRikoAshlands_DO", "EncounterCreatureRikoBlackforest_DO", "EncounterCreatureRikoMistlands_DO", "EncounterCreatureRikoMountain_DO", "EncounterCreatureRikoPlains_DO", "EncounterCreatureRikoSwamp_DO", "vfx_cookie_riko_consume_DO", "sfx_arrow_hit_MS_DO",
		"sfx_axe_hit_MS_DO", "sfx_bloodcaller_staff_heal_burst_DO", "sfx_bloodcaller_staff_heal_start_DO", "sfx_bomb_throw_MS_DO", "sfx_bow_draw_MS_DO", "sfx_build_hammer_metal_MS_DO", "sfx_build_hammer_stone_MS_DO", "sfx_build_hammer_wood_MS_DO", "sfx_chest_spirit_close_DO", "sfx_chest_spirit_open_DO",
		"sfx_chest_void_open_DO", "sfx_deathcaller_staff_blaster_DO", "sfx_deathcaller_staff_poison_DO", "sfx_dverger_ball_start_MS_DO", "sfx_dverger_heal_finish_MS_DO", "sfx_dverger_heal_start_MS_DO", "sfx_eat_MS_DO", "sfx_firecaller_staff_blaster_shot_DO", "sfx_firecaller_staff_orbit_hit_DO", "sfx_firecaller_staff_ring_launch_DO",
		"sfx_firecaller_staff_shard_fire_DO", "sfx_frostcaller_bow_draw_DO", "sfx_frostcaller_bow_equip_DO", "sfx_frostcaller_crystal_hit_DO", "sfx_frostcaller_staff_shotgun_DO", "sfx_icestaff_start_MS_DO", "sfx_inspiration_gain_DO", "sfx_lightcaller_staff_sphere_fire_DO", "sfx_metal_blocked_MS_DO", "sfx_metal_blocked_overlay_MS_DO",
		"sfx_mushroomcaller_staff_fire_DO", "sfx_Potion_eitr_minor_DO", "sfx_riko_close_DO", "sfx_riko_close_MS_DO", "sfx_riko_open_DO", "sfx_riko_open_MS_DO", "sfx_riko_speak_DO", "sfx_riko_speak_MS_DO", "sfx_rock_destroyed_MS_DO", "sfx_rock_hit_MS_DO",
		"sfx_stonecaller_shield_hit_DO", "sfx_stonecaller_staff_burst_hit_DO", "sfx_stonecaller_staff_wall_hit_DO", "sfx_stonecaller_wall_destroyed_DO", "sfx_stonecaller_wall_hit_DO", "sfx_stormcaller_staff_sphere_DO", "sfx_totemcaller_boomerang_fire_DO", "sfx_totemcaller_staff_boomerang_orbit_hit_DO", "sfx_totemcaller_staff_boomerang_orbit_start_DO", "sfx_totemcaller_staff_buff_wave_DO",
		"sfx_totemcaller_staff_pull_wave_DO", "sfx_tree_hit_MS_DO", "sfx_unarmed_hit_MS_DO", "sfx_windcaller_staff_shield_break_DO", "sfx_wood_blocked_MS_DO", "sfx_wood_destroyed_MS_DO", "fx_block_camshake_MS_DO", "fx_bloodcaller_death_heal_DO", "fx_bloodcaller_staff_debuff_hit_DO", "fx_bloodcaller_staff_debuff_start_DO",
		"fx_bloodcaller_staff_heal_buff_DO", "fx_bloodcaller_staff_heal_buff_start_DO", "fx_bloodcaller_staff_heal_hit_DO", "fx_bloodcaller_staff_shotgun_fire_DO", "fx_bloodcaller_staff_shotgun_hit_DO", "fx_bloodcaller_trinket_DO", "fx_crystal_destruction_MS_DO", "fx_deathcaller_debuff_poison_DO", "fx_deathcaller_staff_blaster_hit_DO", "fx_deathcaller_staff_shotgun_fire_DO",
		"fx_eat_pink_DO", "fx_FeastSmall_MS_DO", "fx_firecaller_staff_ring_orbit_start_DO", "fx_firecaller_staff_thrower_DO", "fx_firecallercaller_staff_blaster_hit_DO", "fx_frostcaller_aura_slow_DO", "fx_frostcaller_bow_shot_DO", "fx_frostcaller_crystal_destruction_DO", "fx_frostcaller_staff_bow_trap_hit_DO", "fx_frostcaller_staff_bow_trap_land_DO",
		"fx_frostcaller_staff_shard_hit_DO", "fx_frostcaller_staff_shotgun_rain_start_DO", "fx_hit_camshake_MS_DO", "fx_inspiration_trinket_DO", "fx_lightcaller_staff_heal_start_DO", "fx_lightcaller_staff_light_land_DO", "fx_lightcaller_staff_sigil_hit_DO", "fx_lightcaller_staff_sigil_land_DO", "fx_lightcaller_staff_sphere_hit_DO", "fx_mushroomcaller_staff_light_land_DO",
		"fx_mushroomcaller_staff_trap_hit_DO", "fx_mushroomcaller_staff_trap_land_DO", "fx_riko_disappear_DO", "fx_stonecaller_shield_break_DO", "fx_stonecaller_staff_burst_fire_DO", "fx_stonecaller_staff_wall_DO", "fx_stormcaller_jump_horizontal_attach_DO", "fx_stormcaller_jump_horizontal_attach_DO", "fx_stormcaller_staff_shock_DO", "fx_stormcaller_staff_shocker_orbit_start_DO",
		"fx_stormcaller_staff_sphere_hit_DO", "fx_stormcaller_staff_sphere_trap_hit_DO", "fx_stormcaller_staff_sphere_trap_land_DO", "fx_swing_camshake_MS_DO", "fx_totemcaller_staff_buff_start_DO", "fx_totemcaller_staff_pull_start_DO", "fx_windcaller_jump_start_DO", "fx_windcaller_staff_petal_start_DO", "fx_windcaller_staff_shield_hit_DO", "fx_windcaller_staff_shield_start_DO",
		"aoe_bloodcaller_death_heal_DO", "aoe_bloodcaller_staff_debuff_DO", "aoe_bloodcaller_staff_heal_buff_empty_DO", "aoe_deathcaller_death_poison_DO", "aoe_deathcaller_staff_shotgun_DO", "aoe_firecaller_shield_break_DO", "aoe_firecaller_staff_ring_orbit_DO", "aoe_firecaller_staff_ring_orbit_empty_DO", "aoe_frostcaller_staff_bow_trap_DO", "aoe_frostcaller_staff_shotgun_rain_1_DO",
		"aoe_frostcaller_staff_shotgun_rain_2_DO", "aoe_lightcaller_staff_heal_DO", "aoe_lightcaller_staff_light_DO", "aoe_lightcaller_staff_sigil_DO", "aoe_mushroomcaller_set_DO", "aoe_mushroomcaller_staff_light_DO", "aoe_mushroomcaller_staff_trap_DO", "aoe_stormcaller_staff_shocker_orbit_DO", "aoe_stormcaller_staff_shocker_orbit_empty_DO", "aoe_stormcaller_staff_sphere_trap_DO",
		"aoe_totemcaller_shield_break_DO", "aoe_totemcaller_staff_boomerang_orbit_DO", "aoe_totemcaller_staff_boomerang_orbit_empty_DO", "aoe_totemcaller_staff_buff_DO", "aoe_totemcaller_staff_pull_DO", "aoe_windcaller_staff_petal_DO", "aoe_windcaller_staff_shield_DO", "projectile_totemcaller_boomerang_DO", "projectile_firecallercaller_staff_ring_DO", "projectile_stormcaller_staff_sphere_DO",
		"projectile_stormcaller_staff_sphere_trap_DO", "aura_totemcaller_set_DO", "aura_firecaller_set_DO", "aura_stonecaller_set_DO"
	};
	private static readonly HashSet<int> VolumeProcessedSources = new HashSet<int>();
	private static readonly Dictionary<string, AudioMixerGroup> RuntimeGroupCache = new Dictionary<string, AudioMixerGroup>();
	private static void Apply(ZNetScene scene)
	{
		if (scene == null)
		{
			return;
		}
		if (AudioMan.instance == null || AudioMan.instance.m_masterMixer == null)
		{
			Debug.LogWarning("[AM:AudioMixerRoutingFix] AudioMan or runtime Master Mixer is not available.");
			return;
		}
		AudioMixer masterMixer = AudioMan.instance.m_masterMixer;
		RuntimeGroupCache.Clear();
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		string[] managedPrefabs = ManagedPrefabs;
		foreach (string name in managedPrefabs)
		{
			GameObject prefab = scene.GetPrefab(name);
			if (prefab == null)
			{
				num2++;
				continue;
			}
			num++;
			AudioSource[] componentsInChildren = prefab.GetComponentsInChildren<AudioSource>(includeInactive: true);
			foreach (AudioSource audioSource in componentsInChildren)
			{
				if (audioSource == null)
				{
					continue;
				}
				num3++;
				int instanceID = audioSource.GetInstanceID();
				if (VolumeProcessedSources.Add(instanceID))
				{
					ZSFX component = audioSource.GetComponent<ZSFX>();
					if (component != null)
					{
						float minVol = component.m_minVol;
						float maxVol = component.m_maxVol;
						component.m_minVol *= 1.5f;
						component.m_maxVol *= 1.5f;
						num6++;
					}
					else
					{
						float volume = audioSource.volume;
						audioSource.volume *= 1.5f;
						num6++;
					}
				}
				AudioMixerGroup outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
				if (outputAudioMixerGroup == null)
				{
					continue;
				}
				if (outputAudioMixerGroup.audioMixer == masterMixer)
				{
					num5++;
					continue;
				}
				string name2 = outputAudioMixerGroup.name;
				AudioMixerGroup audioMixerGroup = FindRuntimeGroup(masterMixer, name2);
				if (audioMixerGroup == null)
				{
					num7++;
					continue;
				}
				audioSource.outputAudioMixerGroup = audioMixerGroup;
				num4++;
			}
		}
	}

	private static AudioMixerGroup FindRuntimeGroup(AudioMixer runtimeMixer, string groupName)
	{
		if (string.IsNullOrEmpty(groupName))
		{
			return null;
		}
		if (RuntimeGroupCache.TryGetValue(groupName, out var value))
		{
			return value;
		}
		AudioMixerGroup[] array = runtimeMixer.FindMatchingGroups(groupName);
		foreach (AudioMixerGroup audioMixerGroup in array)
		{
			if (audioMixerGroup != null && audioMixerGroup.name == groupName)
			{
				RuntimeGroupCache[groupName] = audioMixerGroup;
				return audioMixerGroup;
			}
		}
		return null;
	}
}
