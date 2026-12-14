using System;
using System.Reflection;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillIcons
{
	private static Sprite _placeholder;

	private static bool _attempted;

	internal static Sprite Placeholder
	{
		get
		{
			if (_placeholder != null || _attempted)
			{
				return _placeholder;
			}
			_attempted = true;
			try
			{
				Texture2D texture2D = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
				texture2D.name = "BalrondExtraSkills_PlaceholderTexture";
				texture2D.SetPixel(0, 0, new Color(0f, 0f, 0f, 0f));
				texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
				_placeholder = CreateSpriteCompat(texture2D);
				if (_placeholder != null)
				{
					_placeholder.name = "BalrondExtraSkills_PlaceholderIcon";
				}
			}
			catch (Exception ex)
			{
				if (SkillServices.Log != null)
				{
					SkillServices.Log.LogWarning("[BES] Could not create placeholder skill icon: " + ex.Message);
				}
			}
			return _placeholder;
		}
	}

	private static Sprite CreateSpriteCompat(Texture2D texture)
	{
		if (texture == null)
		{
			return null;
		}
		MethodInfo[] methods = typeof(Sprite).GetMethods(BindingFlags.Static | BindingFlags.Public);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!string.Equals(methodInfo.Name, "Create", StringComparison.Ordinal))
			{
				continue;
			}
			ParameterInfo[] parameters = methodInfo.GetParameters();
			if (parameters.Length < 3 || parameters[0].ParameterType != typeof(Texture2D) || parameters[1].ParameterType != typeof(Rect) || parameters[2].ParameterType != typeof(Vector2))
			{
				continue;
			}
			object[] array = new object[parameters.Length];
			array[0] = texture;
			array[1] = new Rect(0f, 0f, texture.width, texture.height);
			array[2] = new Vector2(0.5f, 0.5f);
			bool flag = true;
			for (int j = 3; j < parameters.Length; j++)
			{
				ParameterInfo parameterInfo = parameters[j];
				if (parameterInfo.HasDefaultValue)
				{
					array[j] = parameterInfo.DefaultValue;
					continue;
				}
				if (parameterInfo.ParameterType == typeof(float))
				{
					array[j] = 100f;
					continue;
				}
				if (parameterInfo.ParameterType == typeof(uint))
				{
					array[j] = 0u;
					continue;
				}
				if (parameterInfo.ParameterType == typeof(int))
				{
					array[j] = 0;
					continue;
				}
				if (parameterInfo.ParameterType == typeof(bool))
				{
					array[j] = false;
					continue;
				}
				if (parameterInfo.ParameterType.IsEnum)
				{
					array[j] = Activator.CreateInstance(parameterInfo.ParameterType);
					continue;
				}
				if (parameterInfo.ParameterType.IsValueType)
				{
					array[j] = Activator.CreateInstance(parameterInfo.ParameterType);
					continue;
				}
				flag = false;
				break;
			}
			if (flag)
			{
				try
				{
					return methodInfo.Invoke(null, array) as Sprite;
				}
				catch
				{
				}
			}
		}
		return null;
	}
}
