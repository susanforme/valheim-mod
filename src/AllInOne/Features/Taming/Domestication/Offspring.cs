// Adapted from Meldurson, LetMeTameYou 0.1.1. Keep saved Mini* and *Egg_LMTY IDs stable.
using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AllInOne.Domestication;

internal static partial class TameManager
{
	private static GameObject SpawnMini(GameObject parent, float duration)
	{
		var rule = TameModule.Rules[parent.name];
		var id = "Mini" + parent.name;
		var existing = rule.offspringPrefab.Length > 0 ? zns.GetPrefab(rule.offspringPrefab) : zns.GetPrefab(id);
		if (existing)
		{
			var growth = Edit<Growup>(existing);
			growth.m_growTime = duration;
			if (!growth.m_grownPrefab) growth.m_grownPrefab = parent;
			return existing;
		}
		var baby = Object.Instantiate(parent, Root.transform);
		baby.name = id;
		baby.transform.localScale *= 0.5f;
		var creature = baby.GetComponent<Character>();
		creature.m_name = rule.offspringName switch
		{
			"Fawn" => "$aio_baby_fawn", "Fenring_Pup" => "$aio_baby_fenring_pup", "Ulv_Pup" => "$aio_baby_ulv_pup",
			"Volture_Chick" => "$aio_baby_volture_chick", "Kvester" => "$aio_baby_kvester",
			"" => Loc.T("offspring.young", creature.m_name), _ => rule.offspringName.Replace('_', ' ')
		};
		creature.m_flying = false;
		if (creature is Humanoid humanoid)
		{
			humanoid.m_utilityItem = null;
			humanoid.m_randomWeapon = Array.Empty<GameObject>();
			if (humanoid.m_randomSets != null)
				foreach (var set in humanoid.m_randomSets)
					if (set != null) set.m_items = Clothing(set.m_items);
			humanoid.m_defaultItems = Clothing(humanoid.m_defaultItems);
		}
		foreach (var component in new Component[] { baby.GetComponent<MonsterAI>(), baby.GetComponent<CharacterDrop>(),
			baby.GetComponent<Tameable>(), baby.GetComponent<Procreation>(), baby.GetComponent<NpcTalk>() })
			if (component) Object.DestroyImmediate(component);
		var ai = baby.AddComponent<AnimalAI>();
		var source = parent.GetComponent<MonsterAI>();
		foreach (var field in Fields(typeof(BaseAI))) field.SetValue(ai, field.GetValue(source));
		ai.m_randomFly = false;
		var grow = baby.AddComponent<Growup>();
		grow.m_grownPrefab = parent;
		grow.m_growTime = duration;
		Utils.addToZNS(baby);
		return baby;
	}

	private static GameObject[] Clothing(GameObject[] items) => (items ?? Array.Empty<GameObject>())
		.Where(go => go && go.TryGetComponent<ItemDrop>(out var drop) &&
			drop.m_itemData.m_shared.m_itemType is ItemDrop.ItemData.ItemType.Helmet or ItemDrop.ItemData.ItemType.Chest or
				ItemDrop.ItemData.ItemType.Customization or ItemDrop.ItemData.ItemType.Hands or
				ItemDrop.ItemData.ItemType.Legs or ItemDrop.ItemData.ItemType.Shoulder).ToArray();

	private static void SetNewEgg(GameObject parent, Procreation procreation, TameRules rule)
	{
		var parts = rule.egg.TrimEnd(')').Split('(');
		string kind = parts[0].ToLowerInvariant();
		var options = parts.Length > 1 ? parts[1].Split(':') : Array.Empty<string>();
		float duration = options.Length >= 1 ? float.Parse(options[0], CultureInfo.InvariantCulture) : 1800f;
		float size = options.Length >= 3 ? float.Parse(options[2], CultureInfo.InvariantCulture) : 1;
		var source = kind switch
		{
			"drake" => DrakeEggPrefab, "chicken" => ChickenEggPrefab, "asksvin" => AsksvinEggPrefab,
			_ => zns.GetPrefab(parts[0])
		};
		if (!source || !source.GetComponent<ItemDrop>()) throw new InvalidOperationException(Loc.T("Offspring.Egg_prefab_missing") + parts[0]);
		var egg = Object.Instantiate(source, Root.transform);
		egg.name = parent.name + "Egg_LMTY";
		var data = egg.GetComponent<ItemDrop>().m_itemData;
		string name = parent.GetComponent<Character>().m_name;
		data.m_shared.m_name = Loc.T("offspring.egg", name);
		data.m_shared.m_description = Loc.T("offspring.description", name);
		data.m_shared.m_weight *= (kind == "asksvin" ? 30f : 1f) * Mathf.Pow(size, size > 1 ? 2.2f : 3f);
		data.m_shared.m_teleportable = true;
		data.m_dropPrefab = egg;
		var offspring = procreation.m_offspring;
		if (!offspring || rule.offspringOverwrite) offspring = SpawnMini(parent, rule.growTime);
		else if (offspring.TryGetComponent<EggGrow>(out var prior)) offspring = prior.m_grownPrefab;
		if (!egg.TryGetComponent<EggGrow>(out var grow))
		{
			cloneChickenEgg(egg, offspring, duration);
			grow = egg.GetComponent<EggGrow>();
		}
		grow.m_grownPrefab = offspring;
		grow.m_growTime = duration;
		grow.m_tamed = true;
		if (parent.GetComponent<MonsterAI>().m_avoidLand)
			grow.m_requireNearbyFire = grow.m_requireUnderRoof = false;
		if (egg.transform.Find("attach") is Transform attach)
		{
			attach.localScale = Vector3.one * size;
			if (!Settings.Dedicated && options.Length > 1 && options[1].StartsWith("#"))
			{
				try { TintEgg(attach, data, kind, Utils.colFromHex(options[1])); }
				catch (Exception error) { DBG.blogWarning(Loc.T("Offspring.Could_not_set_egg_appearance") + error.Message); }
			}
		}
		Utils.addItemToODB(egg, ObjectDB.instance);
		procreation.m_offspring = egg;
	}

	private static void TintEgg(Transform attach, ItemDrop.ItemData data, string kind, Color color)
	{
		var model = attach.Find(kind == "drake" ? "model" : "default");
		if (model && model.TryGetComponent<MeshRenderer>(out var renderer))
		{
			var material = renderer.material;
			material.color = color;
			undo.Push(() => Object.Destroy(material));
			if (kind == "drake")
			{
				material.SetColor("_EmissionColor", color * new Color(1, 3, 1));
				if (attach.GetComponentInChildren<Light>() is Light light) light.color = color;
			}
		}
		var textureName = kind switch { "drake" => "newdragonegg", "chicken" => "newchickenegg", _ => "newrockyegg" };
		var original = PrefabManager.getAssetBundle().LoadAssetWithSubAssets("assets/lmty/" + textureName + ".png")
			.OfType<Sprite>().FirstOrDefault();
		if (!original) return;
		var texture = Utils.changeEggTex(original.texture, color, kind == "drake");
		var sprite = Sprite.Create(texture, original.rect, new Vector2(.5f, .5f));
		data.m_shared.m_icons = new[] { sprite };
		undo.Push(() => { Object.Destroy(sprite); Object.Destroy(texture); });
	}
}
