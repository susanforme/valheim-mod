using System;
using UnityEngine;

namespace AllInOne;

// Unity ships the image codecs separately. Resolve them only on graphical clients.
internal static class UiImages
{
	private static readonly Type Codecs = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true);
	private static readonly Func<Texture2D, byte[], bool> Decode = (Func<Texture2D, byte[], bool>)
		Delegate.CreateDelegate(typeof(Func<Texture2D, byte[], bool>),
			Codecs.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) }));
	private static readonly Func<Texture2D, byte[]> Encode = (Func<Texture2D, byte[]>)
		Delegate.CreateDelegate(typeof(Func<Texture2D, byte[]>),
			Codecs.GetMethod("EncodeToPNG", new[] { typeof(Texture2D) }));

	internal static bool LoadImage(Texture2D texture, byte[] data) => Decode(texture, data);
	internal static byte[] EncodeToPNG(Texture2D texture) => Encode(texture);
}
