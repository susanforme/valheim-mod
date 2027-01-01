using HarmonyLib;
using UnityEngine;

namespace ValheimWorks;

[HarmonyPatch]
internal static class DevicePlacement
{
    // WearNTear expands its bounds by 15 cm per face. Keep the feet inside that margin.
    private static readonly int Supports = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
    private static readonly int Pieces = LayerMask.GetMask("piece");
    private const float LossDelay = 3f;
    internal static System.Func<bool> GroundOnly;

    // TryPlacePiece calls UpdatePlacementGhost again before consuming materials.
    [HarmonyPostfix, HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
    [HarmonyPriority(Priority.Last), HarmonyAfter("Anonymous.AllInOne")]
    private static void ValheimWorks_CheckFooting(GameObject ___m_placementGhost, ref Player.PlacementStatus ___m_placementStatus)
    {
        var ghost = ___m_placementGhost;
        if (___m_placementStatus != Player.PlacementStatus.Valid || !ghost ||
            !ghost.TryGetComponent(out WorkDevice device)) return;
        // When connected, AllInOne has already checked the exact feet, clearance and slope.
        if (Plugin.Ready && (device is not RepairBench || Plugin.RepairEnabled) && (GroundOnly?.Invoke() == true ||
            Supported(device, ghost.GetComponent<WearNTear>()) && Clear(device))) return;
        ___m_placementStatus = Player.PlacementStatus.Invalid;
        ghost.GetComponent<Piece>().SetInvalidPlacementHeightlight(true);
    }

    // Vanilla checks HaveSupport both inside UpdateSupport and immediately before
    // applying fatal wear. Never count calls as separate failures or cache a failed scan.
    [HarmonyPostfix, HarmonyPatch(typeof(WearNTear), "HaveSupport")]
    [HarmonyPriority(Priority.Last)]
    private static void ValheimWorks_RecheckSupport(WearNTear __instance, ref bool __result)
    {
        if (!__instance.TryGetComponent(out WorkDevice device)) return;
        var view = __instance.m_nview;
        if (__result || GroundOnly?.Invoke() == true || !view || !view.IsValid() || !view.IsOwner())
        {
            device.UnsupportedSince = -1f;
            return;
        }

        __instance.ClearCachedSupport();
        var revision = view.GetZDO().OwnerRevision;
        float now = Time.time;
        if (device.UnsupportedSince < 0f || device.SupportOwnerRevision != revision)
        {
            device.SupportOwnerRevision = revision;
            device.UnsupportedSince = now;
        }
        // Let neighbours finish loading or changing owners. If the vanilla scan still
        // fails, recheck the actual base before allowing vanilla structural damage.
        if (now - device.UnsupportedSince < LossDelay) __result = true;
        else if (Supported(device, __instance))
        {
            device.UnsupportedSince = -1f;
            __result = true;
        }
    }

    // Grid snapping can move the ghost after vanilla's clipping check. Also catch thin
    // walls (vanilla allows 20 cm penetration), while leaving room for flush neighbours.
    private static bool Clear(WorkDevice device)
    {
        foreach (var box in device.Volumes)
        {
            var tr = box.transform;
            if (Physics.CheckBox(tr.TransformPoint(box.center), box.size * .5f - Vector3.one * .025f,
                tr.rotation, Pieces, QueryTriggerInteraction.Ignore)) return false;
        }
        return true;
    }

    private static bool Supported(WorkDevice device, WearNTear wear)
    {
        var root = device.transform;
        if (root.up.y < .999f) return false;
        var feet = device.Feet;
        var center = wear.GetCOM();
        wear.GetMaterialProperties(out _, out float minimum, out float horizontal, out float vertical);
        bool carries = false;
        for (int x = -1; x <= 1; x++)
        for (int z = -1; z <= 1; z++)
        {
            // Start inside the solid base on a built device. Unity rays ignore their
            // enclosing collider. Reject any other machine part hit below the ray.
            Vector3 origin = root.TransformPoint(new Vector3(x * feet.x, .22f, z * feet.y));
            if (!Physics.Raycast(origin, Vector3.down, out var hit, .34f, Supports, QueryTriggerInteraction.Ignore) ||
                hit.normal.y < .8f || hit.rigidbody) return false;
            var floor = hit.collider.GetComponentInParent<WearNTear>();
            if (!floor) { carries = true; continue; }
            if (!floor.m_supports || floor.TryGetComponent<WorkDevice>(out _)) return false;
            // GetSupport returns maximum for an unowned or invalid piece. During reload
            // the local value also starts at maximum, even on a previously weak floor.
            var view = floor.m_nview;
            if (!view || !view.IsValid() || !view.HasOwner()) return false;
            float strength = floor.GetSupport();
            strength = Mathf.Min(strength, view.GetZDO().GetFloat(ZDOVars.s_support, strength));
            if (!(strength > 0) || strength < floor.GetMinSupport()) return false;
            if (carries) continue;

            // Match WearNTear.UpdateSupport for a single contact. Don't depend on
            // extra strength from pairs of opposing contacts or a nearby wall.
            float distance = Vector3.Distance(center, floor.GetCOM()) + .1f;
            if (!wear.m_forceCorrectCOMCalculation)
                distance = Mathf.Min(distance, Vector3.Distance(center, floor.transform.position) + .1f);
            float loss = horizontal;
            if (strength - horizontal * distance * strength < minimum)
            {
                var direction = (WearNTear.FindSupportPoint(center, floor, hit.collider) - center).normalized;
                if (direction.y < 0f)
                    loss = Mathf.Lerp(horizontal, vertical, Mathf.Acos(1f + direction.y) / (Mathf.PI / 2f));
            }
            carries = strength - loss * distance * strength >= minimum;
        }
        return carries;
    }
}
