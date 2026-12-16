using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShipUpgrades
{
	internal struct Effects
	{
		internal float SailSpeed;

		internal float SailTurn;

		internal float OarSpeed;

		internal float OarTurn;

		internal float Health;

		internal float Impact;

		internal float Ram;

		public static Effects operator +(Effects a, Effects b)
		{
			return new Effects
			{
				SailSpeed = a.SailSpeed + b.SailSpeed,
				SailTurn = a.SailTurn + b.SailTurn,
				OarSpeed = a.OarSpeed + b.OarSpeed,
				OarTurn = a.OarTurn + b.OarTurn,
				Health = a.Health + b.Health,
				Impact = a.Impact + b.Impact,
				Ram = a.Ram + b.Ram
			};
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	internal static class LevelTooltipPatch
	{
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, ref string __result)
		{
			if (!(item?.m_dropPrefab == null) && __result != null && __result.Contains("@@IT_LEVEL@@"))
			{
				ShipUpgrade shipUpgrade = Find(item.m_dropPrefab.name);
				if (!(shipUpgrade == null))
				{
					ShipUpgrade u = new ShipUpgrade(shipUpgrade.Part, shipUpgrade.Variant, Math.Max(1, Math.Min(3, qualityLevel)), shipUpgrade.Biome);
					__result = __result.Replace("@@IT_LEVEL@@", string.Join("\n", EffectLines(EffectsOf(u))));
				}
			}
		}
	}

	[HarmonyPatch]
	internal static class ConsumePatch
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return from m in typeof(Player).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				where m.Name == "ConsumeItem" && m.ReturnType == typeof(bool) && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(ItemDrop.ItemData)) && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(Inventory))
				select m;
		}

		private static bool Prepare()
		{
			return TargetMethods().Any();
		}

		private static bool Prefix(Player __instance, object[] __args, ref bool __result)
		{
			if ((object)__instance != Player.m_localPlayer)
			{
				return true;
			}
			ItemDrop.ItemData itemData = __args.OfType<ItemDrop.ItemData>().FirstOrDefault();
			string text = ((itemData?.m_dropPrefab != null) ? itemData.m_dropPrefab.name : null);
			if (itemData == null || text == null)
			{
				return true;
			}
			Inventory inventory = __args.OfType<Inventory>().FirstOrDefault() ?? __instance.GetInventory();
			ShipUpgrade shipUpgrade = Find(text);
			if (shipUpgrade == null)
			{
				return true;
			}
			if (itemData.m_quality > shipUpgrade.Level)
			{
				shipUpgrade = new ShipUpgrade(shipUpgrade.Part, shipUpgrade.Variant, Math.Min(MaxLevel(shipUpgrade.Part), itemData.m_quality), shipUpgrade.Biome);
			}
			__result = false;
			if (KeyOf(__instance, "it.shipup.unlocked") == null)
			{
				return false;
			}
			if (IsUnlocked(__instance, shipUpgrade))
			{
				__instance.Message(MessageHud.MessageType.Center, Tr.T("You have unlocked this upgrade already."));
				return false;
			}
			Unlock(__instance, shipUpgrade);
			inventory.RemoveOneItem(itemData);
			__instance.Message(MessageHud.MessageType.Center, Tr.F("You learned {0}", NameOf(shipUpgrade)));
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UseItem")]
	internal static class ForgeSoundPatch
	{
		private static EffectList? _forge;

		private static GameObject? _holder;

		private static EffectList? Forge()
		{
			if (_forge != null)
			{
				return _forge;
			}
			GameObject gameObject = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab("fx_forge_hammer") : null) ?? ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("fx_forge_hammer") : null);
			if (gameObject == null)
			{
				return null;
			}
			if (_holder == null)
			{
				_holder = new GameObject("IT_ForgeStrike");
				_holder.SetActive(value: false);
				UnityEngine.Object.DontDestroyOnLoad(_holder);
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, _holder.transform);
			gameObject2.name = "IT_ForgeStrike_fx";
			ParticleSystemRenderer[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
			}
			ParticleSystem[] componentsInChildren2 = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
			}
			gameObject2.SetActive(value: true);
			EffectList effectList = new EffectList();
			effectList.m_effectPrefabs = new EffectList.EffectData[1]
			{
				new EffectList.EffectData
				{
					m_prefab = gameObject2,
					m_enabled = true
				}
			};
			_forge = effectList;
			return _forge;
		}

		private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out EffectList? __state)
		{
			__state = null;
			if ((object)__instance == Player.m_localPlayer && !(item?.m_dropPrefab == null) && !(Find(item.m_dropPrefab.name) == null))
			{
				EffectList effectList = Forge();
				if (effectList != null)
				{
					__state = __instance.m_consumeItemEffects;
					__instance.m_consumeItemEffects = effectList;
				}
			}
		}

		private static void Finalizer(Humanoid __instance, EffectList? __state)
		{
			if (__state != null)
			{
				__instance.m_consumeItemEffects = __state;
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetIcon")]
	internal static class QualityIconPatch
	{
		private static void Postfix(ItemDrop.ItemData __instance, ref Sprite __result)
		{
			if (__instance.m_quality <= 1 || __instance.m_dropPrefab == null)
			{
				return;
			}
			ShipUpgrade shipUpgrade = Find(__instance.m_dropPrefab.name);
			if (!(shipUpgrade == null))
			{
				Sprite sprite = ShipIcons.Of(new ShipUpgrade(shipUpgrade.Part, shipUpgrade.Variant, Math.Min(MaxLevel(shipUpgrade.Part), __instance.m_quality), shipUpgrade.Biome));
				if (sprite != null)
				{
					__result = sprite;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Piece), "SetCreator")]
	internal static class StampPatch
	{
		private static void Postfix(Piece __instance, long uid)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && uid == localPlayer.GetPlayerID() && IsUpgradable(__instance.gameObject))
			{
				string text = StampOf(localPlayer);
				ZNetView component = __instance.GetComponent<ZNetView>();
				if (text.Length != 0 && !(component == null) && component.IsValid() && component.IsOwner())
				{
					component.GetZDO().Set("it_shipup", text);
					__instance.GetComponent<ShipUpgradeState>()?.Refresh();
				}
			}
		}
	}

	[HarmonyPatch(typeof(Ship), "Awake")]
	internal static class ShipAwakePatch
	{
		private static void Postfix(Ship __instance)
		{
			if (IsUpgradable(__instance.gameObject) && __instance.GetComponent<ShipUpgradeState>() == null)
			{
				__instance.gameObject.AddComponent<ShipUpgradeState>();
			}
		}
	}

	[HarmonyPatch(typeof(WearNTear), "Damage")]
	internal static class ImpactPatch
	{
		private static void Prefix(WearNTear __instance, HitData hit)
		{
			if (hit != null && hit.m_hitType == HitData.HitType.Impact)
			{
				ShipUpgradeState component = __instance.GetComponent<ShipUpgradeState>();
				if (component != null && component.ImpactReduction > 0f)
				{
					hit.m_damage.Modify(1f - Mathf.Min(0.9f, component.ImpactReduction));
				}
			}
		}
	}

	internal sealed class ShipUpgradeState : MonoBehaviour
	{
		private Ship? _ship;

		private WearNTear? _wnt;

		private ZNetView? _view;

		private ImpactEffect? _impact;

		private string? _applied;

		private float _sail;

		private float _stearVel;

		private float _backward;

		private float _stear;

		private float _health;

		private ShipLooks.Handle? _looks;

		private ShipRam? _ram;

		internal float ImpactReduction { get; private set; }

		private void Awake()
		{
			_ship = GetComponent<Ship>();
			_wnt = GetComponent<WearNTear>();
			_view = GetComponent<ZNetView>();
			_impact = GetComponent<ImpactEffect>();
			if (_ship == null || _wnt == null)
			{
				enabled = false;
				return;
			}
			_sail = _ship.m_sailForceFactor;
			_stearVel = _ship.m_stearVelForceFactor;
			_backward = _ship.m_backwardForce;
			_stear = _ship.m_stearForce;
			_health = _wnt.m_health;
			InvokeRepeating("Refresh", 0.5f, 1f);
		}

		internal void Refresh()
		{
			try
			{
				if (!(_view == null) && _view.IsValid() && _view.GetZDO() != null)
				{
					string text = _view.GetZDO().GetString("it_shipup");
					if (!(text == _applied))
					{
						Apply(text);
						_applied = text;
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Ship upgrades: " + ex);
				_applied = _view?.GetZDO()?.GetString("it_shipup") ?? "";
			}
		}

		private void Apply(string stamp)
		{
			Ship ship = _ship;
			WearNTear wnt = _wnt;
			List<ShipUpgrade> list = Parse(stamp);
			Effects effects = default;
			foreach (ShipUpgrade item in list)
			{
				effects += EffectsOf(item);
			}
			ship.m_sailForceFactor = _sail * (1f + effects.SailSpeed);
			ship.m_stearVelForceFactor = _stearVel * (1f + effects.SailTurn);
			ship.m_backwardForce = _backward * (1f + effects.OarSpeed);
			ship.m_stearForce = _stear * (1f + effects.OarTurn);
			ImpactReduction = effects.Impact;
			float num = _health * (1f + effects.Health);
			if (!Mathf.Approximately(wnt.m_health, num))
			{
				if (_view.IsOwner())
				{
					float num2 = _view.GetZDO().GetFloat(ZDOVars.s_health, -1f);
					if (num2 >= wnt.m_health - 0.5f)
					{
						_view.GetZDO().Set(ZDOVars.s_health, num);
					}
				}
				wnt.m_health = num;
			}
			if (_ram == null)
			{
				_ram = gameObject.AddComponent<ShipRam>();
			}
			ShipLooks.HullBox(ship, out var hull);
			_ram.Setup(_impact, effects.Ram, hull.Max.z - 1.5f);
			_looks?.Remove();
			_looks = ShipLooks.Build(ship, list);
		}

		private void OnDestroy()
		{
			_looks?.Remove();
		}
	}

	internal sealed class ShipRam : MonoBehaviour
	{
		private ImpactEffect? _impact;

		private ZNetView? _view;

		private float _bonus;

		private float _bowZ;

		private float _next;

		internal void Setup(ImpactEffect? impact, float bonus, float bowZ)
		{
			_impact = impact;
			_bonus = bonus;
			_bowZ = bowZ;
			_view = GetComponent<ZNetView>();
		}

		private void OnCollisionEnter(Collision info)
		{
			if (_bonus <= 0f || _impact == null || _view == null || !_view.IsValid() || !_view.IsOwner() || info.contactCount == 0 || Time.time < _next || (_impact.m_triggerMask.value & (1 << info.collider.gameObject.layer)) == 0 || !ShipRamHitbox.TryContact(info, transform, _bowZ, out var contact))
			{
				return;
			}
			float magnitude = info.relativeVelocity.magnitude;
			if (magnitude < _impact.m_minVelocity)
			{
				return;
			}
			GameObject gameObject = Projectile.FindHitObject(contact.otherCollider);
			if (!(gameObject == null) && !(gameObject == base.gameObject))
			{
				IDestructible component = gameObject.GetComponent<IDestructible>();
				if (component != null && (!(component is Character character) || !character.IsPlayer() || _impact.m_damagePlayers) && (_impact.m_damageFish || !(gameObject.GetComponent<Fish>() != null)))
				{
					_next = Time.time + _impact.m_interval;
					HitData hitData = new HitData
					{
						m_point = contact.point,
						m_dir = -info.relativeVelocity.normalized,
						m_hitCollider = info.collider,
						m_toolTier = (short)_impact.m_toolTier,
						m_hitType = _impact.m_hitType
					};
					hitData.m_damage = _impact.m_damages.Clone();
					hitData.m_damage.Modify(_bonus * Utils.LerpStep(_impact.m_minVelocity, _impact.m_maxVelocity, magnitude));
					component.Damage(hitData);
				}
			}
		}
	}

	internal const string Prefix = "IT_Ship_";

	internal const string KitPrefab = "IT_ShipRepairKit";

	internal const string StampKey = "it_shipup";

	private const string CustomKey = "it.shipup.";

	internal const float SailOarsPerLevel = 0.04f;

	internal const float HullPerLevel = 0.075f;

	internal const float RamPerLevel = 0.075f;

	internal static readonly int[] SailCoins = new int[3] { 150, 300, 450 };

	private const int KitPrice = 100;

	private const int KitReputation = 1;

	private const int LanternPrice = 300;

	private const int LanternReputation = 2;

	internal static readonly string[] Biomes = new string[7] { "meadows", "blackforest", "swamp", "mountains", "plains", "mistlands", "ashlands" };

	internal static readonly string[] BiomeNames = new string[7]
	{
		Tr.N("Meadows"),
		Tr.N("Black Forest"),
		Tr.N("Swamp"),
		Tr.N("Mountains"),
		Tr.N("Plains"),
		Tr.N("Mistlands"),
		Tr.N("Ashlands")
	};

	internal static readonly Color[] BiomeColors = new Color[7]
	{
		new Color32(86, 123, 62, byte.MaxValue),
		new Color32(26, 65, 64, byte.MaxValue),
		new Color32(83, 89, 48, byte.MaxValue),
		new Color32(77, 125, 164, byte.MaxValue),
		new Color32(166, 113, 46, byte.MaxValue),
		new Color32(78, 70, 120, byte.MaxValue),
		new Color32(155, 56, 49, byte.MaxValue)
	};

	internal static readonly string[] SailOarsVariants = new string[3] { "speed", "maneuver", "balanced" };

	internal static readonly string[] HullVariants = new string[3] { "health", "impact", "balanced" };

	private static readonly Dictionary<ShipPart, string> PartNames = new Dictionary<ShipPart, string>
	{
		[ShipPart.Sail] = Tr.N("Sail"),
		[ShipPart.Oars] = Tr.N("Oars"),
		[ShipPart.Hull] = Tr.N("Hull"),
		[ShipPart.Bow] = Tr.N("Bow ram"),
		[ShipPart.Lantern] = Tr.N("Bow lantern")
	};

	private static readonly Dictionary<string, string> VariantNames = new Dictionary<string, string>
	{
		["speed"] = Tr.N("Speed"),
		["maneuver"] = Tr.N("Manoeuvrability"),
		["balanced"] = Tr.N("Balanced"),
		["health"] = Tr.N("Hitpoints"),
		["impact"] = Tr.N("Impact resistance")
	};

	internal static readonly string[] LanternVariants = new string[3] { "lantern", "dn", "hooded" };

	private static (float Range, float Intensity)? _wallLantern;

	private static bool _wallLanternRead;

	private static readonly Dictionary<string, ShipUpgrade> ById = All().ToDictionary((ShipUpgrade u) => u.Prefab, StringComparer.Ordinal);

	private const string LevelMarker = "@@IT_LEVEL@@";

	private const string ScopeMarker = "it.shipup.scope";

	private const string UnlockedKey = "it.shipup.unlocked";

	internal static IEnumerable<ShipUpgrade> All()
	{
		string[] biomes = Biomes;
		foreach (string biome in biomes)
		{
			string[] sailOarsVariants = SailOarsVariants;
			foreach (string v in sailOarsVariants)
			{
				for (int l = 1; l <= 3; l++)
				{
					yield return new ShipUpgrade(ShipPart.Sail, v, l, biome);
				}
			}
		}
		biomes = SailOarsVariants;
		foreach (string biome in biomes)
		{
			for (int j = 1; j <= 3; j++)
			{
				yield return new ShipUpgrade(ShipPart.Oars, biome, j);
			}
		}
		biomes = HullVariants;
		foreach (string biome in biomes)
		{
			for (int j = 1; j <= 3; j++)
			{
				yield return new ShipUpgrade(ShipPart.Hull, biome, j);
			}
		}
		for (int i = 1; i <= 3; i++)
		{
			yield return new ShipUpgrade(ShipPart.Bow, "ram", i);
		}
		biomes = LanternVariants;
		foreach (string biome in biomes)
		{
			for (int j = 1; j <= 2; j++)
			{
				yield return new ShipUpgrade(ShipPart.Lantern, biome, j);
			}
		}
	}

	internal static string VanillaLantern(string variant)
	{
		if (!(variant == "dn"))
		{
			if (!(variant == "hooded"))
			{
				return "Lantern";
			}
			return "Lantern_hooded";
		}
		return "Lantern_DN";
	}

	internal static int MaxLevel(ShipPart part)
	{
		if (part != ShipPart.Lantern)
		{
			return 3;
		}
		return 2;
	}

	internal static int LanternMistRadius(string variant)
	{
		if (!(variant == "dn"))
		{
			if (!(variant == "hooded"))
			{
				return 4;
			}
			return 6;
		}
		return 5;
	}

	internal static float LightFactor(string variant)
	{
		if (!(variant == "dn"))
		{
			return 1.2f;
		}
		return 1.6f;
	}

	internal static (float Range, float Intensity)? WallLanternLight()
	{
		if (_wallLanternRead)
		{
			return _wallLantern;
		}
		GameObject gameObject = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab("piece_dvergr_lantern") : null);
		if (gameObject == null)
		{
			return null;
		}
		Light light = (from l in gameObject.GetComponentsInChildren<Light>(includeInactive: true)
			orderby l.range descending
			select l).FirstOrDefault();
		_wallLanternRead = true;
		if (light == null)
		{
			Plugin.Log.LogWarning("Ship lanterns: the game's piece_dvergr_lantern has no light; the plain and the Dverger lantern keep a 4 m light.");
			return null;
		}
		_wallLantern = (light.range, light.intensity);
		Plugin.Log.LogDebug($"Ship lanterns: the Dvergr wall lantern (piece_dvergr_lantern) shines {light.range:0.0} m at intensity {light.intensity:0.00}.");
		return _wallLantern;
	}

	internal static int LanternRadius(string variant)
	{
		if (variant == "hooded")
		{
			return Mathf.RoundToInt(11f * LightFactor(variant));
		}
		(float, float)? tuple = WallLanternLight();
		return Mathf.RoundToInt((tuple.HasValue ? tuple.Value.Item1 : 4f) * LightFactor(variant));
	}

	internal static float LanternIntensity(string variant, float own)
	{
		(float, float)? tuple = WallLanternLight();
		return (tuple.HasValue ? tuple.Value.Item2 : own) * LightFactor(variant);
	}

	internal static int LanternWisps(string variant)
	{
		if (!(variant == "dn"))
		{
			if (!(variant == "hooded"))
			{
				return 2;
			}
			return 4;
		}
		return 3;
	}

	internal static string LanternName(string variant)
	{
		GameObject gameObject = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab(VanillaLantern(variant)) : null);
		string text = ((!(gameObject != null)) ? "" : (gameObject.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? ""));
		if (text.Length <= 0 || Localization.instance == null)
		{
			return Tr.T("Bow lantern");
		}
		return Localization.instance.Localize(text);
	}

	internal static ShipUpgrade? Find(string? prefab)
	{
		if (prefab == null || !ById.TryGetValue(prefab, out ShipUpgrade value))
		{
			return null;
		}
		return value;
	}

	internal static string Roman(int level)
	{
		return level switch
		{
			1 => "I",
			2 => "II",
			_ => "III",
		};
	}

	internal static string BiomeName(string biome)
	{
		return Tr.T(BiomeNames[Math.Max(0, Array.IndexOf(Biomes, biome))]);
	}

	internal static string NameOf(ShipUpgrade u)
	{
		return u.Part switch
		{
			ShipPart.Bow => Tr.F("Bow ram {0}", Roman(u.Level)),
			ShipPart.Lantern => (u.Level >= 2) ? Tr.F("{0} with wisps", LanternName(u.Variant)) : LanternName(u.Variant),
			ShipPart.Sail => Tr.F("{0}: {1} {2} ({3})", Tr.T(PartNames[u.Part]), Tr.T(VariantNames[u.Variant]), Roman(u.Level), BiomeName(u.Biome)),
			_ => Tr.F("{0}: {1} {2}", Tr.T(PartNames[u.Part]), Tr.T(VariantNames[u.Variant]), Roman(u.Level)),
		};
	}

	internal static string PartName(ShipPart part)
	{
		return Tr.T(PartNames[part]);
	}

	private static string? CorePrefab(string biome)
	{
		return RelicCatalog.All.Where((RelicDefinition c) => c.Kind == RelicKind.Core).FirstOrDefault((RelicDefinition c) => string.Equals(c.Id.Substring(0, c.Id.Length - "Core".Length), biome, StringComparison.OrdinalIgnoreCase))?.Prefab;
	}

	internal static int Reputation(ShipPart part, int level)
	{
		if (part != ShipPart.Lantern)
		{
			return (new int[3] { 2, 3, 5 })[Math.Max(1, Math.Min(3, level)) - 1];
		}
		return 2;
	}

	internal static string SellerBiome(ShipUpgrade u)
	{
		if (u.Part != ShipPart.Sail)
		{
			if (u.Part != ShipPart.Lantern)
			{
				return "blackforest";
			}
			return "mistlands";
		}
		return u.Biome;
	}

	internal static string CoreBiome(ShipUpgrade u, int level)
	{
		int num = Math.Max(1, Math.Min(3, level)) - 1;
		return u.Part switch
		{
			ShipPart.Sail => u.Biome,
			ShipPart.Lantern => "mistlands",
			ShipPart.Oars => (new string[3] { "blackforest", "mountains", "mistlands" })[num],
			ShipPart.Hull => (new string[3] { "blackforest", "swamp", "mountains" })[num],
			_ => (new string[3] { "blackforest", "mountains", "plains" })[num],
		};
	}

	private static int CoreAmount(ShipUpgrade u, int level)
	{
		if (u.Part != ShipPart.Oars || level != 3)
		{
			return level;
		}
		return 2;
	}

	internal static List<string> AllowedBiomes(ShipUpgrade u, int level)
	{
		return new string[2]
		{
			SellerBiome(u),
			CoreBiome(u, level)
		}.Distinct().ToList();
	}

	internal static List<(string Prefab, int[] Amounts)> CostsFor(ShipUpgrade u)
	{
		List<(string Prefab, int[] Amounts)> costs = new List<(string, int[])>();
		for (int i = ((u.Part != ShipPart.Lantern) ? 1 : 2); i <= MaxLevel(u.Part); i++)
		{
			string text = CorePrefab(CoreBiome(u, i));
			if (text != null)
			{
				Add(text, i, CoreAmount(u, i));
			}
		}
		(string, int, int, int)[] array = u.Part switch
		{
			ShipPart.Sail => new (string, int, int, int)[7]
			{
				("DeerHide", 20, 20, 20),
				("LeatherScraps", 10, 0, 0),
				("BronzeNails", 15, 0, 0),
				("WolfPelt", 0, 15, 0),
				("IronNails", 0, 20, 0),
				("LoxPelt", 0, 0, 15),
				("LinenThread", 0, 0, 20)
			},
			ShipPart.Oars => new (string, int, int, int)[6]
			{
				("RoundLog", 40, 40, 0),
				("Tin", 10, 10, 0),
				("Bronze", 10, 0, 0),
				("Silver", 0, 10, 10),
				("YggdrasilWood", 0, 0, 30),
				("Sap", 0, 0, 10)
			},
			ShipPart.Lantern => new (string, int, int, int)[1] { ("Wisp", 0, 15, 0) },
			ShipPart.Hull => new (string, int, int, int)[8]
			{
				("ShieldBronzeBuckler", 4, 0, 0),
				("ShieldIronBuckler", 0, 4, 0),
				("ShieldSilver", 0, 0, 4),
				("BronzeNails", 30, 0, 0),
				("IronNails", 0, 30, 50),
				("RoundLog", 20, 0, 0),
				("ElderBark", 0, 20, 0),
				("Obsidian", 0, 0, 15)
			},
			_ => new (string, int, int, int)[7]
			{
				("Bronze", 20, 0, 0),
				("BronzeNails", 20, 0, 0),
				("RoundLog", 20, 20, 0),
				("FineWood", 0, 0, 20),
				("Silver", 0, 20, 0),
				("IronNails", 0, 20, 20),
				("BlackMetal", 0, 0, 20)
			},
		};
		for (int j = 0; j < array.Length; j++)
		{
			var (prefab, num, num2, num3) = array[j];
			if (num > 0)
			{
				Add(prefab, 1, num);
			}
			if (num2 > 0)
			{
				Add(prefab, 2, num2);
			}
			if (num3 > 0)
			{
				Add(prefab, 3, num3);
			}
		}
		if (u.Part != ShipPart.Lantern)
		{
			for (int k = 1; k <= 3; k++)
			{
				Add("Coins", k, SailCoins[k - 1]);
			}
		}
		return costs;
		void Add(string text2, int level, int amount)
		{
			int num4 = costs.FindIndex(((string Prefab, int[] Amounts) c) => c.Prefab == text2);
			if (num4 < 0)
			{
				costs.Add((text2, new int[3]));
				num4 = costs.Count - 1;
			}
			costs[num4].Amounts[level - 1] += amount;
		}
	}

	internal static string ChoiceLabel(ShipUpgrade u)
	{
		return u.Part switch
		{
			ShipPart.Bow => Tr.F("Bow ram {0}", Roman(u.Level)),
			ShipPart.Lantern => NameOf(u),
			ShipPart.Sail => Tr.T(VariantNames[u.Variant]) + " " + Roman(u.Level) + " (" + BiomeName(u.Biome) + ")",
			_ => Tr.T(VariantNames[u.Variant]) + " " + Roman(u.Level),
		};
	}

	internal static Effects EffectsOf(ShipUpgrade u)
	{
		Effects result = default;
		float num = 0.04f * (float)u.Level;
		float num2 = 0.075f * (float)u.Level;
		switch (u.Part)
		{
		case ShipPart.Sail:
			if (u.Variant != "maneuver")
			{
				result.SailSpeed = ((u.Variant == "balanced") ? (num / 2f) : num);
			}
			if (u.Variant != "speed")
			{
				result.SailTurn = ((u.Variant == "balanced") ? (num / 2f) : num);
			}
			break;
		case ShipPart.Oars:
			if (u.Variant != "maneuver")
			{
				result.OarSpeed = ((u.Variant == "balanced") ? (num / 2f) : num);
			}
			if (u.Variant != "speed")
			{
				result.OarTurn = ((u.Variant == "balanced") ? (num / 2f) : num);
			}
			break;
		case ShipPart.Hull:
			if (u.Variant != "impact")
			{
				result.Health = ((u.Variant == "balanced") ? (num2 / 2f) : num2);
			}
			if (u.Variant != "health")
			{
				result.Impact = ((u.Variant == "balanced") ? (num2 / 2f) : num2);
			}
			break;
		case ShipPart.Bow:
			result.Ram = 0.075f * (float)u.Level;
			break;
		}
		return result;
	}

	private static string Pct(float v)
	{
		return (v * 100f).ToString("0.#", CultureInfo.InvariantCulture);
	}

	internal static IEnumerable<string> EffectLines(Effects e)
	{
		if (e.SailSpeed > 0f)
		{
			yield return Tr.T("Sailing speed") + ": <color=yellow>+" + Pct(e.SailSpeed) + "%</color>";
		}
		if (e.SailTurn > 0f)
		{
			yield return Tr.T("Sailing manoeuvrability") + ": <color=yellow>+" + Pct(e.SailTurn) + "%</color>";
		}
		if (e.OarSpeed > 0f)
		{
			yield return Tr.T("Rowing speed") + ": <color=yellow>+" + Pct(e.OarSpeed) + "%</color>";
		}
		if (e.OarTurn > 0f)
		{
			yield return Tr.T("Rowing manoeuvrability") + ": <color=yellow>+" + Pct(e.OarTurn) + "%</color>";
		}
		if (e.Health > 0f)
		{
			yield return Tr.T("Hitpoints") + ": <color=yellow>+" + Pct(e.Health) + "%</color>";
		}
		if (e.Impact > 0f)
		{
			yield return Tr.T("Collision damage taken") + ": <color=yellow>-" + Pct(e.Impact) + "%</color>";
		}
		if (e.Ram > 0f)
		{
			yield return Tr.T("Ramming damage") + ": <color=yellow>+" + Pct(e.Ram) + "%</color>";
		}
	}

	private static string LanternItemName(ShipUpgrade u)
	{
		return PrefabManager.Instance.GetPrefab(VanillaLantern(u.Variant))?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? NameOf(u);
	}

	internal static string ItemNameOf(ShipUpgrade u)
	{
		return u.Part switch
		{
			ShipPart.Lantern => NameOf(u),
			ShipPart.Bow => PartName(u.Part),
			ShipPart.Sail => PartName(u.Part) + ": " + Tr.T(VariantNames[u.Variant]) + " (" + BiomeName(u.Biome) + ")",
			_ => PartName(u.Part) + ": " + Tr.T(VariantNames[u.Variant]),
		};
	}

	private static IEnumerable<string> LevelLines(ShipUpgrade u)
	{
		Effects[] e = new Effects[3]
		{
			EffectsOf(u),
			EffectsOf(new ShipUpgrade(u.Part, u.Variant, 2, u.Biome)),
			EffectsOf(new ShipUpgrade(u.Part, u.Variant, 3, u.Biome))
		};
		if (e[0].SailSpeed > 0f)
		{
			yield return Tr.T("Sailing speed") + ": <color=yellow>" + Three((Effects x) => x.SailSpeed, "+") + "</color>";
		}
		if (e[0].SailTurn > 0f)
		{
			yield return Tr.T("Sailing manoeuvrability") + ": <color=yellow>" + Three((Effects x) => x.SailTurn, "+") + "</color>";
		}
		if (e[0].OarSpeed > 0f)
		{
			yield return Tr.T("Rowing speed") + ": <color=yellow>" + Three((Effects x) => x.OarSpeed, "+") + "</color>";
		}
		if (e[0].OarTurn > 0f)
		{
			yield return Tr.T("Rowing manoeuvrability") + ": <color=yellow>" + Three((Effects x) => x.OarTurn, "+") + "</color>";
		}
		if (e[0].Health > 0f)
		{
			yield return Tr.T("Hitpoints") + ": <color=yellow>" + Three((Effects x) => x.Health, "+") + "</color>";
		}
		if (e[0].Impact > 0f)
		{
			yield return Tr.T("Collision damage taken") + ": <color=yellow>" + Three((Effects x) => x.Impact, "-") + "</color>";
		}
		if (e[0].Ram > 0f)
		{
			yield return Tr.T("Ramming damage") + ": <color=yellow>" + Three((Effects x) => x.Ram, "+") + "</color>";
		}
		string Three(Func<Effects, float> pick, string sign)
		{
			return string.Join(" / ", e.Select((Effects x) => sign + Pct(pick(x)) + "%"));
		}
	}

	internal static string LanternEffect(ShipUpgrade u)
	{
		if (!(u.Variant == "hooded"))
		{
			return Tr.F("Light all round: {0} m", LanternRadius(u.Variant));
		}
		return Tr.F("Beam ahead: {0} m", LanternRadius(u.Variant));
	}

	internal static string ShortInfo(ShipUpgrade u)
	{
		if (u.Part != ShipPart.Lantern)
		{
			return string.Join("\n", EffectLines(EffectsOf(u)));
		}
		return LanternEffect(u);
	}

	internal static IEnumerable<string> DeltaLines(ShipUpgrade now, ShipUpgrade next)
	{
		Effects a = EffectsOf(now);
		Effects b = EffectsOf(next);
		if (b.SailSpeed > 0f)
		{
			yield return Line(Tr.T("Sailing speed"), a.SailSpeed, b.SailSpeed, "+");
		}
		if (b.SailTurn > 0f)
		{
			yield return Line(Tr.T("Sailing manoeuvrability"), a.SailTurn, b.SailTurn, "+");
		}
		if (b.OarSpeed > 0f)
		{
			yield return Line(Tr.T("Rowing speed"), a.OarSpeed, b.OarSpeed, "+");
		}
		if (b.OarTurn > 0f)
		{
			yield return Line(Tr.T("Rowing manoeuvrability"), a.OarTurn, b.OarTurn, "+");
		}
		if (b.Health > 0f)
		{
			yield return Line(Tr.T("Hitpoints"), a.Health, b.Health, "+");
		}
		if (b.Impact > 0f)
		{
			yield return Line(Tr.T("Collision damage taken"), a.Impact, b.Impact, "-");
		}
		if (b.Ram > 0f)
		{
			yield return Line(Tr.T("Ramming damage"), a.Ram, b.Ram, "+");
		}
		if (now.Part == ShipPart.Lantern)
		{
			yield return Tr.T("Wisps push the mist away");
		}
		static string Line(string label, float from, float to, string sign)
		{
			return label + ": <color=yellow>" + sign + Pct(from) + "% > " + sign + Pct(to) + "%</color>";
		}
	}

	internal static List<(string Prefab, int Amount)> CostOf(ShipUpgrade u, int level)
	{
		return (from c in CostsFor(u)
			where c.Amounts[Math.Max(0, Math.Min(2, level - 1))] > 0
			select (Prefab: c.Prefab, c.Amounts[Math.Max(0, Math.Min(2, level - 1))])).ToList();
	}

	private static string TraderNames(string biome)
	{
		int tier = Math.Max(0, Array.IndexOf(Biomes, biome));
		List<string> list = (from t in TraderRegistry.Traders
			where !t.IsLegendary && t.BiomeTier == tier
			select Tr.T(t.Name)).ToList();
		if (list.Count != 2)
		{
			return string.Join(", ", list);
		}
		return Tr.F("{0} and {1}", list[0], list[1]);
	}

	private static string SailLore(string biome)
	{
		return biome switch
		{
			"meadows" => Tr.T("The first sail a young captain trusts to the wind: plain hide, honest stitches."),
			"blackforest" => Tr.T("Dark hide and tarred thread, made to run before the storms of the forest coast."),
			"swamp" => Tr.T("A sail stained green by the marsh, damp and stubborn, that still catches every breath of wind."),
			"mountains" => Tr.T("Stiff, frost-bitten hide that sings in the wind off the high peaks."),
			"plains" => Tr.T("Wide, sun-scorched hide stitched by caravan hands used to long roads and long crossings."),
			"mistlands" => Tr.T("Fine, light cloth woven in the mist, thin as a rumour and as fast."),
			_ => Tr.T("A scorched, sooty sail that does not fear the burning coast."),
		};
	}

	internal static string LoreOf(ShipUpgrade u)
	{
		return u.Part switch
		{
			ShipPart.Sail => SailLore(u.Biome) + " " + Tr.F("The traders of the {0}, {1}, teach it.", BiomeName(u.Biome), TraderNames(u.Biome)),
			ShipPart.Oars => Tr.T("Long oars of seasoned wood, balanced by hands that know the swell. A steady stroke is half the voyage."),
			ShipPart.Hull => Tr.T("Bucklers bolted along the planking, so that the hull takes the blow before the crew does."),
			ShipPart.Bow => Tr.T("A beak of metal on the stem. A ship that wears it does not go around what stands in its way."),
			_ => Tr.T("A light on a post at the bow, for the nights when the sea gives nothing but fog."),
		};
	}

	private static string DescriptionOf(ShipUpgrade u)
	{
		return LoreOf(u) + "\n\n" + ((u.Part == ShipPart.Lantern) ? LanternEffect(u) : "@@IT_LEVEL@@") + "\n\n" + Tr.T("Using the scroll teaches you this ship upgrade.");
	}

	internal static bool TooltipOf(ShipUpgrade u, out string topic, out string text)
	{
		topic = (text = "");
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(new ShipUpgrade(u.Part, u.Variant, 1, u.Biome).Prefab) : null);
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			return false;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = gameObject;
		itemData.m_quality = Math.Max(1, Math.Min(MaxLevel(u.Part), u.Level));
		topic = itemData.m_shared.m_name;
		string learn = Tr.T("Using the scroll teaches you this ship upgrade.");
		List<string> list = (from l in itemData.GetTooltip().Split('\n')
			where !l.Contains(learn) && !l.Contains("$item_weight") && !l.Contains("$item_crafter") && !l.Contains("$item_crafted")
			select l).ToList();
		while (list.Count > 0 && list[list.Count - 1].Trim().Length == 0)
		{
			list.RemoveAt(list.Count - 1);
		}
		for (int num = list.Count - 1; num > 0; num--)
		{
			if (list[num].Trim().Length == 0 && list[num - 1].Trim().Length == 0)
			{
				list.RemoveAt(num);
			}
		}
		text = string.Join("\n", list);
		return true;
	}

	private static Color TintOf(ShipUpgrade u)
	{
		return ShipIcons.ColourOf(u);
	}

	internal static Color VariantColor(string variant, Color first, Color second, Color third)
	{
		switch (variant)
		{
		default:
			return third;
		case "maneuver":
		case "impact":
			return second;
		case "speed":
		case "health":
			return first;
		}
	}

	internal static void Start(Plugin plugin)
	{
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	private static GameObject? Clone(GameObject source, string prefab, string name, string description, Color tint, ShipUpgrade? upgrade = null)
	{
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(prefab, source);
		if (upgrade == null || upgrade.Part != ShipPart.Lantern)
		{
			WorldItemPhysics.NormalizeClone(gameObject);
		}
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(source.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		sharedData.m_name = name;
		sharedData.m_description = description;
		sharedData.m_maxStackSize = 1;
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
		sharedData.m_value = 0;
		sharedData.m_movementModifier = 0f;
		sharedData.m_consumeStatusEffect = null;
		ItemKit.Apply(sharedData, prefab, ItemRole.Loot);
		Sprite sprite = ((upgrade != null) ? ShipIcons.Of(upgrade) : null);
		if (sprite != null)
		{
			sharedData.m_icons = new Sprite[1] { sprite };
		}
		else if (sharedData.m_icons != null && sharedData.m_icons.Length != 0)
		{
			sharedData.m_icons = new Sprite[1] { QuestItems.LetterIcon(tint, sharedData.m_icons[0]) };
		}
		sharedData.m_maxQuality = ((!(upgrade != null)) ? 1 : MaxLevel(upgrade.Part));
		if (upgrade == null || upgrade.Part != ShipPart.Lantern)
		{
			QuestItems.ScrollGlow(gameObject, tint, Color.Lerp(tint, Color.white, 0.4f));
		}
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			return null;
		}
		return gameObject;
	}

	private static void Register()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_EnhancementScroll_embers");
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
		{
			Plugin.Log.LogError("Ship upgrades: the scroll to copy is missing.");
			return;
		}
		int num = 0;
		foreach (ShipUpgrade item in All())
		{
			if (item.Level > 1)
			{
				continue;
			}
			try
			{
				if (Clone((item.Part == ShipPart.Lantern) ? (PrefabManager.Instance.GetPrefab(VanillaLantern(item.Variant)) ?? prefab) : prefab, item.Prefab, (item.Part == ShipPart.Lantern) ? LanternItemName(item) : ItemNameOf(item), DescriptionOf(item), TintOf(item), item) != null)
				{
					num++;
				}
				else
				{
					Plugin.Log.LogError("Ship upgrade registration rejected: " + item.Prefab);
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Ship upgrade " + item.Prefab + ": " + ex);
			}
		}
		try
		{
			if (ShipRepairKit.Register())
			{
				num++;
			}
		}
		catch (Exception ex2)
		{
			Plugin.Log.LogError("Ship repair kit: " + ex2);
		}
		Plugin.Log.LogDebug($"Ship upgrades registered: {num}.");
	}

	internal static void AddOffers(List<TraderOfferDefinition> list)
	{
		foreach (ShipUpgrade item in All())
		{
			if (item.Part == ShipPart.Lantern && !(item.Variant != "hooded") && item.Level == 1)
			{
				list.Add(new TraderOfferDefinition("legendary_mieteg", item.Prefab, 300, 1, 0, NameOf(item), 2));
			}
		}
		list.Add(new TraderOfferDefinition("legendary_mieteg", "IT_ShipRepairKit", 100, 1, 0, Tr.T("Ship repair kit")));
	}

	private static string? KeyOf(Player player, string key)
	{
		if (player == null || player.m_customData == null)
		{
			return null;
		}
		WorldScopeRules.Knowledge knowledge = CharacterScope.State(out string tag, out bool keeps);
		if (knowledge == WorldScopeRules.Knowledge.Known && !player.m_customData.ContainsKey(WorldScopeRules.Scoped("it.shipup.scope", tag)))
		{
			List<string> list = new List<string> { "it.shipup.unlocked" };
			foreach (ShipPart value in Enum.GetValues(typeof(ShipPart)))
			{
				list.Add("it.shipup." + value);
			}
			int num = WorldScopeRules.FirstTime(player.m_customData, "it.shipup.scope", list, tag, keeps);
			Plugin.Log.LogInfo(keeps ? $"Ship upgrades, world {tag}: it was there before, the character starts with what it had learnt and chosen ({num} record(s) copied) and counts apart from now on." : ("Ship upgrades, world " + tag + ": a new world, nothing is learnt and nothing is chosen here."));
		}
		return WorldScopeRules.KeyToUse(knowledge, key, tag);
	}

	private static ShipUpgrade? Fitted(Player player, ShipPart part)
	{
		string text = KeyOf(player, "it.shipup." + part);
		if (text == null || !player.m_customData.TryGetValue(text, out var value) || string.IsNullOrEmpty(value))
		{
			return null;
		}
		return ParseOne(part, value);
	}

	private static ShipUpgrade? ParseOne(ShipPart part, string value)
	{
		string[] array = value.Split(':');
		if (array.Length < 2 || !int.TryParse(array[1], out var result))
		{
			return null;
		}
		return new ShipUpgrade(part, array[0], Math.Max(1, Math.Min(3, result)), (array.Length > 2) ? array[2] : "");
	}

	private static string Encode(ShipUpgrade u)
	{
		return u.Variant + ":" + u.Level + ((u.Biome.Length > 0) ? (":" + u.Biome) : "");
	}

	private static void Fit(Player player, ShipUpgrade u)
	{
		string text = KeyOf(player, "it.shipup." + u.Part);
		if (text != null)
		{
			player.m_customData[text] = Encode(u);
		}
	}

	private static HashSet<string> UnlockedIds(Player player)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		string text = KeyOf(player, "it.shipup.unlocked");
		if (text != null && player.m_customData.TryGetValue(text, out var value) && !string.IsNullOrEmpty(value))
		{
			string[] array = value.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (string item in array)
			{
				hashSet.Add(item);
			}
		}
		return hashSet;
	}

	internal static bool IsUnlocked(Player player, ShipUpgrade u)
	{
		return UnlockedIds(player).Contains(u.Id);
	}

	private static void Unlock(Player player, ShipUpgrade u)
	{
		string text = KeyOf(player, "it.shipup.unlocked");
		if (text != null)
		{
			HashSet<string> hashSet = UnlockedIds(player);
			hashSet.Add(u.Id);
			player.m_customData[text] = string.Join(";", hashSet);
		}
	}

	internal static List<ShipUpgrade> Choices(Player player, ShipPart part)
	{
		HashSet<string> ids = UnlockedIds(player);
		return (from u in All()
			where u.Part == part && ids.Contains(u.Id)
			group u by (Variant: u.Variant, Biome: u.Biome) into g
			select g.OrderByDescending((ShipUpgrade u) => u.Level).First()).ToList();
	}

	internal static void UpgradeTo(Player player, ShipUpgrade baseUpgrade, int level)
	{
		ShipUpgrade shipUpgrade = new ShipUpgrade(baseUpgrade.Part, baseUpgrade.Variant, Math.Max(1, Math.Min(MaxLevel(baseUpgrade.Part), level)), baseUpgrade.Biome);
		Unlock(player, shipUpgrade);
		ShipUpgrade shipUpgrade2 = Fitted(player, shipUpgrade.Part);
		if (shipUpgrade2 != null && shipUpgrade2.Variant == shipUpgrade.Variant && shipUpgrade2.Biome == shipUpgrade.Biome && shipUpgrade2.Level < shipUpgrade.Level)
		{
			Fit(player, shipUpgrade);
		}
	}

	internal static ShipUpgrade? FittedOf(Player player, ShipPart part)
	{
		return Fitted(player, part);
	}

	internal static void Choose(Player player, ShipUpgrade u)
	{
		if (IsUnlocked(player, u))
		{
			Fit(player, u);
		}
	}

	internal static void Remove(Player player, ShipPart part)
	{
		string text = KeyOf(player, "it.shipup." + part);
		if (text != null)
		{
			player.m_customData.Remove(text);
		}
	}

	internal static Effects TotalOf(Player player)
	{
		Effects result = default;
		foreach (ShipPart value in Enum.GetValues(typeof(ShipPart)))
		{
			ShipUpgrade shipUpgrade = Fitted(player, value);
			if ((object)shipUpgrade != null)
			{
				result += EffectsOf(shipUpgrade);
			}
		}
		return result;
	}

	internal static string StampOf(Player player)
	{
		List<string> list = new List<string>();
		foreach (ShipPart value in Enum.GetValues(typeof(ShipPart)))
		{
			ShipUpgrade shipUpgrade = Fitted(player, value);
			if ((object)shipUpgrade != null)
			{
				list.Add(value.ToString().ToLowerInvariant() + "=" + Encode(shipUpgrade));
			}
		}
		return string.Join(";", list);
	}

	internal static List<ShipUpgrade> Parse(string stamp)
	{
		List<ShipUpgrade> list = new List<ShipUpgrade>();
		string[] array = (stamp ?? "").Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('=');
			if (array2.Length == 2 && Enum.TryParse<ShipPart>(array2[0], ignoreCase: true, out var result))
			{
				ShipUpgrade shipUpgrade = ParseOne(result, array2[1]);
				if ((object)shipUpgrade != null)
				{
					list.Add(shipUpgrade);
				}
			}
		}
		return list;
	}

	internal static bool IsUpgradable(GameObject ship)
	{
		string prefabName = Utils.GetPrefabName(ship);
		if (!(prefabName == "Karve"))
		{
			return prefabName == "VikingShip";
		}
		return true;
	}
}
