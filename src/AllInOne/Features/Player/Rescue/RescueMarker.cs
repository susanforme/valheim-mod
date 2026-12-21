using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AllInOne.RescueSettings;
using Object = UnityEngine.Object;

namespace AllInOne;

internal static partial class TeamRevival
{
	// These are HUD children, never map pins. No save, map sharing, discovery,
	// compass or portal interaction code sees a rescue as a permanent waypoint.
	private sealed class RescueMarker
	{
		private static readonly Color Gold = new Color32(255, 207, 125, 255);
		private static readonly Color Bronze = new Color32(137, 96, 47, 255);
		private static readonly Color Blood = new Color32(255, 101, 73, 255);
		private static readonly Color Aid = new Color32(126, 225, 132, 255);
		private static readonly Color Shade = new Color32(22, 14, 9, 222);
		private static readonly List<Vector2> Placed = new();
		private RectTransform world, mapPin;
		private Image icon, arrow, fill, mapIcon, pulse, mapFill;
		private TMP_Text title, status, caption;
		private float nextText;
		private bool large;

		internal static void BeginFrame() => Placed.Clear();

		internal void Dispose()
		{
			if (world) Object.Destroy(world.gameObject);
			if (mapPin) Object.Destroy(mapPin.gameObject);
		}

		private static RectTransform Rect(string name, Transform parent, float w, float h, float x = 0, float y = 0)
		{
			var go = new GameObject(name, typeof(RectTransform));
			go.layer = parent.gameObject.layer;
			var rect = (RectTransform)go.transform;
			rect.SetParent(parent, false);
			rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
			rect.anchoredPosition = new Vector2(x, y);
			rect.sizeDelta = new Vector2(w, h);
			return rect;
		}

		private static Image Art(RectTransform rect, Color color, Sprite sprite = null)
		{
			var image = rect.gameObject.AddComponent<Image>();
			image.raycastTarget = false;
			image.color = color;
			image.sprite = sprite;
			return image;
		}

		private static TMP_Text Label(RectTransform rect, TMP_Text source, int size, Color color)
		{
			var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
			text.font = source.font;
			text.fontSharedMaterial = source.fontSharedMaterial;
			text.fontSize = size;
			text.enableAutoSizing = true;
			text.fontSizeMin = size * .76f;
			text.fontSizeMax = size;
			text.color = color;
			text.richText = false;
			text.alignment = TextAlignmentOptions.Center;
			text.textWrappingMode = TextWrappingModes.NoWrap;
			text.overflowMode = TextOverflowModes.Ellipsis;
			text.raycastTarget = false;
			return text;
		}

		private static Image Meter(Transform parent, Hud hud, float width, float height, float y)
		{
			var rim = Rect("Bronze", parent, width, height, 0, y);
			Art(rim, Bronze);
			var groove = Rect("Groove", rim, width - 2, height - 2);
			Art(groove, Shade);
			var bar = Rect("Progress", groove, width - 4, height - 4, 1, 0);
			bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0, .5f);
			var sprite = hud.m_actionProgress && hud.m_actionProgress.m_barImage
				? hud.m_actionProgress.m_barImage.sprite : null;
			return Art(bar, Blood, sprite);
		}

		private void Build(Hud hud, Minimap map)
		{
			if (world) Object.Destroy(world.gameObject);
			world = Rect("AllInOne.Rescue", hud.m_rootObject.transform, 208, 58);
			var back = Art(world, Shade);
			if (hud.m_healthPanel && hud.m_healthPanel.TryGetComponent<Image>(out var panel) && panel.sprite)
			{
				back.sprite = panel.sprite;
				back.type = Image.Type.Sliced;
				back.color = new Color(.85f, .78f, .68f, .92f);
			}
			icon = Art(Rect("Ally", world, 21, 21, -87, 12), Blood, map.GetSprite(Minimap.PinType.Player));
			title = Label(Rect("Name", world, 170, 24, 11, 13), hud.m_hoverName, 18, Gold);
			status = Label(Rect("Status", world, 198, 19, 0, -7), hud.m_hoverName, 15, Blood);
			fill = Meter(world, hud, 184, 8, -21);
			var sprite = map.m_smallMarker ? map.m_smallMarker.GetComponent<Image>() : null;
			arrow = Art(Rect("Direction", world, 20, 20), Gold, sprite ? sprite.sprite : map.m_pingIcon);
			nextText = 0;
		}

		private void BuildPin(Hud hud, Minimap map, RectTransform root)
		{
			if (mapPin) Object.Destroy(mapPin.gameObject);
			mapPin = Rect("AllInOne.RescuePin", root, 28, 28);
			mapPin.anchorMin = mapPin.anchorMax = Vector2.zero;
			pulse = Art(Rect("Call", mapPin, 30, 30), Gold, map.m_pingIcon);
			var symbol = map.GetSprite(Minimap.PinType.Player);
			Art(Rect("Shadow", mapPin, 27, 27, 0, -1), Shade, symbol);
			mapIcon = Art(Rect("Ally", mapPin, 23, 23), Blood, symbol);
			mapFill = Meter(mapPin, hud, 34, 6, -15);
			caption = Label(Rect("Status", mapPin, 210, 25, 0, 22), hud.m_hoverName, 17, Gold);
			caption.gameObject.SetActive(large);
			nextText = 0;
		}

