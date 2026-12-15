// Adapted from VikingOarsmen's CrewHud and CrewHudArt, Paulo Fabene (MIT).
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Sailing;

internal static partial class RowingCrew
{
	private static readonly Dictionary<string, Texture2D> Images = new();
	private static readonly List<Player> Aboard = new();
	private static GUIStyle label;
	private static string language;
	private static bool sternUp;

	private static Texture2D Art(string name)
	{
		if (Images.TryGetValue(name, out var image)) return image;
		using var stream = typeof(RowingCrew).Assembly.GetManifestResourceStream("AllInOne.Sailing.VikingOarsmen.Textures." + name + ".png");
		if (stream == null) return Texture2D.whiteTexture;
		using var reader = new BinaryReader(stream);
		image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
		UiImages.LoadImage(image, reader.ReadBytes((int)stream.Length));
		Images[name] = image;
		return image;
	}

	internal static void Reset()
	{
		foreach (var image in Images.Values) if (image) Object.Destroy(image);
		Images.Clear();
		Aboard.Clear();
		sternUp = false;
		StopSounds();
	}

	private static (string Image, float Width, float Length, float Offset) Shape(Ship ship)
	{
		if (ShipyardHull.Enabled && ShipyardHull.Find(ship.m_nview.GetZDO().GetPrefab()) is { } hull) return hull.Shape;
		return Utils.GetPrefabName(ship.gameObject) switch
		{
			"Raft" => ("ship_raft", 7.2f, 7.2f, 0f),
			"Karve" => ("ship_karve", 3.9f, 12.61f, .035f),
			"VikingShip_Ashlands" => ("ship_drakkar", 13.2f, 38.6f, .5f),
			"VikingShip" or "Trailership" => ("ship_longship", 6.7f, 24.4f, 0f),
			_ when ship.m_floatCollider => ("ship_longship", Mathf.Max(.5f, ship.m_floatCollider.size.x),
				Mathf.Max(.5f, ship.m_floatCollider.size.z), ship.m_floatCollider.center.z),
			_ => ("ship_longship", 6.7f, 24.4f, 0f)
		};
	}

