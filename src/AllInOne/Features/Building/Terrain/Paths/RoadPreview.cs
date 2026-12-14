using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.TerrainTools;

internal sealed class RoadPreview
{
	internal static readonly Color RoadColor = new Color(0.45f, 1f, 0.55f, 0.75f);

	internal static readonly Color WaterColor = new Color(0.35f, 0.7f, 1f, 0.8f);

	private static readonly Color InvalidColor = new Color(1f, 0.35f, 0.3f, 0.75f);

	private static readonly Color BuildColor = new Color(1f, 0.85f, 0.3f, 0.85f);

	private const float LineHeight = 0.2f;

	private const float PoleHeight = 1.5f;

	private const float LabelHeight = 1.75f;

	private readonly GameObject root;

	private readonly Material material;

	private readonly List<LineRenderer> poles = new List<LineRenderer>();

	private readonly LineRenderer centreLine;

	private readonly LineRenderer outline;

	private readonly LineRenderer shoulderOutline;

	private readonly LineRenderer outlineRight;

	private readonly LineRenderer shoulderOutlineRight;

	private readonly Transform label;

	private readonly TextMesh labelText;

	private readonly List<Vector3> scratch = new List<Vector3>();

	private readonly Color validColor;

	public bool IsUsable { get; }

	public RoadPreview()
		: this(RoadColor)
	{
	}

	public RoadPreview(Color valid)
	{
		validColor = valid;
		material = RampPreview.CreateMaterial();
		if (!(material == null))
		{
			root = new GameObject("MyDirtyHoe_RoadPreview");
			Object.DontDestroyOnLoad(root);
			centreLine = CreateLine("CentreLine", 0.04f, loop: false);
			outline = CreateLine("Outline", 0.055f, loop: true);
			shoulderOutline = CreateLine("ShoulderOutline", 0.03f, loop: true);
			outlineRight = CreateLine("OutlineRight", 0.055f, loop: true);
			shoulderOutlineRight = CreateLine("ShoulderOutlineRight", 0.03f, loop: true);
			labelText = CreateLabel(out label);
			Hide();
			IsUsable = true;
		}
	}

	public void Hide()
	{
		if (root != null)
		{
			root.SetActive(value: false);
		}
	}

	public void Dispose()
	{
		if (root != null)
		{
			Object.Destroy(root);
		}
		if (material != null)
		{
			Object.Destroy(material);
		}
	}

	public void Show(RoadShape shape, IList<Vector3> waypoints, bool valid, bool readyToBuild, string customLabel = null, string buildText = null)
	{
		if (!IsUsable)
		{
			return;
		}
		root.SetActive(value: true);
		Color color = (readyToBuild ? BuildColor : (valid ? validColor : InvalidColor));
		Color color2 = new Color(color.r, color.g, color.b, 0.4f);
		while (poles.Count < waypoints.Count)
		{
			poles.Add(CreateLine("Pole" + poles.Count, 0.06f, loop: false));
		}
		for (int i = 0; i < poles.Count; i++)
		{
			poles[i].enabled = i < waypoints.Count;
			if (i < waypoints.Count)
			{
				SetLine(poles[i], color, waypoints[i], waypoints[i] + Vector3.up * 1.5f);
			}
		}
		bool flag = shape != null && shape.Points.Count >= 2;
		centreLine.enabled = flag;
		outline.enabled = flag;
		shoulderOutline.enabled = flag && shape.Shoulder > 0.01f;
		outlineRight.enabled = flag && shape.Closed;
		shoulderOutlineRight.enabled = shoulderOutline.enabled && shape.Closed;
		if (flag)
		{
			scratch.Clear();
			foreach (Vector3 point in shape.Points)
			{
				scratch.Add(point + Vector3.up * 0.2f);
			}
			SetLine(centreLine, color, scratch);
			if (shape.Closed)
			{
				SetSide(outline, shape, shape.HalfWidth, color);
				SetSide(outlineRight, shape, 0f - shape.HalfWidth, color);
				if (shoulderOutline.enabled)
				{
					SetSide(shoulderOutline, shape, shape.HalfWidth + shape.Shoulder, color2);
					SetSide(shoulderOutlineRight, shape, 0f - (shape.HalfWidth + shape.Shoulder), color2);
				}
			}
			else
			{
				SetOutline(outline, shape, shape.HalfWidth, color);
				if (shoulderOutline.enabled)
				{
					SetOutline(shoulderOutline, shape, shape.HalfWidth + shape.Shoulder, color2);
				}
			}
		}
		Vector3 foot = waypoints[waypoints.Count - 1];
		string text = customLabel ?? (flag
			? Loc.T("road.dimensions", shape.Length, shape.Width, shape.SlopeDegrees)
			: shape != null ? Loc.T("road.width", shape.Width) : string.Empty);
		if (readyToBuild)
		{
			text = text + "\n" + (buildText ?? RampText.Get("road_label_build"));
		}
		SetLabel(foot, text, color);
	}

	private void SetOutline(LineRenderer line, RoadShape shape, float across, Color color)
	{
		scratch.Clear();
		for (int i = 0; i < shape.Points.Count; i++)
		{
			scratch.Add(shape.Points[i] + shape.LeftNormal(i) * across + Vector3.up * 0.2f);
		}
		for (int num = shape.Points.Count - 1; num >= 0; num--)
		{
			scratch.Add(shape.Points[num] - shape.LeftNormal(num) * across + Vector3.up * 0.2f);
		}
		SetLine(line, color, scratch);
	}

	private void SetSide(LineRenderer line, RoadShape shape, float across, Color color)
	{
		scratch.Clear();
		for (int i = 0; i < shape.Points.Count - 1; i++)
		{
			scratch.Add(shape.Points[i] + shape.LeftNormal(i) * across + Vector3.up * 0.2f);
		}
		SetLine(line, color, scratch);
	}

	private void SetLabel(Vector3 foot, string text, Color color)
	{
		labelText.text = text;
		labelText.color = color;
		label.position = foot + Vector3.up * 1.75f;
		RampPreview.FaceCamera(label);
	}

	private TextMesh CreateLabel(out Transform labelTransform)
	{
		GameObject gameObject = new GameObject("RoadLabel");
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		TextMesh textMesh = gameObject.AddComponent<TextMesh>();
		textMesh.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		textMesh.characterSize = 0.12f;
		textMesh.fontSize = 64;
		textMesh.anchor = TextAnchor.MiddleCenter;
		textMesh.alignment = TextAlignment.Center;
		MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
		component.sharedMaterial = textMesh.font.material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		labelTransform = gameObject.transform;
		return textMesh;
	}

	private LineRenderer CreateLine(string name, float width, bool loop)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.sharedMaterial = material;
		lineRenderer.useWorldSpace = true;
		lineRenderer.loop = loop;
		lineRenderer.widthMultiplier = width;
		lineRenderer.numCapVertices = 2;
		lineRenderer.numCornerVertices = 2;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.alignment = LineAlignment.View;
		return lineRenderer;
	}

	private static void SetLine(LineRenderer line, Color color, params Vector3[] points)
	{
		line.positionCount = points.Length;
		line.SetPositions(points);
		line.startColor = color;
		line.endColor = color;
	}

	private static void SetLine(LineRenderer line, Color color, List<Vector3> points)
	{
		line.positionCount = points.Count;
		for (int i = 0; i < points.Count; i++)
		{
			line.SetPosition(i, points[i]);
		}
		line.startColor = color;
		line.endColor = color;
	}
}
