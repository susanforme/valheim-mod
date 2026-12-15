using Jotunn.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace DreadRifts.Runtime;

internal static class RiftBranding
{
	private static Sprite icon;
	internal static void AddIcon(Transform parent, Vector2 position)
	{
		if (!icon)
		{
			byte[] bytes = ValheimCommon.EmbeddedFiles.ReadBytes(typeof(Plugin).Assembly, "DreadRifts.Branding.Icon.png");
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
			if (!AssetUtils.LoadImage(texture2D, bytes))
			{
				Object.Destroy(texture2D);
				return;
			}
			texture2D.name = "StillAVikingIcon";
			texture2D.wrapMode = TextureWrapMode.Clamp;
			icon = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
		}
		GameObject gameObject = new GameObject("StillAVikingBrand", typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
		Vector2 anchorMin = (rectTransform.anchorMax = vector);
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = position;
		rectTransform.sizeDelta = new Vector2(56f, 56f);
		Image component = gameObject.GetComponent<Image>();
		component.sprite = icon;
		component.preserveAspect = true;
		component.raycastTarget = false;
	}
}
