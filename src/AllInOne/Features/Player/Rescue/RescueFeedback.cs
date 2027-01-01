using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class TeamRevival
{
	private static float woundedUntil;
	private static StatusEffect woundIcon;
	private static AudioSource rescueAudio, callAudio;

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
		if (!rescueAudio || !rescueAudio.loop) return;
		rescueAudio.Stop();
		rescueAudio.loop = false;
		rescueAudio.clip = null;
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
		if (ActiveRescue(player.GetPlayerID(), now) == null)
		{
			StopRescueLoop();
			return;
		}
		// Progress packets and changes to the helper count must not restart the clip.
		if (!rescueAudio || !rescueAudio.loop) PlayRescueCue(false);
	}

	private static AudioSource CreateAudio(Player player, string name)
	{
		var obj = new GameObject(name);
		obj.transform.SetParent(player.transform, false);
		var source = obj.AddComponent<AudioSource>();
		source.playOnAwake = false;
		source.spatialBlend = 0;
		global::LongshipUpgrades.PrefabAudio.Register(obj);
		return source;
	}

	private static void PlayCall(Player player)
	{
		if (Settings.Dedicated || !Settings.Ready || !player || player != Player.m_localPlayer) return;
		// The server limits the audience. Keep the horn audible at the edge of
		// that range and independent of StopRescueLoop and the completion sound.
		if (!callAudio) callAudio = CreateAudio(player, "AllInOne.Rescue.Call");
		if (!callAudio.outputAudioMixerGroup) return;
		var clip = EmbeddedSound.Get("AllInOne.Rescue.call.wav");
		if (clip) callAudio.PlayOneShot(clip);
	}

	private static void PlayRescueCue(bool success)
	{
		if (Settings.Dedicated || !owner || owner != Player.m_localPlayer) return;
		if (success) StopRescueLoop();
		if (!rescueAudio) rescueAudio = CreateAudio(owner, "AllInOne.Rescue");
		if (!rescueAudio.outputAudioMixerGroup) return;
		var clip = EmbeddedSound.Get(success ? "AllInOne.Rescue.revived.wav" : "AllInOne.Rescue.start.wav");
		if (!clip) return;
		if (success) rescueAudio.PlayOneShot(clip);
		else
		{
			rescueAudio.clip = clip;
			rescueAudio.loop = true;
			rescueAudio.Play();
		}
	}

	private static void ResetFeedback()
	{
		RescueMarker.DisposeCenter();
		woundedUntil = 0;
		StopRescueLoop();
		if (woundIcon) Object.Destroy(woundIcon);
		if (rescueAudio) Object.Destroy(rescueAudio.gameObject);
		if (callAudio) Object.Destroy(callAudio.gameObject);
		woundIcon = null;
		rescueAudio = callAudio = null;
	}
}
