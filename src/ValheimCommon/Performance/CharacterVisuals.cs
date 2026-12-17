using System;
using HarmonyLib;
using UnityEngine;

namespace ValheimCommon.Performance;

// Valheim fills these references in Awake. Never retain a player or animator here.
internal static class CharacterVisuals
{
    private static readonly AccessTools.FieldRef<CharacterAnimEvent, Character> EventCharacter;
    private static readonly AccessTools.FieldRef<Character, Animator> CharacterAnimator;

    static CharacterVisuals()
    {
        try
        {
            EventCharacter = AccessTools.FieldRefAccess<CharacterAnimEvent, Character>("m_character");
            CharacterAnimator = AccessTools.FieldRefAccess<Character, Animator>("m_animator");
        }
        catch (Exception)
        {
            // Unknown game build. Fall back to the original component lookups.
        }
    }

    internal static Player ResolveEventPlayer(CharacterAnimEvent events)
    {
        if (EventCharacter != null && EventCharacter(events) is Player player && player != null &&
            player.gameObject.activeInHierarchy && events.transform.IsChildOf(player.transform))
            return player;
        return events.GetComponentInParent<Player>();
    }

    internal static Animator ResolveAnimator(Player player)
    {
        Animator animator = CharacterAnimator != null ? CharacterAnimator(player) : null;
        if (animator != null && animator.gameObject.activeInHierarchy && animator.transform.IsChildOf(player.transform))
            return animator;
        return player.GetComponentInChildren<Animator>();
    }
}