		internal void Draw(Hud hud, Camera cam, Vector3 at, View v, int metres)
		{
			var map = Minimap.instance;
			bool ready = hud && hud.m_rootObject && hud.m_hoverName && hud.IsVisible() && map && cam;
			if (!ready)
			{
				if (world) world.gameObject.SetActive(false);
				if (mapPin) mapPin.gameObject.SetActive(false);
				return;
			}
			float now = Time.unscaledTime;
			bool helping = v.Helpers > 0;
			Color color = helping ? Aid : Blood;
			float amount = Mathf.Clamp01(helping ? v.Progress * .01f : (float)v.Seconds / BleedoutSeconds.Value);
			if (!world || world.parent != hud.m_rootObject.transform) Build(hud, map);
			large = map.m_mode == Minimap.MapMode.Large;
			world.gameObject.SetActive(!large);
			if (!large)
			{
				Position(cam, at + Vector3.up * 1.6f);
				icon.color = status.color = fill.color = color;
				icon.rectTransform.localScale = Vector3.one * (now < v.PulseUntil ? 1.15f + .2f * Mathf.Sin(now * 12) : 1);
				fill.rectTransform.localScale = new Vector3(amount, 1, 1);
			}

			var root = large ? map.m_pinRootLarge : map.m_pinRootSmall;
			var image = large ? map.m_mapImageLarge : map.m_mapImageSmall;
			bool visible = !Game.m_noMap && map.m_mode != Minimap.MapMode.None && root && image &&
				root.gameObject.activeInHierarchy && map.IsPointVisible(at, image);
			if (visible)
			{
				if (!mapPin || mapPin.parent != root) BuildPin(hud, map, root);
				map.WorldToMapPoint(at, out float x, out float y);
				mapPin.anchoredPosition = map.MapPointToLocalGuiPos(x, y, image);
				mapIcon.color = mapFill.color = color;
				mapFill.rectTransform.localScale = new Vector3(amount, 1, 1);
				pulse.enabled = now < v.PulseUntil;
				if (pulse.enabled)
				{
					float phase = 1 - Mathf.Repeat((v.PulseUntil - now) / .8f, 1);
					pulse.rectTransform.localScale = Vector3.one * (1 + phase * 1.6f);
					pulse.color = new Color(color.r, color.g, color.b, 1 - phase);
				}
			}
			if (mapPin) mapPin.gameObject.SetActive(visible);

			if (now < nextText) return;
			nextText = now + .1f;
			title.text = Loc.T("rescue.marker.name", v.Name, metres);
			status.text = helping ? Loc.T("rescue.marker.helping", v.Seconds, v.Helpers, v.Progress)
				: Loc.T("rescue.marker.wait", v.Seconds);
			if (visible && large) caption.text = Loc.T("rescue.marker.map", v.Name, v.Seconds, v.Progress);
		}

		private void Position(Camera cam, Vector3 point)
		{
			var root = (RectTransform)world.parent;
			var screen = cam.WorldToScreenPoint(point);
			var canvas = icon.canvas;
			var uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCamera, out var local)) return;
			var delta = local - root.rect.center;
			float x = Mathf.Max(1, root.rect.width * .5f - 127);
			float y = Mathf.Max(1, root.rect.height * .5f - 82);
			if (screen.z <= 0)
			{
				delta = -delta;
				if (delta.sqrMagnitude < 1) delta = Vector2.down;
			}
			float edge = Mathf.Max(Mathf.Abs(delta.x) / x, Mathf.Abs(delta.y) / y);
			arrow.enabled = screen.z <= 0 || edge > 1;
			if (arrow.enabled)
			{
				delta /= Mathf.Max(.0001f, edge);
				var d = delta.normalized;
				arrow.rectTransform.anchoredPosition = new Vector2(d.x * 116, d.y * 42);
				arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
			}
			else if (Mathf.Abs(delta.x) < 130 && Mathf.Abs(delta.y) < 75) delta.y = 80;

			Vector2 pos = delta;
			for (int i = 0; i < Placed.Count; i++)
			{
				if (Mathf.Abs(pos.x - Placed[i].x) >= 212 || Mathf.Abs(pos.y - Placed[i].y) >= 62) continue;
				pos.y = Mathf.Clamp(Placed[i].y + (delta.y > 0 ? -63 : 63), -y, y);
			}
			Placed.Add(pos);
			world.anchoredPosition = pos;
		}
	}
}
