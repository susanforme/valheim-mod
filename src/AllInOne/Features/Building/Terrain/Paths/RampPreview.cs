using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.TerrainTools;

internal sealed class RampPreview
{
	private static readonly Color ValidColor = new Color(0.45f, 1f, 0.55f, 0.75f);

	private static readonly Color InvalidColor = new Color(1f, 0.35f, 0.3f, 0.75f);

	private const float LineHeight = 0.2f;

	private const float PoleHeight = 1.5f;

	private const float LabelHeight = 1.75f;

	private const float LabelScalePerMetre = 0.03f;

	private const float LabelMinScale = 0.1f;

	private const float LabelMaxScale = 0.6f;

	private readonly GameObject root;

	private readonly Material material;

	private readonly LineRenderer startPole;

	private readonly LineRenderer endPole;

	private readonly LineRenderer centreLine;

	private readonly LineRenderer outline;

	private readonly LineRenderer shoulderOutline;

	private readonly Transform endLabel;

	private readonly TextMesh endLabelText;

	public bool IsUsable { get; }

	public RampPreview()
	{
		material = CreateMaterial();
		if (!(material == null))
		{
			root = new GameObject("MyDirtyHoe_RampPreview");
			Object.DontDestroyOnLoad(root);
			startPole = CreateLine("StartPole", 0.06f, loop: false);
			endPole = CreateLine("EndPole", 0.06f, loop: false);
			centreLine = CreateLine("CentreLine", 0.04f, loop: false);
			outline = CreateLine("Outline", 0.055f, loop: true);
			shoulderOutline = CreateLine("ShoulderOutline", 0.03f, loop: true);
			endLabelText = CreateLabel(out endLabel);
			Hide();
			IsUsable = true;
		}
	}

	internal static Material CreateMaterial()
	{
		Shader shader = Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default");
		if (shader == null)
		{
			return null;
		}
		Material material = new Material(shader)
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		if (material.HasProperty("_ZTest"))
		{
			material.SetInt("_SrcBlend", 5);
			material.SetInt("_DstBlend", 10);
			material.SetInt("_Cull", 0);
			material.SetInt("_ZWrite", 0);
			material.SetInt("_ZTest", 8);
		}
		material.renderQueue = 4000;
		return material;
	}

	private TextMesh CreateLabel(out Transform labelTransform)
	{
		GameObject gameObject = new GameObject("EndHeightLabel");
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

	public void ShowPoint(Vector3 foot)
	{
		if (IsUsable)
		{
			root.SetActive(value: true);
			SetPole(startPole, foot, ValidColor);
			endPole.enabled = false;
			centreLine.enabled = false;
			outline.enabled = false;
			shoulderOutline.enabled = false;
			endLabel.gameObject.SetActive(value: false);
		}
	}

	public void ShowLine(Vector3 start, Vector3 end, bool valid)
	{
		if (IsUsable)
		{
			root.SetActive(value: true);
			Color color = (valid ? ValidColor : InvalidColor);
			SetPole(startPole, start, color);
			SetPole(endPole, end, color);
			centreLine.enabled = true;
			SetLine(centreLine, color, start + Vector3.up * 0.2f, end + Vector3.up * 0.2f);
			outline.enabled = false;
			shoulderOutline.enabled = false;
			SetEndLabel(end, end.y - start.y, new Vector2(end.x - start.x, end.z - start.z).magnitude, color);
		}
	}

	public void ShowShape(RampShape shape, bool valid, string extra = null)
	{
		if (IsUsable)
		{
			root.SetActive(value: true);
			Color color = (valid ? ValidColor : InvalidColor);
			Color color2 = new Color(color.r, color.g, color.b, 0.4f);
			SetPole(startPole, shape.Start, color);
			SetPole(endPole, shape.End, color);
			centreLine.enabled = true;
			SetLine(centreLine, color, shape.ToWorld(0f, 0f, 0.2f), shape.ToWorld(shape.Length, 0f, 0.2f));
			float halfWidth = shape.HalfWidth;
			outline.enabled = true;
			SetLine(outline, color, shape.ToWorld(0f, 0f - halfWidth, 0.2f), shape.ToWorld(shape.Length, 0f - halfWidth, 0.2f), shape.ToWorld(shape.Length, halfWidth, 0.2f), shape.ToWorld(0f, halfWidth, 0.2f));
			if (shape.Shoulder > 0.01f)
			{
				float num = halfWidth + shape.Shoulder;
				float along = 0f - shape.Shoulder;
				float along2 = shape.Length + shape.Shoulder;
				shoulderOutline.enabled = true;
				SetLine(shoulderOutline, color2, shape.ToWorld(along, 0f - num, 0.2f), shape.ToWorld(along2, 0f - num, 0.2f), shape.ToWorld(along2, num, 0.2f), shape.ToWorld(along, num, 0.2f));
			}
			else
			{
				shoulderOutline.enabled = false;
			}
			SetEndLabel(shape.End, shape.Rise, shape.Length, color, extra);
		}
	}

	private void SetEndLabel(Vector3 end, float rise, float run, Color color, string extra = null)
	{
		float num = ((run > 0.0001f) ? (Mathf.Atan2(Mathf.Abs(rise), run) * 57.29578f) : 0f);
		endLabel.gameObject.SetActive(value: true);
		endLabelText.text = Loc.T("ramp.dimensions", rise, num) + ((extra != null) ? ("\n" + extra) : string.Empty);
		endLabelText.color = color;
		endLabel.position = end + Vector3.up * 1.75f;
		FaceCamera(endLabel);
	}

	internal static void FaceCamera(Transform label)
	{
		Camera mainCamera = Utils.GetMainCamera();
		if (!(mainCamera == null))
		{
			Vector3 forward = label.position - mainCamera.transform.position;
			if (forward.sqrMagnitude > 1E-06f)
			{
				label.rotation = Quaternion.LookRotation(forward);
			}
			label.localScale = Vector3.one * Mathf.Clamp(forward.magnitude * 0.03f, 0.1f, 0.6f);
		}
	}

	private static void SetPole(LineRenderer line, Vector3 foot, Color color)
	{
		line.enabled = true;
		SetLine(line, color, foot, foot + Vector3.up * 1.5f);
	}

	private static void SetLine(LineRenderer line, Color color, params Vector3[] points)
	{
		line.positionCount = points.Length;
		line.SetPositions(points);
		line.startColor = color;
		line.endColor = color;
	}
}
