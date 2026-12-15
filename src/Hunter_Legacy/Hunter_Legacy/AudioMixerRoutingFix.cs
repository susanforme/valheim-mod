using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;

namespace Hunter_Legacy;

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
	private static readonly string[] ManagedPrefabs = new string[84]
	{
		"chain_demon_hunter_crossbow_lightning_DO", "fx_bow_heavy_buff_start_DO", "fx_crossbow_heavy_buff_start_DO", "fx_bow_heavy_blood_buff_start_DO", "sfx_arbalest_fire_HL_DO", "sfx_arrow_hit_HL_DO", "sfx_axe_hit_HL_DO", "sfx_bomb_smoke_escape_glass_break_DO", "sfx_bow_draw_HL_DO", "sfx_bow_fire_HL_DO",
		"sfx_bow_nocturne_fire_DO", "sfx_bow_secondary_blade_start_DO", "sfx_bow_secondary_blunt_start_DO", "sfx_bow_secondary_both_start_DO", "sfx_bow_secondary_foot_start_DO", "sfx_build_hammer_metal_HL_DO", "sfx_build_hammer_wood_HL_DO", "sfx_charred_mage_spawn_staff", "sfx_charred_mage_spawn_staff_HL_DO", "sfx_charred_melee_attack_swing",
		"sfx_charred_melee_attack_swing_HL_DO", "sfx_charred_twitcher_attack_HL_DO", "sfx_charred_twitcher_death_HL_DO", "sfx_charred_twitcher_hurt_HL_DO", "sfx_charred_twitcher_idle_HL_DO", "sfx_charred_twitcher_summoned_alert_HL_DO", "sfx_demon_hunter_crossbow_blood_fire_main_DO", "sfx_demon_hunter_crossbow_blood_fire_scream_DO", "sfx_demon_hunter_crossbow_lightning_fire_DO", "sfx_demon_hunter_crossbow_nature_hit_secondary_DO",
		"sfx_dread_crossbow_frost_fire_DO", "sfx_dread_crossbow_poison_fire_DO", "sfx_dread_crossbow_spirit_fire_DO", "sfx_gui_craftitem_forge_end_HL_DO", "sfx_gui_craftitem_forge_HL_DO", "sfx_gui_repairitem_forge_HL_DO", "sfx_metal_blocked_HL_DO", "sfx_offhand_crossbow_reload_done", "sfx_pellet_hit_DO", "sfx_reload_start_DO",
		"sfx_reload_start_HL_DO", "sfx_sledge_swing_HL_DO", "sfx_slingshot_draw_DO", "sfx_slingshot_fire_DO", "sfx_slingshot_fire_whistle_DO", "sfx_sword_hit_HL_DO", "sfx_tree_hit_HL_DO", "sfx_unarmed_hit_HL_DO", "sfx_unarmed_swing_HL_DO", "sfx_weapons_blood_enable_HL_DO",
		"sfx_weapons_lightning_enable_HL_DO", "sfx_weapons_nature_enable_HL_DO", "sfx_weapons_nature_impact_HL_DO", "sfx_weapons_nature_root_HL_DO", "sfx_wood_blocked_HL_DO", "sfx_wood_destroyed_HL_DO", "fx_ashen_exile_bow_fire_DO", "fx_ashen_exile_trinket_DO", "fx_block_camshake_HL_DO", "fx_bow_heavy_fire_DO",
		"fx_bow_heavy_stage_1_DO", "fx_bow_heavy_stage_2_DO", "fx_bow_heavy_stage_3_DO", "fx_bow_light_fire_DO", "fx_bow_secondary_foot_hit_DO", "fx_cbdh_charred_hit_HL_DO", "fx_cbdh_charred_summoned_death_HL_DO", "fx_chainlightning_spread_cbdh_HL_DO", "fx_crit_cbdh_HL_DO", "fx_demon_hunter_crossbow_blood_skeleton_summon_DO",
		"fx_demon_hunter_crossbow_lightning_hit_DO", "fx_demon_hunter_crossbow_lightning_hit_secondary_DO", "fx_demon_hunter_crossbow_nature_shield_block_DO", "fx_demon_hunter_trinket_DO", "fx_frostpeak_harrier_trinket_DO", "fx_hit_camshake_HL_DO", "fx_offhand_crossbow_fire_DO", "fx_RootAshlands_HL_DO", "fx_seeker_footstep_cbdh_HL_DO", "fx_skeleton_pet_cbdh_HL_DO",
		"fx_swing_camshake_HL_DO", "aoe_dread_crossbow_frost_hit_DO", "aoe_dread_crossbow_poison_hit_DO", "aoe_dread_crossbow_spirit_hit_DO"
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
