using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Jotunn;
using UnityEngine;

namespace AllInOne.DirtyHoe;

internal static class EmbeddedSound
{
	private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

	internal static AudioClip Get(string name)
	{
		if (Clips.TryGetValue(name, out var value))
		{
			return value;
		}
		AudioClip audioClip = null;
		try
		{
			audioClip = Load(name);
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Could not load the sound " + name + ": " + ex.Message);
		}
		Clips[name] = audioClip;
		return audioClip;
	}

	private static AudioClip Load(string name)
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = null;
		string[] manifestResourceNames = AllInOne.CommunityPatch.PackAssets.ResourcesFor(executingAssembly);
		foreach (string text2 in manifestResourceNames)
		{
			if (text2.EndsWith(name, StringComparison.OrdinalIgnoreCase))
			{
				text = text2;
				break;
			}
		}
		if (text == null)
		{
			throw new FileNotFoundException("not embedded");
		}
		using (Stream stream = executingAssembly.GetManifestResourceStream(text))
		{
			using BinaryReader binaryReader = new BinaryReader(stream);
			if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RIFF")
			{
				throw new InvalidDataException("not a WAV file");
			}
			binaryReader.ReadInt32();
			if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "WAVE")
			{
				throw new InvalidDataException("not a WAV file");
			}
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			while (stream.Position + 8 <= stream.Length)
			{
				string text3 = Encoding.ASCII.GetString(binaryReader.ReadBytes(4));
				int num4 = binaryReader.ReadInt32();
				long position = stream.Position + num4 + (num4 & 1);
				if (text3 == "fmt ")
				{
					binaryReader.ReadInt16();
					num = binaryReader.ReadInt16();
					num2 = binaryReader.ReadInt32();
					binaryReader.ReadInt32();
					binaryReader.ReadInt16();
					num3 = binaryReader.ReadInt16();
				}
				else if (text3 == "data")
				{
					if (num3 != 16 || num < 1 || num2 <= 0)
					{
						throw new InvalidDataException("needs 16-bit PCM");
					}
					int num5 = num4 / 2;
					float[] array = new float[num5];
					for (int j = 0; j < num5; j++)
					{
						array[j] = (float)binaryReader.ReadInt16() / 32768f;
					}
					AudioClip audioClip = AudioClip.Create(Path.GetFileNameWithoutExtension(name), num5 / num, num, num2, stream: false);
					MethodInfo? method = typeof(AudioClip).GetMethod("SetData", new Type[2]
					{
						typeof(float[]),
						typeof(int)
					});
					if (method == null)
					{
						throw new MissingMethodException("AudioClip.SetData(float[], int)");
					}
					method.Invoke(audioClip, new object[2] { array, 0 });
					return audioClip;
				}
				stream.Position = position;
			}
		}
		throw new InvalidDataException("no sound data");
	}
}
