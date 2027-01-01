using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class TeamRevival
{
	private static float woundedUntil;
	private static StatusEffect woundIcon;
	private static AudioSource rescueAudio, callAudio, completedAudio;
	private static long loopTarget, callTarget;

	// A HUD-only effect cannot be dispelled, saved to the character or used
	// to determine eligibility. The authoritative expiry lives in Wounds.
	[HarmonyPrefix, HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
	private static void AllInOne_WoundIcon(List<StatusEffect> statusEffects)
	{
		float remaining = woundedUntil - Time.unscaledTime;
		if (remaining <= 0 || !synced || !Settings.Ready || !owner || owner != Player.m_localPlayer ||
			owner.IsDead() || dying || !ObjectDB.instance) return;
		if (!woundIcon || !woundIcon.m_icon)
		{
			var item = ObjectDB.instance.GetItemPrefab("Bloodbag");
			if (!item || !item.TryGetComponent(out ItemDrop drop)) return;
			if (!woundIcon) woundIcon = ScriptableObject.CreateInstance<StatusEffect>();
			woundIcon.m_icon = drop.m_itemData.GetIcon();
		}
		woundIcon.m_name = Loc.T("rescue.wounded");
		woundIcon.m_ttl = Mathf.CeilToInt(remaining);
		statusEffects.Add(woundIcon);
	}

	private static void StopRescueLoop()
	{
		loopTarget = 0;
		if (!rescueAudio || !rescueAudio.clip) return;
		rescueAudio.Stop();
		rescueAudio.loop = false;
		rescueAudio.clip = null;
	}

	private static void StopFeedbackFor(long target)
	{
		if (loopTarget == target) StopRescueLoop();
		if (callTarget != target) return;
		if (callAudio) callAudio.Stop();
		callTarget = 0;
	}

	// Sound and progress share the same server-confirmed participation state.
	private static View ActiveRescue(long self, float now)
	{
		long target = downed ? self : holding;
		if (!synced || pending || dying || target == 0 || !Views.TryGetValue(target, out var view) ||
			now - view.Seen > 1.5f || view.Helpers == 0) return null;
		if (downed) return view.Serial == mySerial ? view : null;
		return view.Serial == holdSerial && view.Rescuers.Contains(self) ? view : null;
	}

	private static void UpdateRescueLoop(Player player, float now)
	{
		long self = player.GetPlayerID();
		if (ActiveRescue(self, now) == null)
		{
			StopRescueLoop();
			return;
		}
		// Progress packets and changes to the helper count must not restart the clip.
		long target = downed ? self : holding;
		if (loopTarget == target && rescueAudio && rescueAudio.isPlaying) return;
		StopRescueLoop();
		if (!rescueAudio) rescueAudio = CreateAudio(player, "AllInOne.Rescue");
		if (!rescueAudio.outputAudioMixerGroup) return;
		var clip = EmbeddedSound.Get("AllInOne.Rescue.start.wav");
		if (!clip) return;
		loopTarget = target;
		rescueAudio.clip = clip;
		rescueAudio.loop = true;
		rescueAudio.Play();
	}

	private static AudioSource CreateAudio(Player player, string name)
	{
		var obj = new GameObject(name);
		obj.transform.SetParent(player.transform, false);
		var source = obj.AddComponent<AudioSource>();
		source.playOnAwake = false;
		source.spatialBlend = 0;
		source.priority = 32;
		source.bypassReverbZones = true;
		global::LongshipUpgrades.PrefabAudio.Register(obj);
		return source;
	}

	private static void PlayCall(Player player, long target)
	{
		if (Settings.Dedicated || !Settings.Ready || !player || player != Player.m_localPlayer) return;
		// The server limits the audience. Keep the horn audible at the edge of
		// that range and independent of StopRescueLoop and the completion sound.
		if (!callAudio) callAudio = CreateAudio(player, "AllInOne.Rescue.Call");
		if (!callAudio.outputAudioMixerGroup) return;
		var clip = EmbeddedSound.Get("AllInOne.Rescue.call.wav");
		if (!clip) return;
		callAudio.Stop();
		callTarget = target;
		callAudio.clip = clip;
		callAudio.Play();
	}

	private static void PlayCompletion()
	{
		if (Settings.Dedicated || !owner || owner != Player.m_localPlayer) return;
		if (!completedAudio) completedAudio = CreateAudio(owner, "AllInOne.Rescue.Complete");
		if (!completedAudio.outputAudioMixerGroup) return;
		var clip = EmbeddedSound.Get("AllInOne.Rescue.revived.wav");
		if (!clip) return;
		completedAudio.Stop();
		completedAudio.PlayOneShot(clip);
	}

	private static void ResetFeedback()
	{
		RescueMarker.DisposeCenter();
		woundedUntil = 0;
		StopRescueLoop();
		callTarget = 0;
		if (callAudio) callAudio.Stop();
		if (completedAudio) Object.Destroy(completedAudio.gameObject);
		if (woundIcon) Object.Destroy(woundIcon);
		if (rescueAudio) Object.Destroy(rescueAudio.gameObject);
		if (callAudio) Object.Destroy(callAudio.gameObject);
		woundIcon = null;
		rescueAudio = callAudio = completedAudio = null;
	}
}
