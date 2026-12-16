using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using HypnoCode.ItemKit;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal static class WinterClaws
{
	internal const string ItemId = "IT_RimeclawPaws";

	internal const string FoodId = "IT_RimeberryBroth";

	private static bool registered;

	private const float ShardDamage = 30f;

	private const float ShardDamagePerLevel = 2f;

	private const float ShardEitr = 6f;

	private const float ShardSpeed = 42f;

	private const float BurstGap = 0.2f;

	private const float FoodHealth = 30f;

	private const float FoodStamina = 25f;

	private const float FoodEitr = 62f;

	private const float FoodTime = 1800f;

	private const float FoodRegen = 2f;

	private static readonly Dictionary<Texture, Texture2D> frozen = new Dictionary<Texture, Texture2D>();

	internal static string ItemName => "$item_" + "IT_RimeclawPaws".ToLowerInvariant();

	internal static void Start(GameObject host)
	{
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	internal static void Stop()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		ScrollFx.PlateCount = null;
	}

	private static void Register()
	{
		if (registered)
		{
			return;
		}
		try
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab("FistBjornClaw");
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("StaffIceShards");
			GameObject prefab3 = PrefabManager.Instance.GetPrefab("staff_iceshard_projectile");
			GameObject prefab4 = PrefabManager.Instance.GetPrefab("CarrotSoup");
			if (prefab == null || prefab2 == null || prefab3 == null || prefab4 == null)
			{
				throw new InvalidOperationException("a game prefab is missing (FistBjornClaw " + (prefab != null) + ", StaffIceShards " + (prefab2 != null) + ", shard " + (prefab3 != null) + ", CarrotSoup " + (prefab4 != null) + ")");
			}
			MakePaws(prefab, prefab2, prefab3);
			registered = true;
			PrefabManager.OnVanillaPrefabsAvailable -= Register;
			AddWords(Localization.instance);
			Plugin.Log.LogInfo("Rimeclaw Paws: 2/2 items registered by TestDung (TD_RimeclawPaws, TD_RimeberryBroth).");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Rimeclaw Paws initialization: " + ex);
		}
	}

	private static void MakePaws(GameObject claw, GameObject staff, GameObject shardProjectile)
	{
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_RimeclawPaws", claw);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData itemData = claw.GetComponent<ItemDrop>().m_itemData;
		ItemDrop.ItemData.SharedData shared = staff.GetComponent<ItemDrop>().m_itemData.m_shared;
		component.m_itemData = itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = Stats.Copy(component.m_itemData.m_shared);
		sharedData.m_name = ItemName;
		sharedData.m_description = ItemName + "_description";
		sharedData.m_skillType = Skills.SkillType.ElementalMagic;
		sharedData.m_maxQuality = 1;
		sharedData.m_weight = 1.5f;
		sharedData.m_damages = new HitData.DamageTypes
		{
			m_frost = 30f
		};
		sharedData.m_damagesPerLevel = new HitData.DamageTypes
		{
			m_frost = 2f
		};
		sharedData.m_attackStatusEffect = null;
		sharedData.m_equipStatusEffect = null;
		sharedData.m_setName = "";
		sharedData.m_setSize = 0;
		sharedData.m_setStatusEffect = null;
		Attack attack = itemData.m_shared.m_attack;
		Attack attack2 = attack.Clone();
		string text = "base attack: type " + attack.m_attackType.ToString() + ", animation '" + attack.m_attackAnimation + "', chain " + attack.m_attackChainLevels + ", random animations " + attack.m_attackRandomAnimations + ", stamina " + attack.m_attackStamina;
		attack2.m_attackType = Attack.AttackType.Projectile;
		attack2.m_attackProjectile = shardProjectile;
		attack2.m_projectiles = 1;
		attack2.m_projectileBursts = 1;
		attack2.m_burstInterval = 0.2f;
		attack2.m_perBurstResourceUsage = true;
		attack2.m_attackStamina = 0f;
		attack2.m_attackEitr = 6f;
		attack2.m_projectileVel = 42f;
		attack2.m_projectileVelMin = 42f;
		attack2.m_projectileAccuracy = 1.5f;
		attack2.m_projectileAccuracyMin = 1.5f;
		attack2.m_launchAngle = 0f;
		attack2.m_attackHeight = 1.3f;
		attack2.m_attackRange = 0.8f;
		attack2.m_attackOffset = 0f;
		attack2.m_lastChainDamageMultiplier = 1f;
		attack2.m_raiseSkillAmount = 1f;
		Attack attack3 = shared.m_attack;
		attack2.m_startEffect = new EffectList();
		attack2.m_triggerEffect = new EffectList();
		attack2.m_burstEffect = new EffectList();
		attack2.m_trailStartEffect = attack3.m_trailStartEffect;
		sharedData.m_attack = attack2;
		if (itemData.m_shared.m_secondaryAttack != null)
		{
			sharedData.m_secondaryAttack = itemData.m_shared.m_secondaryAttack.Clone();
		}
		Plugin.Log.LogInfo("Rimeclaw Paws: " + text + ((sharedData.m_secondaryAttack != null) ? ("; secondary '" + sharedData.m_secondaryAttack.m_attackAnimation + "' (" + sharedData.m_secondaryAttack.m_attackType.ToString() + ")") : ""));
		if (attack.m_attackChainLevels < 2)
		{
			Plugin.Log.LogWarning("Rimeclaw Paws: the base attack has " + attack.m_attackChainLevels + " chain level(s): the third blow of a combo cannot throw two shards.");
		}
		sharedData.m_icons = new Sprite[1] { RimeclawVisual.Apply(gameObject) };
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		component.m_itemData.m_quality = 1;
		component.m_itemData.m_stack = 1;
		component.m_itemData.m_durability = sharedData.m_maxDurability;
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Jotunn rejected TD_RimeclawPaws");
		}
	}

	private static void MakeFood(GameObject soup)
	{
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_RimeberryBroth", soup);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData itemData = soup.GetComponent<ItemDrop>().m_itemData;
		component.m_itemData = itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = Stats.Copy(component.m_itemData.m_shared);
		sharedData.m_name = "$item_" + "IT_RimeberryBroth".ToLowerInvariant();
		sharedData.m_description = sharedData.m_name + "_description";
		sharedData.m_food = 30f;
		sharedData.m_foodStamina = 25f;
		sharedData.m_foodEitr = 62f;
		sharedData.m_foodBurnTime = 1800f;
		sharedData.m_foodRegen = 2f;
		Dictionary<Material, Material> made = new Dictionary<Material, Material>();
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					sharedMaterials[j] = WinterMaterial(sharedMaterials[j], made);
				}
				renderer.sharedMaterials = sharedMaterials;
			}
		}
		if (sharedData.m_icons != null && sharedData.m_icons.Length != 0)
		{
			sharedData.m_icons = sharedData.m_icons.Select(WinterSprite).ToArray();
		}
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		component.m_itemData.m_stack = 1;
		component.m_itemData.m_quality = 1;
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Jotunn rejected TD_RimeberryBroth");
		}
		AddRecipe("IT_RimeberryBroth", "piece_cauldron", 1, 1, new RequirementConfig[3]
		{
			Req("Blueberries", 6, 0),
			Req("Honey", 2, 0),
			Req("FreezeGland", 1, 0)
		});
	}

	private static RequirementConfig Req(string item, int amount, int perLevel)
	{
		return new RequirementConfig(item, amount, perLevel);
	}

	private static void AddRecipe(string id, string station, int level, int amount, RequirementConfig[] reqs)
	{
		RecipeConfig recipeConfig = new RecipeConfig
		{
			Name = "Recipe_" + id,
			Item = id,
			Amount = amount,
			CraftingStation = station,
			MinStationLevel = level,
			Requirements = reqs
		};
		if (!ItemManager.Instance.AddRecipe(new CustomRecipe(recipeConfig)))
		{
			Plugin.Log.LogWarning("Rimeclaw Paws: recipe rejected: " + id);
		}
	}

	private static Material WinterMaterial(Material source, Dictionary<Material, Material> made)
	{
		if (source == null)
		{
			return null;
		}
		if (made.TryGetValue(source, out Material value))
		{
			return value;
		}
		value = new Material(source)
		{
			name = source.name + "_winter"
		};
		try
		{
			Texture mainTexture = source.mainTexture;
			if (mainTexture != null)
			{
				Texture2D texture2D = Freeze(mainTexture);
				if (texture2D != null)
				{
					value.mainTexture = texture2D;
				}
			}
			if (value.HasProperty("_Color"))
			{
				value.SetColor("_Color", new Color(0.92f, 0.97f, 1.04f, 1f));
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Rimeclaw Paws material " + source.name + ": " + ex.Message);
		}
		made[source] = value;
		return value;
	}

	private static Sprite WinterSprite(Sprite sprite)
	{
		if (sprite == null || sprite.texture == null)
		{
			return sprite;
		}
		try
		{
			Texture2D texture2D = Freeze(sprite.texture);
			if (texture2D == null)
			{
				return sprite;
			}
			Rect rect = sprite.rect;
			return Sprite.Create(texture2D, rect, new Vector2(sprite.pivot.x / rect.width, sprite.pivot.y / rect.height), sprite.pixelsPerUnit);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Rimeclaw Paws icon: " + ex.Message);
			return sprite;
		}
	}

	private static Texture2D Freeze(Texture source)
	{
		if (frozen.TryGetValue(source, out Texture2D value))
		{
			return value;
		}
		int width = source.width;
		int height = source.height;
		if (width < 4 || height < 4 || (long)width * (long)height > 16777216)
		{
			frozen[source] = null;
			return null;
		}
		RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		Texture2D texture2D;
		try
		{
			Graphics.Blit(source, temporary);
			RenderTexture.active = temporary;
			texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true);
			texture2D.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
		Color32[] pixels = texture2D.GetPixels32();
		Color a = new Color(0.1f, 0.17f, 0.28f);
		Color b = new Color(0.5f, 0.72f, 0.9f);
		Color b2 = new Color(0.95f, 0.98f, 1f);
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				Color32 color = pixels[i * width + j];
				float t = (0.299f * (float)(int)color.r + 0.587f * (float)(int)color.g + 0.114f * (float)(int)color.b) / 255f;
				Color a2 = Color.Lerp(a, b, Mathf.SmoothStep(0f, 0.6f, t));
				a2 = Color.Lerp(a2, b2, Mathf.SmoothStep(0.5f, 0.95f, t) * 0.8f);
				float num = Mathf.PerlinNoise((float)j * 40f / (float)width, (float)i * 40f / (float)height);
				if (num > 0.6f)
				{
					a2 = Color.Lerp(a2, b2, Mathf.Clamp01((num - 0.6f) * 2.5f) * 0.65f);
				}
				int num2 = (j * 73856093) ^ (i * 19349663);
				int num3 = (num2 ^ (num2 >>> 13)) * 1540483477;
				if ((uint)((num3 ^ (num3 >>> 15)) & 0x3FF) > 1015u)
				{
					a2 = Color.Lerp(a2, Color.white, 0.9f);
				}
				pixels[i * width + j] = new Color32((byte)(a2.r * 255f), (byte)(a2.g * 255f), (byte)(a2.b * 255f), color.a);
			}
		}
		texture2D.SetPixels32(pixels);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: false);
		texture2D.name = (source.name ?? "tex") + "_winter";
		texture2D.wrapMode = source.wrapMode;
		texture2D.filterMode = source.filterMode;
		texture2D.anisoLevel = Mathf.Max(source.anisoLevel, 4);
		frozen[source] = texture2D;
		return texture2D;
	}

	internal static int Count()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return 0;
		}
		float maxEitr = localPlayer.GetMaxEitr();
		float eitr = localPlayer.GetEitr();
		if (maxEitr <= 0.1f || eitr <= 0.05f)
		{
			return 0;
		}
		return Mathf.Clamp(Mathf.FloorToInt(10f * eitr / maxEitr + 0.5f), 0, 10);
	}

	internal static bool IsHeld(Humanoid who)
	{
		if (who == null)
		{
			return false;
		}
		ItemDrop.ItemData currentWeapon = who.GetCurrentWeapon();
		if (currentWeapon != null && currentWeapon.m_shared != null)
		{
			return currentWeapon.m_shared.m_name == ItemName;
		}
		return false;
	}

	internal static void AddWords(Localization loc)
	{
		if (loc != null)
		{
			MethodInfo add = AccessTools.Method(typeof(Localization), "AddWord");
			Action<string, string> action = (string key, string value) =>
			{
				add.Invoke(loc, new object[2]
				{
					key.TrimStart('$'),
					Tr.T(value)
				});
			};
			action(ItemName, "Rimeclaw Paws");
			action(ItemName + "_description", "Bjorn's paws, frozen through in a mountain winter. Each blow throws a shard of ice from the crystals behind your back; the crystals are your eitr, and they grow back as it does. The third blow of a combo throws two.");
			string text = "$item_" + "IT_RimeberryBroth".ToLowerInvariant();
			action(text, "Rimeberry Broth");
			action(text + "_description", "A cold, sweet broth. It fills the mind with eitr.");
		}
	}
}
