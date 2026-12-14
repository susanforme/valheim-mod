using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using Jotunn.Managers;
using UnityEngine;
using Vapok.Common.Shared;

namespace Vapok.Common.Managers.StatusEffects;

public class CustomSE
{
	private static readonly List<CustomSE> RegisteredEffects = new List<CustomSE>();

	private static readonly Dictionary<StatusEffect, CustomSE> CustomEffectMap = new Dictionary<StatusEffect, CustomSE>();

	internal static readonly List<StatusEffect> CustomSEs = new List<StatusEffect>();

	internal static readonly Dictionary<SE_Item, string> AddToPrefabs = new Dictionary<SE_Item, string>();

	[Description("Instance of the StatusEffect.")]
	public readonly StatusEffect Effect;

	[Description("Set the type of effect you are adding. If the item can attack, consume, or be equipped, change this to correspond.")]
	public EffectType Type;

	private string _folderName = "icons";

	private AssetBundle? _assetBundle;

	[Description("Sets the icon for the StatusEffect. Must be 64x64")]
	public Sprite? IconSprite;

	private string? IconName;

	[Description("Sets the icon for the StatusEffect. Must be 64x64")]
	public string? Icon
	{
		get
		{
			return IconName;
		}
		set
		{
			IconName = value;
			IconSprite = ((IconName == null || GUIManager.IsHeadless()) ? null : loadSprite(IconName));
			Effect.m_icon = IconSprite;
		}
	}

	private static BaseUnityPlugin plugin => AllInOne.ExtensionSettings.Host;

	public CustomSE(string assetBundleFileName, string customEffectName, string folderName = "assets")
		: this(EffectManager.RegisterAssetBundle(assetBundleFileName, folderName), customEffectName)
	{
	}

	public CustomSE(AssetBundle bundle, string customEffectName)
	{
		Effect = EffectManager.RegisterCustomSE(bundle, customEffectName);
		_assetBundle = bundle;
		RegisteredEffects.Add(this);
		CustomEffectMap[Effect] = this;
	}

	public CustomSE(string customEffectName)
	{
		Effect = ScriptableObject.CreateInstance<StatusEffect>();
		EffectManager.RegisterCustomSE(Effect, customEffectName);
		RegisteredEffects.Add(this);
		CustomEffectMap[Effect] = this;
	}

	public CustomSE(Enums.StatusEffects statusEffect, string customEffectName)
	{
		switch (statusEffect)
		{
		case Enums.StatusEffects.Burning:
			Effect = ScriptableObject.CreateInstance<SE_Burning>();
			break;
		case Enums.StatusEffects.Cozy:
			Effect = ScriptableObject.CreateInstance<SE_Cozy>();
			break;
		case Enums.StatusEffects.Demister:
			Effect = ScriptableObject.CreateInstance<SE_Demister>();
			break;
		case Enums.StatusEffects.Finder:
			Effect = ScriptableObject.CreateInstance<SE_Finder>();
			break;
		case Enums.StatusEffects.Frost:
			Effect = ScriptableObject.CreateInstance<SE_Frost>();
			break;
		case Enums.StatusEffects.Harpooned:
			Effect = ScriptableObject.CreateInstance<SE_Harpooned>();
			break;
		case Enums.StatusEffects.HealthUpgrade:
			Effect = ScriptableObject.CreateInstance<SE_HealthUpgrade>();
			break;
		case Enums.StatusEffects.Poison:
			Effect = ScriptableObject.CreateInstance<SE_Poison>();
			break;
		case Enums.StatusEffects.Puke:
			Effect = ScriptableObject.CreateInstance<SE_Puke>();
			break;
		case Enums.StatusEffects.Rested:
			Effect = ScriptableObject.CreateInstance<SE_Rested>();
			break;
		case Enums.StatusEffects.Shield:
			Effect = ScriptableObject.CreateInstance<SE_Shield>();
			break;
		case Enums.StatusEffects.Smoke:
			Effect = ScriptableObject.CreateInstance<SE_Smoke>();
			break;
		case Enums.StatusEffects.Spawn:
			Effect = ScriptableObject.CreateInstance<SE_Spawn>();
			break;
		case Enums.StatusEffects.Stats:
			Effect = ScriptableObject.CreateInstance<SE_Stats>();
			break;
		case Enums.StatusEffects.Wet:
			Effect = ScriptableObject.CreateInstance<SE_Wet>();
			break;
		default:
			Effect = ScriptableObject.CreateInstance<StatusEffect>();
			break;
		}
		EffectManager.RegisterCustomSE(Effect, customEffectName);
		RegisteredEffects.Add(this);
		CustomEffectMap[Effect] = this;
	}

	private byte[]? ReadEmbeddedFileBytes(string name)
	{
		using MemoryStream memoryStream = new MemoryStream();
		Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AdventureBackpacks" + ((_folderName == "") ? "" : ".") + _folderName + "." + name);
		if (manifestResourceStream == null)
		{
			return null;
		}
		manifestResourceStream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	private Texture2D? loadTexture(string name)
	{
		byte[] array = ReadEmbeddedFileBytes(name);
		if (array != null)
		{
			Texture2D texture2D = new Texture2D(0, 0);
			texture2D.LoadRawTextureData(array);
			return texture2D;
		}
		return null;
	}

	private Sprite loadSprite(string name)
	{
		Texture2D texture2D = loadTexture(name);
		if ((object)texture2D != null)
		{
			return Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), Vector2.zero);
		}
		if (_assetBundle != null)
		{
			Sprite sprite = _assetBundle.LoadAsset<Sprite>(name);
			if ((object)sprite != null)
			{
				return sprite;
			}
		}
		throw new FileNotFoundException("Could not find a file named " + name + " for the effect icon");
	}

	[Description("Adds the CustomSE to a prefab by adding it on ZNetScene awake. The effect type will be used to determine when the effect applies.")]
	public void AddSEToPrefab(CustomSE customSE, string prefabName)
	{
		SE_Item key = new SE_Item
		{
			Effect = customSE.Effect,
			Type = customSE.Type
		};
		AddToPrefabs.Add(key, prefabName);
	}
}
