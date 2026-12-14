using System;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Logistics;

// Cart handling and unload feedback adapted from ZenDragon's ZenDistributor.
[HarmonyPatch]
internal static class CargoExtras
{
	private const string Section = "Logistics";
	private static readonly int CartPrefab = "Cart".GetStableHashCode();
	private static ConfigEntry<bool> snap, flipped;
	private static ConfigEntry<int> massCeiling;
	private static ConfigEntry<float> distance, highlightSeconds;
	private static ConfigEntry<string> assistEffects;
	private static string cachedEffects;
	private static int[] effectHashes = Array.Empty<int>();

	internal static void Bind()
	{
		var group = Loc.T("logistics.group");
		massCeiling = Settings.Module(Section, "Cart mass ceiling", 100, group, Loc.T("logistics.cart.mass"),
			Loc.T("logistics.cart.mass.help"), range: new AcceptableValueRange<int>(0, 1000));
		assistEffects = Settings.Module(Section, "Cart assist effects", "Potion_strength", group,
			Loc.T("logistics.cart.effects"), Loc.T("logistics.cart.effects.help"));
		snap = Settings.Module(Section, "Cart easy attachment", true, group,
			Loc.T("logistics.cart.snap"), Loc.T("logistics.cart.snap.help"));
		distance = Settings.Module(Section, "Cart attachment distance", 7f, group, Loc.T("logistics.cart.distance"),
			Loc.T("logistics.cart.distance.help"), range: new AcceptableValueRange<float>(1f, 10f));
		flipped = Settings.Module(Section, "Cart allow upside down", true, group,
			Loc.T("logistics.cart.flipped"), Loc.T("logistics.cart.flipped.help"));
		highlightSeconds = Settings.Module(Section, "Unload highlight duration", 5f, group,
			Loc.T("logistics.cart.highlight"), Loc.T("logistics.cart.highlight.help"), local: true,
			range: new AcceptableValueRange<float>(0f, 30f));
	}

	internal static void Highlight(ZDOID id)
	{
		if (Settings.Dedicated || !LogisticsModule.CargoEnabled || !ZNetScene.instance || highlightSeconds.Value <= 0) return;
		var obj = ZNetScene.instance.FindInstance(id);
		if (!obj) return;
		var wear = obj.GetComponentInChildren<WearNTear>(true);
		if (wear && wear.isActiveAndEnabled && (wear.m_oldMaterials == null || wear.IsInvoking(nameof(WearNTear.ResetHighlight))))
			PlanBuild.Extensions.Highlight(wear, new Color(.28f, .95f, .57f), highlightSeconds.Value);
	}

	private static bool OwnedCart(Vagon cart) => Settings.Ready && cart.m_nview && cart.m_nview.IsValid() &&
		cart.m_nview.IsOwner() && cart.m_nview.GetZDO().GetPrefab() == CartPrefab && cart.m_container;

	private static bool Assisted(Player puller)
	{
		if (!puller || !puller.m_nview || !puller.m_nview.IsValid() || !puller.m_nview.IsOwner()) return false;
		if (cachedEffects != assistEffects.Value)
		{
			cachedEffects = assistEffects.Value;
			effectHashes = (cachedEffects ?? "").Split(',', ';').Select(id => id.Trim()).Where(id => id.Length != 0)
				.Select(id => id.GetStableHashCode()).ToArray();
		}
		var effects = puller.GetSEMan();
		if (effects == null) return false;
		foreach (int hash in effectHashes)
			if (effects.HaveStatusEffect(hash)) return true;
		return false;
	}

	// Vanilla recomputes mass from inventory weight periodically. Apply the ceiling
	// after the hauling skill, without changing the actual inventory or prefab.
	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Vagon), nameof(Vagon.SetMass))]
	private static void LimitMass(Vagon __instance, ref float mass)
	{
		if (!OwnedCart(__instance) || massCeiling.Value <= 0) return;
		int limit = massCeiling.Value;
		var joint = __instance.m_attachJoin;
		if (joint && joint.connectedBody && Assisted(joint.connectedBody.GetComponent<Player>()))
			limit = Mathf.Clamp(limit / 3, 1, 35);
		mass = Mathf.Min(mass, limit);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Vagon), nameof(Vagon.CanAttach))]
	private static void Attach(Vagon __instance, GameObject go, ref bool __result)
	{
		if (!OwnedCart(__instance) || !snap.Value || !go || !go.TryGetComponent<Player>(out var player) ||
			!player.m_nview || !player.m_nview.IsValid() || !player.m_nview.IsOwner()) return;
		// Only handle vanilla player interaction or a live joint. Do not alter the
		// portal module's checks when restoring a hitch after teleportation.
		bool attached = __instance.m_attachJoin && __instance.m_attachedObject == go;
		if (!attached && __instance.m_useRequester != player) return;
		if (player.IsDead() || player.IsTeleporting() || player.InDodge() || player.IsBlocking() ||
			player.InAttack() || player.IsCrouching() || player.InEmote() || player.IsDrawingBow() ||
			!Settings.Dedicated && ZInput.IsGamepadActive() && ZInput.GetButtonDown("JoyButtonB"))
		{
			__result = false;
			return;
		}
		var record = __instance.m_nview.GetZDO();
		if (!attached && (LogisticsModule.Reserved(record) || Vehicles.VehicleAuthority.IsReserved(record.m_uid) ||
			ContainerScanner.IsOpen(__instance.m_container) ||
			!LogisticsModule.ServerAccess(__instance.m_container, player.GetPlayerID())))
		{
			__result = false;
			return;
		}
		var offset = player.transform.position - __instance.transform.position;
		var front = __instance.m_attachPoint.position - __instance.transform.position;
		__result = (flipped.Value || __instance.transform.up.y >= .1f) &&
			offset.sqrMagnitude < distance.Value * distance.Value &&
			(__result || attached || front.x * offset.x + front.z * offset.z > 0f);
	}
}
