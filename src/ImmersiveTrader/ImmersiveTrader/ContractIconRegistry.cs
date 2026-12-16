using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ContractIconRegistry
{
	private static Sprite? parchment;

	private static Texture2D? finalSheet;

	private static readonly Dictionary<Skills.SkillType, Sprite> icons = new Dictionary<Skills.SkillType, Sprite>();

	private static readonly Dictionary<Skills.SkillType, int> FinalArt = new Dictionary<Skills.SkillType, int>
	{
		[Skills.SkillType.Axes] = 0,
		[Skills.SkillType.Blocking] = 1,
		[Skills.SkillType.Bows] = 2,
		[Skills.SkillType.Clubs] = 3,
		[Skills.SkillType.Knives] = 4,
		[Skills.SkillType.Polearms] = 5,
		[Skills.SkillType.Swords] = 6,
		[Skills.SkillType.Unarmed] = 7,
		[Skills.SkillType.WoodCutting] = 8,
		[Skills.SkillType.Pickaxes] = 9,
		[Skills.SkillType.Spears] = 10,
		[Skills.SkillType.Crossbows] = 11,
		[Skills.SkillType.Run] = 12,
		[Skills.SkillType.Swim] = 13,
		[Skills.SkillType.Jump] = 14,
		[Skills.SkillType.Sneak] = 15,
		[Skills.SkillType.Fishing] = 16,
		[Skills.SkillType.Cooking] = 17,
		[Skills.SkillType.Farming] = 18,
		[Skills.SkillType.Crafting] = 19,
		[Skills.SkillType.BloodMagic] = 20,
		[Skills.SkillType.ElementalMagic] = 21,
		[Skills.SkillType.Ride] = 22,
		[Skills.SkillType.Dodge] = 23
	};

	private const int Size = 128;

	internal static Sprite? Parchment => parchment ?? (parchment = LoadParchment());

	internal static Sprite? ForSkill(Skills.SkillType skill)
	{
		if (icons.TryGetValue(skill, out Sprite value))
		{
			return value;
		}
		Sprite sprite = LoadFinalSkillIcon(skill);
		if (sprite != null)
		{
			return icons[skill] = sprite;
		}
		Sprite sprite3 = Parchment;
		Player localPlayer = Player.m_localPlayer;
		if (sprite3 == null || localPlayer == null)
		{
			return sprite3;
		}
		object obj = AccessTools.Method(typeof(Player), "GetSkills")?.Invoke(localPlayer, null);
		object obj2 = ((obj == null) ? null : AccessTools.Method(typeof(Skills), "GetSkillDef")?.Invoke(obj, new object[1] { skill }));
		Sprite sprite4 = ((obj2 == null) ? null : (AccessTools.Field(obj2.GetType(), "m_icon")?.GetValue(obj2) as Sprite));
		if (sprite4 == null)
		{
			return sprite3;
		}
		try
		{
			Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true);
			RenderTexture active = RenderTexture.active;
			RenderTexture temporary = RenderTexture.GetTemporary(128, 128, 0, RenderTextureFormat.ARGB32);
			try
			{
				RenderTexture.active = temporary;
				GL.Clear(clearDepth: true, clearColor: true, Color.clear);
				GL.PushMatrix();
				try
				{
					GL.LoadPixelMatrix(0f, 128f, 128f, 0f);
					DrawSprite(sprite3, new Rect(0f, 0f, 128f, 128f));
					DrawSprite(sprite4, new Rect(35f, 34f, 58f, 58f));
				}
				finally
				{
					GL.PopMatrix();
				}
				texture2D.ReadPixels(new Rect(0f, 0f, 128f, 128f), 0, 0);
				texture2D.Apply(updateMipmaps: true);
			}
			finally
			{
				RenderTexture.active = active;
				RenderTexture.ReleaseTemporary(temporary);
			}
			Sprite sprite5 = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
			sprite5.name = $"ImmersiveTrader_Contract_{skill}";
			icons[skill] = sprite5;
			return sprite5;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning($"Could not render contract skill icon {skill}: {ex.Message}");
			return sprite3;
		}
	}

	private static Sprite? LoadFinalSkillIcon(Skills.SkillType skill)
	{
		if (!FinalArt.TryGetValue(skill, out var value))
		{
			return null;
		}
		if ((object)finalSheet == null)
		{
			finalSheet = EmbeddedAssets.LoadTexture("ImmersiveTrader.Assets.ContractSkillIcons.png");
		}
		if (finalSheet == null)
		{
			return null;
		}
		int num = value * 128;
		if (finalSheet.width < num + 128 || finalSheet.height < 128)
		{
			return null;
		}
		Sprite sprite = Sprite.Create(finalSheet, new Rect(num, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		sprite.name = $"ImmersiveTrader_FinalContract_{skill}";
		return sprite;
	}

	private static void DrawSprite(Sprite sprite, Rect destination)
	{
		Rect textureRect = sprite.textureRect;
		Texture2D texture = sprite.texture;
		Rect sourceRect = new Rect(textureRect.x / (float)texture.width, textureRect.y / (float)texture.height, textureRect.width / (float)texture.width, textureRect.height / (float)texture.height);
		Graphics.DrawTexture(destination, texture, sourceRect, 0, 0, 0, 0);
	}

	private static Sprite? LoadParchment()
	{
		return EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.ContractScroll.png", "ImmersiveTrader_ContractParchment", null, "Contract parchment resource missing.");
	}
}
