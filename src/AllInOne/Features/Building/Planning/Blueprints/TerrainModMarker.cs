using System;
using System.Globalization;
using System.Text;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild.Blueprints;

internal class TerrainModMarker : MonoBehaviour, Interactable, Hoverable
{
	private const string ShapeProperty = AllInOne.SaveKeys.MarkerShape;

	private const string RadiusProperty = AllInOne.SaveKeys.MarkerRadius;

	private const string RotationProperty = AllInOne.SaveKeys.MarkerRotation;

	private const string SmoothProperty = AllInOne.SaveKeys.MarkerSmooth;

	private const string PaintProperty = AllInOne.SaveKeys.MarkerPaint;

	private ZNetView ZNetView;

	private ShapedProjector Projector;

	private uint LastDataRevision = uint.MaxValue;

	public void Awake()
	{
		if (ZNetView.m_forceDisableInit)
		{
			UnityEngine.Object.Destroy(this);
			return;
		}
		ZNetView = GetComponent<ZNetView>();
		if (!ZNetView || !ZNetView.IsValid()) return;
		Projector = GetComponent<ShapedProjector>();
		if (!AllInOne.Settings.Dedicated) Projector.Enable();
		if (!ZNetView.IsOwner()) return;
		if (string.IsNullOrEmpty(GetProperty(ShapeProperty)))
		{
			SetProperty(ShapeProperty, "circle");
		}
		if (string.IsNullOrEmpty(GetProperty(RadiusProperty)))
		{
			SetProperty(RadiusProperty, "3");
		}
		if (string.IsNullOrEmpty(GetProperty(RotationProperty)))
		{
			SetProperty(RotationProperty, "0");
		}
		if (string.IsNullOrEmpty(GetProperty(SmoothProperty)))
		{
			SetProperty(SmoothProperty, "0.3");
		}
	}

	public string GetProperty(string property)
	{
		if (!ZNetView.IsValid())
		{
			return null;
		}
		return ZNetView.GetZDO().GetString(property);
	}

	public void SetProperty(string property, string value)
	{
		if (ZNetView.IsOwner())
		{
			ZNetView.GetZDO().Set(property, value);
		}
	}

	public void Update()
	{
		if (!AllInOne.Settings.Dedicated && (bool)ZNetView && ZNetView.IsValid())
		{
			uint dataRevision = ZNetView.GetZDO().DataRevision;
			if (LastDataRevision != dataRevision)
			{
				LastDataRevision = dataRevision;
				ApplyProjectorProperties();
			}
		}
	}

	private void ApplyProjectorProperties()
	{
		if (float.TryParse(GetProperty(RadiusProperty), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			Projector.SetRadius(result);
		}
		if (int.TryParse(GetProperty(RotationProperty), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
		{
			Projector.SetRotation(result2);
		}
		string property = GetProperty(ShapeProperty);
		if (string.Equals(property, "circle", StringComparison.OrdinalIgnoreCase))
		{
			Projector.SetShape(ShapedProjector.ProjectorShape.Circle);
		}
		else if (string.Equals(property, "square", StringComparison.OrdinalIgnoreCase))
		{
			Projector.SetShape(ShapedProjector.ProjectorShape.Square);
		}
	}

	public string GetHoverName()
	{
		return Loc.T("TerrainModMarker.Terrain_modification_marker");
	}

	public string GetHoverText()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("[<color=yellow><b>$KEY_Use</b></color>] $hud_terrainmod_interact\n");
		stringBuilder.Append("$gui_terrainmod_shape: " + TerrainModGUI.Label(GetProperty(ShapeProperty)) + " \n");
		stringBuilder.Append("$gui_terrainmod_radius: " + GetProperty(RadiusProperty) + "\n");
		stringBuilder.Append("$gui_terrainmod_rotation: " + GetProperty(RotationProperty) + "\n");
		stringBuilder.Append("$gui_terrainmod_smooth: " + GetProperty(SmoothProperty) + "\n");
		stringBuilder.Append("$gui_terrainmod_paint: " + TerrainModGUI.Label(GetProperty(PaintProperty)) + "\n");
		return Localization.instance.Localize(stringBuilder.ToString());
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (!(user is Player) || !PlanAuthority.Terrain)
		{
			return false;
		}
		TerrainModGUI.Instance.Show(GetProperty(ShapeProperty), GetProperty(RadiusProperty), GetProperty(RotationProperty), GetProperty(SmoothProperty), GetProperty(PaintProperty), delegate(string shape, string radius, string rotation, string smooth, string paint)
		{
			if (!float.TryParse(radius, NumberStyles.Float, CultureInfo.InvariantCulture, out var r) || !(r > 0 && r <= 100) ||
				!float.TryParse(smooth, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) || !(s >= 0 && s <= 1) ||
				!int.TryParse(rotation, out _)) return;
			PlanAuthority.Interact(PlanAction.Marker, ZNetView, () =>
			{
				if (!PlanAuthority.Terrain || !ZNetView || !ZNetView.IsValid()) return;
				SetProperty(ShapeProperty, shape.ToLowerInvariant());
				SetProperty(RadiusProperty, radius);
				SetProperty(RotationProperty, rotation);
				SetProperty(SmoothProperty, smooth);
				SetProperty(PaintProperty, paint.Equals("none", StringComparison.OrdinalIgnoreCase) ? "" : paint);
			});
		}, delegate
		{
		});
		return true;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}
}
