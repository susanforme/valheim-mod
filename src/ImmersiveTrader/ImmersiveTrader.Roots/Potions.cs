using System;
using System.Collections.Generic;
using System.Reflection;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class Potions
{
	private struct Def
	{
		internal string Effect;

		internal string Rule;

		internal string[] Extras;

		internal Def(string effect, string rule, params string[] extras)
		{
			Effect = effect;
			Rule = rule;
			Extras = extras;
		}
	}

	private const string Fox = "IT_FoxgloveFlowers";

	private const string Lav = "IT_LavenderFlowers";

	private const string Mug = "IT_Mugwort";

	private const string Head = "IT_SunflowerHead";

	private const string Oil = "IT_SunflowerOil";

	private const string Bile = "IT_FishBile";

	private const string Salt = "IT_Kaolin";

	private const string Rose = "IT_RosemaryLeaves";

	private const string Oyster = "IT_OysterMushroom";

	private const string Fly = "IT_Fly";

	private static readonly Def[] Defs = new Def[21]
	{
		new Def("Potion_health_minor", "Cd", "IT_FoxgloveFlowers", "1", "IT_Mugwort", "1", "IT_SunflowerHead", "1"),
		new Def("Potion_stamina_minor", "Cd", "IT_LavenderFlowers", "1", "IT_Mugwort", "1", "IT_SunflowerOil", "1"),
		new Def("Potion_poisonresist", "Long", "IT_Mugwort", "1", "IT_RosemaryLeaves", "1", "IT_Kaolin", "1", "IT_SunflowerOil", "1"),
		new Def("Potion_tasty", "Long", "IT_LavenderFlowers", "1", "IT_SunflowerHead", "2", "IT_OysterMushroom", "1", "IT_Mugwort", "1"),
		new Def("Potion_swimmer", "Long", "IT_FishBile", "1", "IT_RosemaryLeaves", "1", "IT_SunflowerOil", "1", "IT_Mugwort", "1", "IT_Kaolin", "1"),
		new Def("Potion_frostresist", "Long", "IT_RosemaryLeaves", "1", "IT_SunflowerOil", "1", "IT_Kaolin", "1", "IT_Mugwort", "1"),
		new Def("Potion_TrollPheromones", "Long", "IT_Fly", "1", "IT_FishBile", "1", "IT_SunflowerOil", "1", "IT_Mugwort", "1"),
		new Def("Potion_strength", "Long", "IT_OysterMushroom", "2", "IT_FishBile", "1", "IT_SunflowerOil", "1", "IT_Mugwort", "1", "IT_Kaolin", "1"),
		new Def("Potion_health_medium", "Cd", "IT_FoxgloveFlowers", "2", "IT_FishBile", "1", "IT_Kaolin", "1", "IT_OysterMushroom", "1", "IT_SunflowerOil", "1"),
		new Def("Potion_hasty", "Long", "IT_FishBile", "1", "IT_SunflowerHead", "1", "IT_Kaolin", "1", "IT_SunflowerOil", "1", "IT_Mugwort", "1"),
		new Def("Potion_bzerker", "Berserk", "IT_OysterMushroom", "2", "IT_FoxgloveFlowers", "1", "IT_FishBile", "1", "IT_SunflowerOil", "1", "IT_Kaolin", "1"),
		new Def("Potion_tamer", "Long", "IT_Fly", "1", "IT_FishBile", "1", "IT_RosemaryLeaves", "1", "IT_Mugwort", "1", "IT_SunflowerOil", "1"),
		new Def("Potion_BugRepellent", "Long", "IT_Fly", "2", "IT_Kaolin", "1", "IT_SunflowerOil", "1", "IT_Mugwort", "1"),
		new Def("Potion_barleywine", "Long", "IT_RosemaryLeaves", "1", "IT_SunflowerOil", "1", "IT_Kaolin", "1", "IT_SunflowerHead", "1"),
		new Def("Potion_stamina_medium", "Cd", "IT_LavenderFlowers", "2", "IT_SunflowerOil", "1", "IT_Kaolin", "1", "IT_OysterMushroom", "1", "IT_Mugwort", "1"),
		new Def("Potion_LightFoot", "Long", "IT_FishBile", "1", "IT_Fly", "1", "IT_SunflowerOil", "1", "IT_Mugwort", "1"),
		new Def("Potion_stamina_lingering", "Long", "IT_FishBile", "1", "IT_SunflowerOil", "2", "IT_Kaolin", "1", "IT_Mugwort", "1"),
		new Def("Potion_health_major", "Cd", "IT_FoxgloveFlowers", "2", "IT_FishBile", "2", "IT_SunflowerOil", "1", "IT_Kaolin", "1", "IT_OysterMushroom", "1", "IT_Mugwort", "1"),
		new Def("Potion_eitr_minor", "Cd", "IT_Mugwort", "2", "IT_FishBile", "1", "IT_SunflowerOil", "1", "IT_OysterMushroom", "1"),
		new Def("Potion_eitr_lingering", "Long", "IT_Mugwort", "2", "IT_SunflowerOil", "2", "IT_Kaolin", "1", "IT_OysterMushroom", "1"),
		new Def("Potion_health_lingering", "Long", "IT_FoxgloveFlowers", "1", "IT_RosemaryLeaves", "1", "IT_SunflowerOil", "2", "IT_Kaolin", "1", "IT_Mugwort", "1")
	};

	internal static int Count;

	internal static readonly Dictionary<string, float> BaseTime = new Dictionary<string, float>();

	internal static void Register(Action<string> error)
	{
		Dictionary<string, GameObject> dictionary = new Dictionary<string, GameObject>();
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>
		{
			{ "Potion_health_minor", "MeadHealthMinor" },
			{ "Potion_stamina_minor", "MeadStaminaMinor" },
			{ "Potion_poisonresist", "MeadPoisonResist" },
			{ "Potion_tasty", "MeadTasty" },
			{ "Potion_swimmer", "MeadSwimmer" },
			{ "Potion_frostresist", "MeadFrostResist" },
			{ "Potion_TrollPheromones", "MeadTrollPheromones" },
			{ "Potion_strength", "MeadStrength" },
			{ "Potion_health_medium", "MeadHealthMedium" },
			{ "Potion_hasty", "MeadHasty" },
			{ "Potion_bzerker", "MeadBzerker" },
			{ "Potion_tamer", "MeadTamer" },
			{ "Potion_BugRepellent", "MeadBugRepellent" },
			{ "Potion_barleywine", "BarleyWine" },
			{ "Potion_stamina_medium", "MeadStaminaMedium" },
			{ "Potion_LightFoot", "MeadLightfoot" },
			{ "Potion_stamina_lingering", "MeadStaminaLingering" },
			{ "Potion_health_major", "MeadHealthMajor" },
			{ "Potion_eitr_minor", "MeadEitrMinor" },
			{ "Potion_eitr_lingering", "MeadEitrLingering" },
			{ "Potion_health_lingering", "MeadHealthLingering" }
		};
		foreach (KeyValuePair<string, string> item in dictionary2)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(item.Value);
			ItemDrop itemDrop = (prefab ? prefab.GetComponent<ItemDrop>() : null);
			StatusEffect statusEffect = (((bool)itemDrop && itemDrop.m_itemData != null && itemDrop.m_itemData.m_shared != null) ? itemDrop.m_itemData.m_shared.m_consumeStatusEffect : null);
			if (!statusEffect)
			{
				RootsModule.Log("Potion prefab " + item.Value + " missing or without effect");
				continue;
			}
			if (statusEffect.name != item.Key)
			{
				RootsModule.Log("Potion prefab " + item.Value + " has effect " + statusEffect.name + " (expected " + item.Key + ")");
			}
			dictionary[item.Key] = prefab;
		}
		RootsModule.Log("Potions: found " + dictionary.Count + " of " + dictionary2.Count + " vanilla potions");
		Def[] defs = Defs;
		for (int i = 0; i < defs.Length; i++)
		{
			Def def = defs[i];
			if (dictionary.TryGetValue(def.Effect, out var value))
			{
				StatusEffect consumeStatusEffect = value.GetComponent<ItemDrop>().m_itemData.m_shared.m_consumeStatusEffect;
				if (consumeStatusEffect.m_category.Length == 0)
				{
					consumeStatusEffect.m_category = "rnr_" + def.Effect;
				}
			}
		}
		defs = Defs;
		for (int i = 0; i < defs.Length; i++)
		{
			Def def2 = defs[i];
			try
			{
				if (!dictionary.TryGetValue(def2.Effect, out var value2))
				{
					error("Potion not found for effect " + def2.Effect);
					continue;
				}
				Make(def2, value2);
				Count++;
			}
			catch (Exception ex)
			{
				error("Potion " + def2.Effect + ": " + ex);
			}
		}
		RootsModule.Log("Improved potions: " + Count + "/" + Defs.Length);
	}

	private static void Make(Def def, GameObject baseItem)
	{
		GameObject gameObject = RootsModule.Clone("IT_" + baseItem.name, baseItem);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData shared = baseItem.GetComponent<ItemDrop>().m_itemData.m_shared;
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(shared));
		}
		component.m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject,
			m_stack = 1
		};
		ItemKit.Apply(sharedData, "IT_" + baseItem.name, ItemRole.Loot);
		StatusEffect consumeStatusEffect = shared.m_consumeStatusEffect;
		StatusEffect statusEffect = UnityEngine.Object.Instantiate(consumeStatusEffect);
		statusEffect.name = "IT_" + consumeStatusEffect.name;
		BaseTime[statusEffect.name] = consumeStatusEffect.m_ttl;
		float ttl = consumeStatusEffect.m_ttl;
		float cooldown = consumeStatusEffect.m_cooldown;
		switch (def.Rule)
		{
		case "Cd":
			statusEffect.m_ttl = Mathf.Round(ttl * 0.8f);
			break;
		case "Long":
			statusEffect.m_ttl = Mathf.Round(ttl * 1.2f);
			break;
		case "Berserk":
			statusEffect.m_cooldown = cooldown * 0.8f;
			break;
		}
		string text = ((def.Rule == "Long") ? Tr.T("duration and cooldown 20% longer") : Tr.T("cooldown 20% shorter"));
		sharedData.m_name = Tr.F("Improved {0}", Localization.instance.Localize(shared.m_name));
		sharedData.m_description = Localization.instance.Localize(shared.m_description) + "\n<color=orange>" + Tr.F("Improved with garden herbs: {0}. The effect itself is unchanged.", text) + "</color>";
		sharedData.m_consumeStatusEffect = statusEffect;
		sharedData.m_icons = new Sprite[1] { Tint((shared.m_icons != null && shared.m_icons.Length != 0) ? shared.m_icons[0] : null) };
		ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(statusEffect, fixReference: false));
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Item rejected");
		}
		List<RequirementConfig> list = new List<RequirementConfig>
		{
			new RequirementConfig
			{
				Item = baseItem.name,
				Amount = 1,
				Recover = false
			}
		};
		for (int j = 0; j < def.Extras.Length; j += 2)
		{
			list.Add(new RequirementConfig
			{
				Item = def.Extras[j],
				Amount = int.Parse(def.Extras[j + 1]),
				Recover = false
			});
		}
		RecipeConfig recipeConfig = new RecipeConfig
		{
			Name = "IT_Upgrade_" + baseItem.name,
			Item = "IT_" + baseItem.name,
			Amount = 1,
			CraftingStation = "piece_preptable",
			MinStationLevel = 1,
			Requirements = list.ToArray()
		};
		WorldCheck.RecipeTried(recipeConfig.Name, recipeConfig.Item);
		if (!ItemManager.Instance.AddRecipe(new CustomRecipe(recipeConfig)))
		{
			WorldCheck.RecipeRejected(recipeConfig.Name, "the game rejected it");
			throw new Exception("Recipe rejected");
		}
		RootsModule.Log("Potion IT_" + baseItem.name + ": time " + ttl + " -> " + statusEffect.m_ttl + ", cooldown " + cooldown + " -> " + statusEffect.m_cooldown + ", group '" + statusEffect.m_category + "'");
	}

	private static Sprite Tint(Sprite source)
	{
		if (!source)
		{
			return null;
		}
		if (IconSizing.NoGpu)
		{
			return source;
		}
		try
		{
			Rect textureRect = source.textureRect;
			int num = (int)textureRect.width;
			int num2 = (int)textureRect.height;
			RenderTexture temporary = RenderTexture.GetTemporary(source.texture.width, source.texture.height, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(source.texture, temporary);
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(textureRect.x, textureRect.y, num, num2), 0, 0);
			texture2D.Apply();
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			Color[] pixels = texture2D.GetPixels();
			for (int i = 0; i < pixels.Length; i++)
			{
				Color color = pixels[i];
				if (!(color.a < 0.02f))
				{
					pixels[i] = new Color(Mathf.Min(1f, color.r * 1.15f + 0.06f), Mathf.Min(1f, color.g * 1.05f + 0.03f), color.b * 0.7f, color.a);
				}
			}
			int num3 = (int)((float)num * 0.8f);
			int num4 = (int)((float)num2 * 0.8f);
			int num5 = Mathf.Max(3, num / 9);
			for (int j = -num5; j <= num5; j++)
			{
				for (int k = -num5; k <= num5; k++)
				{
					int num6 = num3 + k;
					int num7 = num4 + j;
					if (num6 >= 0 && num7 >= 0 && num6 < num && num7 < num2 && ((float)(Mathf.Abs(k) + Mathf.Abs(j)) <= (float)num5 || (Mathf.Abs(k) <= 1 && (float)Mathf.Abs(j) <= (float)num5 * 1.4f) || (Mathf.Abs(j) <= 1 && (float)Mathf.Abs(k) <= (float)num5 * 1.4f)))
					{
						pixels[num7 * num + num6] = new Color(1f, 0.9f, 0.35f, 1f);
					}
				}
			}
			texture2D.SetPixels(pixels);
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, num, num2), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
		}
		catch (Exception ex)
		{
			RootsModule.Log("Potion icon tint failed: " + ex.Message);
			return source;
		}
	}

	internal static int BileYield(string englishName)
	{
		string text = (englishName ?? "").ToLowerInvariant();
		if (text.Contains("perch") || text.Contains("troll"))
		{
			return 2;
		}
		if (text.Contains("pike") || text.Contains("herring") || text.Contains("tetra") || text.Contains("cod"))
		{
			return 3;
		}
		if (text.Contains("grouper") || text.Contains("puffer"))
		{
			return 4;
		}
		if (text.Contains("tuna") || text.Contains("angler") || text.Contains("salmon") || text.Contains("magma") || text.Contains("lava"))
		{
			return 5;
		}
		return 3;
	}
}
