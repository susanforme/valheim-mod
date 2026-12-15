using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;

namespace Warrior_Glory;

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
	private static readonly string[] ManagedPrefabs = new string[57]
	{
		"sfx_arrow_hit_WG_DO", "sfx_atgeir_attack_secondary_WG_DO", "sfx_atgeir_attack_WG_DO", "sfx_axe_hit_WG_DO", "sfx_axe_swing_WG_DO", "sfx_bashrad_sword_swing_DO", "sfx_battleaxe_hit_WG_DO", "sfx_battleaxe_swing_wosh_WG_DO", "sfx_build_hammer_metal_WG_DO", "sfx_build_hammer_stone_WG_DO",
		"sfx_build_hammer_wood_WG_DO", "sfx_chakram_fire_DO", "sfx_chakram_swing_DO", "sfx_claw_secondary_DO", "sfx_claw_swing_DO", "sfx_club_hit_WG_DO", "sfx_club_swing_WG_DO", "sfx_dverger_ball_start_WG_DO", "sfx_dverger_heal_finish_WG_DO", "sfx_dverger_heal_start_WG_DO",
		"sfx_fist_metal_blocked_WG_DO", "sfx_gui_craftitem_forge_end_WG_DO", "sfx_gui_craftitem_forge_WG_DO", "sfx_gui_repairitem_forge_WG_DO", "sfx_knife_swing_WG_DO", "sfx_kromsword_swing_WG_DO", "sfx_metal_blocked_overlay_WG_DO", "sfx_metal_blocked_WG_DO", "sfx_metal_shield_blocked_WG_DO", "sfx_rock_destroyed_WG_DO",
		"sfx_rock_hit_WG_DO", "sfx_slasher_secondary_DO", "sfx_slasher_swing_DO", "sfx_spear_hit_WG_DO", "sfx_sword_hit_WG_DO", "sfx_sword_swing_WG_DO", "sfx_thanatos_attack_DO", "sfx_throwing_fire_DO", "sfx_unarmed_hit_WG_DO", "sfx_wood_blocked_WG_DO",
		"sfx_wood_destroyed_WG_DO", "sfx_scythe_swing_wosh_WG_DO", "sfx_scythe_light_swing_wosh_WG_DO", "sfx_spear_trigger_DO", "sfx_club_heavy_hit_WG_DO", "sfx_javelin_fire_DO", "projectile_throwing_knife_bronze_DO", "projectile_throwing_knife_flint_DO", "projectile_throwing_knife_silver_DO", "projectile_throwing_shuriken_blackmetal_DO",
		"projectile_throwing_shuriken_flametal_DO", "projectile_throwing_shuriken_iron_DO", "projectile_chakram_blackmetal_DO", "projectile_chakram_bronze_DO", "projectile_chakram_flametal_DO", "projectile_chakram_iron_DO", "fx_crusader_trinket_DO"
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
