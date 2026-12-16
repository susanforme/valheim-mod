using System.Collections.Generic;
using System.Globalization;
using Jotunn.Managers;
using TMPro;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class WallNumber : MonoBehaviour
{
	private Light glow;

	private TextMeshPro tmp;

	private float phase;

	private Color shade = new Color(0.35f, 1f, 0.45f);

	internal static void Make(Transform root, Vector3 position, Quaternion rotation, Dictionary<string, string> info)
	{
		GameObject gameObject = new GameObject("Number");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = rotation * Quaternion.Euler(0f, 180f, 0f);
		WallNumber wallNumber = gameObject.AddComponent<WallNumber>();
		wallNumber.phase = Random.value * 6f;
		wallNumber.tmp = gameObject.AddComponent<TextMeshPro>();
		TMP_FontAsset tMP_FontAsset = ((GUIManager.Instance != null) ? GUIManager.Instance.TMP_AveriaSansLibre : null);
		if (tMP_FontAsset != null)
		{
			wallNumber.tmp.font = tMP_FontAsset;
		}
		wallNumber.tmp.text = Info.Str(info, "text", "1");
		wallNumber.tmp.fontSize = Info.Num(info, "size", 1.4f) * 10f;
		wallNumber.tmp.fontStyle = FontStyles.Bold;
		wallNumber.tmp.alignment = TextAlignmentOptions.Center;
		wallNumber.tmp.enableWordWrapping = false;
		Color color = new Color(0.35f, 1f, 0.45f);
		string[] array = Info.Str(info, "col").Split('|');
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		if (array.Length == 3 && float.TryParse(array[0], NumberStyles.Float, invariantCulture, out var result) && float.TryParse(array[1], NumberStyles.Float, invariantCulture, out var result2) && float.TryParse(array[2], NumberStyles.Float, invariantCulture, out var result3))
		{
			color = new Color(result, result2, result3);
		}
		wallNumber.shade = color;
		wallNumber.tmp.color = color;
		wallNumber.tmp.rectTransform.sizeDelta = new Vector2(4f, 2f);
		Light light = new GameObject("NumberGlow").AddComponent<Light>();
		light.transform.SetParent(gameObject.transform, worldPositionStays: false);
		light.transform.localPosition = new Vector3(0f, 0f, -0.9f);
		light.type = LightType.Point;
		light.range = 7f;
		light.intensity = 1.4f;
		light.color = color;
		light.shadows = LightShadows.None;
		wallNumber.glow = light;
	}

	private void Update()
	{
		float num = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.6f + phase);
		if (glow != null)
		{
			glow.intensity = 1f + 0.7f * num;
		}
		if (tmp != null)
		{
			tmp.color = Color.Lerp(shade * 0.85f, shade, num);
		}
	}
}
