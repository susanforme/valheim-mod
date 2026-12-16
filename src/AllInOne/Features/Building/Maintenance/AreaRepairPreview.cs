using UnityEngine;

namespace AllInOne;

internal static class AreaRepairPreview
{
	private static RangeDrawing ring;
	private static float drawnRadius;
	private static Vector3 lastCenter;
	private static bool visible;

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		float radius = AllInOnePlugin.AreaRepairRadius.Value;
		if (!Settings.Ready || !PeerSession.Current || !(radius > 0) || !player || !player.InPlaceMode() ||
			!Patch_Player_Repair_Area.IsAreaRepair(player, player.RightItem) || Hud.IsPieceSelectionVisible() ||
			GameplayWindows.AnyOpen || player.IsDead() || player.IsTeleporting())
		{
			if (visible) ring.Hide();
			visible = false;
			return;
		}

		if (ring == null)
		{
			var shader = Shader.Find("Sprites/Default");
			if (!shader) return;
			ring = new RangeDrawing(shader, "AllInOne.AreaRepair");
		}
		// Build once in local space. Aiming moves only the transform, with no
		// piece queries, permission checks, terrain probes or mesh uploads.
		if (radius != drawnRadius)
		{
			ring.Begin();
			ring.Arc(new RangeCircle(0, 0, radius, 0), 0, RangeCircle.Turn, new Color(1f, .83f, .47f, .65f), false);
			ring.Commit();
			drawnRadius = radius;
		}
		var center = Patch_Player_Repair_Area.Center(player);
		if (visible && lastCenter == center) return;
		ring.ShowAt(center);
		lastCenter = center;
		visible = true;
	}

	internal static void Reset()
	{
		ring?.Destroy();
		ring = null;
		drawnRadius = 0;
		visible = false;
	}
}
