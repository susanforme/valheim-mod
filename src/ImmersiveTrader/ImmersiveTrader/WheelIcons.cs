using UnityEngine;

namespace ImmersiveTrader;

internal static class WheelIcons
{
	private static Sprite? _cross;

	private static Sprite? _tick;

	private static Sprite? _keep;

	internal static Sprite Cross()
	{
		return _cross ?? (_cross = Make(tick: false, new Color(0.86f, 0.17f, 0.15f, 1f)));
	}

	internal static Sprite Tick()
	{
		return _tick ?? (_tick = Make(tick: true, new Color(0.36f, 0.78f, 0.3f, 1f)));
	}

	internal static Sprite Keep()
	{
		return _keep ?? (_keep = Make(tick: false, new Color(0.72f, 0.7f, 0.66f, 1f)));
	}

	private static Sprite Make(bool tick, Color color)
	{
		(Vector2, Vector2)[] array = ((!tick) ? new (Vector2, Vector2)[2]
		{
			(new Vector2(16f, 16f), new Vector2(48f, 48f)),
			(new Vector2(16f, 48f), new Vector2(48f, 16f))
		} : new (Vector2, Vector2)[2]
		{
			(new Vector2(13f, 33f), new Vector2(26f, 19f)),
			(new Vector2(26f, 19f), new Vector2(51f, 46f))
		});
		Color a = new Color(0.09f, 0.07f, 0.06f, 1f);
		Color[] array2 = new Color[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				Vector2 p = new Vector2((float)j + 0.5f, (float)i + 0.5f);
				float num = float.MaxValue;
				(Vector2, Vector2)[] array3 = array;
				for (int k = 0; k < array3.Length; k++)
				{
					(Vector2, Vector2) tuple = array3[k];
					Vector2 item = tuple.Item1;
					Vector2 item2 = tuple.Item2;
					num = Mathf.Min(num, Distance(p, item, item2));
				}
				float a2 = Mathf.Clamp01(7f - num);
				float t = Mathf.Clamp01(5f - num);
				Color color2 = Color.Lerp(a, color, t);
				color2.a = a2;
				array2[i * 64 + j] = color2;
			}
		}
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels(array2);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static float Distance(Vector2 p, Vector2 a, Vector2 b)
	{
		Vector2 vector = b - a;
		float num = Mathf.Clamp01(Vector2.Dot(p - a, vector) / vector.sqrMagnitude);
		return (p - (a + vector * num)).magnitude;
	}
}
