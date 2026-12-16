using TMPro;
using UnityEngine;

namespace HypnoCode;

internal sealed class HubText
{
	internal TMP_FontAsset font;

	internal Material material;

	internal Color colour;

	internal FontStyles style;

	internal static HubText Of(TMP_Text from, TMP_FontAsset font, Color colour)
	{
		if (!(from != null))
		{
			return new HubText
			{
				font = font,
				colour = colour,
				style = FontStyles.Normal
			};
		}
		return new HubText
		{
			font = from.font,
			material = from.fontSharedMaterial,
			colour = from.color,
			style = from.fontStyle
		};
	}
}