	internal static void Draw()
	{
		if (!Settings.Ready || Settings.Dedicated || !hud.Value || !SailingModule.RowEnabled.Value || !ZNet.instance ||
			Event.current.type != EventType.Repaint || !Hud.instance || !Hud.instance.IsVisible() ||
			GameplayWindows.AnyOpen || InventoryGui.IsVisible() || Menu.IsVisible()) return;
		var local = Player.m_localPlayer;
		if (!local || local.IsDead() || local.IsTeleporting()) return;
		bool seated = Oars.TryGetSeat(local, out var ship, out _);
		if (!seated) ship = local.GetControlledShip();
		if (!ship) ship = local.GetStandingOnShip();
		if (!ship || !ship.m_nview || !ship.m_nview.IsValid()) return;
		int count = RowVisuals.Count(ship);
		if (!seated && count == 0) return;
		var id = ship.m_nview.GetZDO().m_uid;
		Aboard.Clear();
		foreach (var player in Player.GetAllPlayers())
			if (player && !player.IsDead() && (player == local || ship.IsPlayerInBoat(player) ||
				RowVisuals.Gear(player, id) != 0)) Aboard.Add(player);

		var camera = Utils.GetMainCamera();
		if (camera)
		{
			float direction = Vector3.Dot(camera.transform.forward, ship.transform.forward);
			sternUp = direction < -.2f || sternUp && direction < .2f;
		}
		GameplayWindows.EnsureStyles();
		if (label == null || language != Loc.CurrentLanguage)
		{
			language = Loc.CurrentLanguage;
			label = new GUIStyle(GameplayWindows.LabelStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
			label.normal.textColor = new Color(.23f, .13f, .05f);
		}
		var oldColor = GUI.color;
		var matrix = GUI.matrix;
		try
		{
			float y = Mathf.Max(4f, (UiScale.Height - 340f) * .5f);
			GUI.color = Color.white;
			if (seated && camera && !ShipPhysics.Anchored(ship.m_nview.GetZDO()))
				DrawGear(local, ship, camera, SailingModule.SelectedGear);
			GUI.DrawTexture(new Rect(20, y, 180, 340), Art("frame"));
			DrawCount(37, y, "icon_crew", Loc.T("rowing.people"), Aboard.Count);
			DrawCount(113, y, "icon_oar", Loc.T("rowing.rowers"), count);
			GUI.Label(new Rect(30, y + 56, 160, 18), sternUp ? Loc.T("rowing.stern") : Loc.T("rowing.bow"), label);
			GUI.Label(new Rect(30, y + 305, 160, 18), sternUp ? Loc.T("rowing.bow") : Loc.T("rowing.stern"), label);

			Vector2 center = new(110, y + 190);
			if (sternUp) GUIUtility.RotateAroundPivot(180, center);
			var shape = Shape(ship);
			float scale = Mathf.Min(230 / shape.Length, 136 / shape.Width);
			DrawAt(center, shape.Width * scale, shape.Length * scale, shape.Image);
			float size = Mathf.Clamp(scale * 1.6f, 11, 16);
			foreach (var player in Aboard)
			{
				var position = ship.transform.InverseTransformPoint(player.transform.position);
				var spot = center + new Vector2(position.x, shape.Offset - position.z) * scale;
				int gear = RowVisuals.Gear(player, id);
				if (gear != 0)
				{
					var saved = GUI.matrix;
					float angle = Mathf.Sin(Phase(gear) * Mathf.PI * 2) * (gear < 0 ? -30 : 30);
					GUIUtility.RotateAroundPivot(position.x < 0 ? 180 - angle : angle, spot);
					GUI.DrawTexture(new Rect(spot.x, spot.y - size * .19f, size * 2, size * .38f), Art("oar"));
					GUI.matrix = saved;
				}
				GUI.color = gear switch
				{
					-1 => new Color(1, .55f, .15f),
					1 => new Color(.45f, .85f, .4f),
					2 => new Color(1, .9f, .3f),
					3 => new Color(.95f, .3f, .25f),
					_ => Color.gray
				};
				DrawAt(spot, size, size, "token");
				GUI.color = Color.white;
				DrawAt(spot, size, size, "helmet");
				if (player == local) DrawAt(spot, size * 1.5f, size * 1.5f, "self_ring");
			}
		}
		finally { GUI.matrix = matrix; GUI.color = oldColor; Aboard.Clear(); }
	}

	private static void DrawGear(Player player, Ship ship, Camera camera, int gear)
	{
		// Project the wheel and individual helm chevrons beside the actual bench.
		// Read the vanilla sprites without activating or moving the helm controls.
		var controls = Hud.instance;
		if (!controls.m_shipRudderIcon || !controls.m_rudderSlow) return;
		float side = ship.transform.InverseTransformPoint(player.transform.position).x < 0 ? -1 : 1;
		var point = player.transform.position + ship.transform.right * (side * .85f) + ship.transform.up * .9f;
		var screen = camera.WorldToScreenPoint(point);
		if (screen.z <= 0) return;
		Vector2 center = new(screen.x / UiScale.Current, UiScale.Height - screen.y / UiScale.Current);
		DrawSprite(controls.m_shipRudderIcon.GetComponent<Image>(), center, 28);
		if (gear == 0) return;
		var arrow = controls.m_rudderSlow.GetComponentInChildren<Image>(true);
		var matrix = GUI.matrix;
		if (gear < 0) GUIUtility.RotateAroundPivot(180, center);
		for (int i = 0; i < Mathf.Abs(gear); i++) DrawSprite(arrow, center - Vector2.up * (21 + 8 * i), 16);
		GUI.matrix = matrix;
	}

	private static void DrawSprite(Image image, Vector2 center, float size)
	{
		if (!image || !image.sprite || !image.sprite.texture) return;
		var sprite = image.sprite;
		var texture = sprite.texture;
		var rect = sprite.textureRect;
		float height = size * rect.height / Mathf.Max(1f, rect.width);
		GUI.DrawTextureWithTexCoords(new Rect(center.x - size / 2, center.y - height / 2, size, height), texture,
			new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
	}

	private static void DrawAt(Vector2 center, float w, float h, string image) =>
		GUI.DrawTexture(new Rect(center.x - w / 2, center.y - h / 2, w, h), Art(image));

	private static void DrawCount(float x, float y, string icon, string text, int count)
	{
		GUI.DrawTexture(new Rect(x + 6, y + 18, 18, 18), Art(icon));
		GUI.Label(new Rect(x + 27, y + 12, 45, 30), count.ToString(), label);
		GUI.Label(new Rect(x, y + 29, 70, 17), text, label);
	}
}
