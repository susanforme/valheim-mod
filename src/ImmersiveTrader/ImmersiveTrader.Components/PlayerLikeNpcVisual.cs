using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class PlayerLikeNpcVisual : MonoBehaviour
{
	[Serializable]
	public sealed class TraderOutfit
	{
		public string Helmet = "";

		public string Chest = "";

		public string Legs = "";

		public string RightHand = "";

		public string LeftHand = "";

		public string Cape = "";

		public string Hair = "";

		public string Beard = "";
	}

	public string TraderId = string.Empty;

	private Transform? _playerVisual;

	private string _rightHand = string.Empty;

	private string _leftHand = string.Empty;

	private bool _stowed;

	private readonly List<Renderer> _shell = new List<Renderer>();

	private int _hierarchy = -1;

	private static bool _crownFixed;

	private static readonly Dictionary<string, (string Chest, string Legs)> TestOutfits = new Dictionary<string, (string, string)>
	{
		["midka"] = ("ArmorRootChest", "ArmorRootLegs"),
		["grimvald"] = ("ArmorTrollLeatherChest", "ArmorTrollLeatherLegs"),
		["rudy_warg"] = ("ArmorBerserkerChest", "ArmorBerserkerLegs"),
		["mokra_dzika"] = ("ArmorRootChest", "ArmorRootLegs"),
		["encek"] = ("ArmorDeepNorthHeavyChest", "ArmorDeepNorthHeavylegs"),
		["hrothgar"] = ("ArmorWolfChest", "ArmorWolfLegs"),
		["ylva_frost"] = ("IT_FrostboundWandererChest", "IT_FrostboundWandererLegs"),
		["bjarki_goldtooth"] = ("ArmorPaddedCuirass", "ArmorPaddedGreaves"),
		["ragnar_turnipson"] = ("ArmorPaddedCuirass", "ArmorPaddedGreaves"),
		["cmok"] = ("ArmorFlametalChest", "ArmorFlametalLegs"),
		["grelka"] = ("ArmorCarapaceChest", "ArmorCarapaceLegs"),
		["spalony_zenek"] = ("ArmorFlametalChest", "ArmorFlametalLegs"),
		["skjold_cinderborn"] = ("ArmorMageChest_Ashlands", "ArmorMageLegs_Ashlands"),
		["legendary_mieteg"] = ("ArmorMageChest", "ArmorMageLegs")
	};

	private static readonly Dictionary<string, Color> TestHairColor = new Dictionary<string, Color>
	{
		["rudy_warg"] = new Color(0.8f, 0.32f, 0.08f),
		["ylva_frost"] = new Color(0.95f, 0.78f, 0.42f),
		["grelka"] = new Color(0.07f, 0.06f, 0.05f)
	};

	private static readonly HashSet<string> Women = new HashSet<string> { "mokra_dzika", "ylva_frost", "grelka" };

	private static readonly Dictionary<string, string> TestHelmets = new Dictionary<string, string>
	{
		["midka"] = "HelmetRootCrown",
		["grimvald"] = "HelmetTrollLeather",
		["rudy_warg"] = "HelmetBerserkerHood",
		["mokra_dzika"] = "HelmetRoot",
		["encek"] = "HelmetDNHeavy",
		["hrothgar"] = "HelmetDrake",
		["ylva_frost"] = "IT_FrostboundWandererHelmet",
		["bjarki_goldtooth"] = "HelmetPadded",
		["ragnar_turnipson"] = "HelmetPadded",
		["cmok"] = "HelmetFlametal",
		["grelka"] = "HelmetCarapace",
		["spalony_zenek"] = "HelmetFlametal",
		["skjold_cinderborn"] = "HelmetMage_Ashlands",
		["legendary_mieteg"] = "HelmetMage"
	};

	private static readonly Dictionary<string, string> TestWeapons = new Dictionary<string, string>
	{
		["midka"] = "StaffGreenRoots",
		["grimvald"] = "FishingRod",
		["rudy_warg"] = "FistBjornClaw",
		["mokra_dzika"] = "SledgeIron",
		["encek"] = "SwordGold_FrostFire",
		["hrothgar"] = "BattleaxeCrystal",
		["ylva_frost"] = "MaceSilver",
		["bjarki_goldtooth"] = "MaceNeedle",
		["ragnar_turnipson"] = "AtgeirBlackmetal",
		["cmok"] = "MaceGold_FrostFire",
		["grelka"] = "DvergerStaffHeal",
		["spalony_zenek"] = "SwordNiedhogg",
		["skjold_cinderborn"] = "StaffFireball",
		["legendary_mieteg"] = "StaffSkeleton"
	};

	private static readonly Dictionary<string, string> TestHair = new Dictionary<string, string>
	{
		["midka"] = "long",
		["grimvald"] = "shaggy",
		["rudy_warg"] = "undercut",
		["encek"] = "slicked",
		["hrothgar"] = "wild",
		["bjarki_goldtooth"] = "short",
		["cmok"] = "curly",
		["spalony_zenek"] = "mohawk",
		["skjold_cinderborn"] = "bun",
		["ylva_frost"] = "Hair7",
		["grelka"] = "Hair34"
	};

	private static readonly Dictionary<string, string> TestBeards = new Dictionary<string, string>
	{
		["midka"] = "full",
		["grimvald"] = "braided",
		["rudy_warg"] = "stubble",
		["encek"] = "long",
		["hrothgar"] = "thick",
		["bjarki_goldtooth"] = "short",
		["cmok"] = "goatee",
		["spalony_zenek"] = "braided",
		["skjold_cinderborn"] = "stubble"
	};

	private static readonly Dictionary<string, Color> TestSkin = new Dictionary<string, Color>
	{
		["midka"] = new Color(0.85f, 0.65f, 0.45f),
		["grimvald"] = new Color(0.65f, 0.45f, 0.3f),
		["rudy_warg"] = new Color(0.1f, 0.08f, 0.07f),
		["mokra_dzika"] = new Color(0.9f, 0.75f, 0.6f),
		["encek"] = new Color(0.55f, 0.35f, 0.22f),
		["hrothgar"] = new Color(0.8f, 0.6f, 0.45f),
		["ylva_frost"] = new Color(0.92f, 0.8f, 0.7f),
		["bjarki_goldtooth"] = new Color(0.7f, 0.5f, 0.35f),
		["ragnar_turnipson"] = new Color(0.88f, 0.68f, 0.5f),
		["cmok"] = new Color(0.5f, 0.38f, 0.3f),
		["grelka"] = new Color(0.75f, 0.55f, 0.4f),
		["spalony_zenek"] = new Color(0.6f, 0.4f, 0.28f),
		["skjold_cinderborn"] = new Color(0.45f, 0.3f, 0.22f),
		["legendary_mieteg"] = new Color(0.8f, 0.62f, 0.48f)
	};

	private static readonly Dictionary<string, string> TestShields = new Dictionary<string, string>
	{
		["encek"] = "ShieldGold",
		["cmok"] = "ShieldFlametal"
	};

	private static readonly Dictionary<string, string> TestCapes = new Dictionary<string, string>
	{
		["midka"] = "CapeDeerHide",
		["grimvald"] = "CapeTrollHide",
		["mokra_dzika"] = "CapeTrollHide",
		["encek"] = "CapeDeepNorth",
		["hrothgar"] = "CapeWolf",
		["ylva_frost"] = "CapeWolf",
		["bjarki_goldtooth"] = "CapeLox",
		["ragnar_turnipson"] = "CapeLinen",
		["cmok"] = "CapeAsh",
		["grelka"] = "CapeFeather",
		["spalony_zenek"] = "CapeAsh",
		["skjold_cinderborn"] = "CapeAsksvin",
		["legendary_mieteg"] = "CapeFeather"
	};

	internal void StowHands(bool stow)
	{
		VisEquipment visEquipment = ((_playerVisual != null) ? _playerVisual.GetComponent<VisEquipment>() : null);
		if (!(visEquipment == null) && stow != _stowed)
		{
			_stowed = stow;
			int num = Held(_rightHand);
			int num2 = Held(_leftHand);
			visEquipment.SetRightItem((!stow) ? num : 0, 1);
			visEquipment.SetLeftItem((!stow) ? num2 : 0, 0, 1);
			visEquipment.SetRightBackItem(stow ? num : 0, 1);
			visEquipment.SetLeftBackItem(stow ? num2 : 0, 0, 1);
		}
	}

	private static int Held(string prefab)
	{
		if (string.IsNullOrWhiteSpace(prefab) || !(ObjectDB.instance != null) || !(ObjectDB.instance.GetItemPrefab(prefab) != null))
		{
			return 0;
		}
		return prefab.GetStableHashCode();
	}

	private void LateUpdate()
	{
		if (_playerVisual == null)
		{
			return;
		}
		if (transform.hierarchyCount != _hierarchy)
		{
			_hierarchy = transform.hierarchyCount;
			_shell.Clear();
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				if (!renderer.transform.IsChildOf(_playerVisual) && renderer.transform != _playerVisual)
				{
					_shell.Add(renderer);
				}
			}
		}
		for (int j = 0; j < _shell.Count; j++)
		{
			if (_shell[j] != null && _shell[j].enabled)
			{
				_shell[j].enabled = false;
			}
		}
	}

	private void Start()
	{
		if (transform.Find("ImmersiveTrader_PlayerVisual") != null)
		{
			return;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("Player");
		if (prefab == null)
		{
			return;
		}
		GameObject gameObject = null;
		try
		{
			bool activeSelf = prefab.activeSelf;
			prefab.SetActive(value: false);
			try
			{
				gameObject = UnityEngine.Object.Instantiate(prefab, transform);
			}
			finally
			{
				prefab.SetActive(activeSelf);
			}
			gameObject.name = "ImmersiveTrader_PlayerVisual";
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			Component[] componentsInChildren = gameObject.GetComponentsInChildren<Component>(includeInactive: true);
			foreach (Component component in componentsInChildren)
			{
				if (!(component is Transform) && !(component is ZNetView) && !(component is VisEquipment) && !(component.GetType().Name == "Animator") && !(component is Renderer) && !(component is MeshFilter) && !(component is LODGroup))
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
			}
			if (gameObject.GetComponent<VisEquipment>() == null)
			{
				throw new MissingComponentException(Tr.T("Player prefab has no VisEquipment."));
			}
			Renderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].enabled = true;
			}
			ZNetView.m_forceDisableInit = true;
			try
			{
				gameObject.SetActive(value: true);
			}
			finally
			{
				ZNetView.m_forceDisableInit = false;
			}
			FixHelmetRootCrown();
			ApplyTestOutfit(gameObject.transform);
			_playerVisual = gameObject.transform;
			componentsInChildren2 = GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren2)
			{
				if (!renderer.transform.IsChildOf(_playerVisual))
				{
					renderer.enabled = false;
				}
			}
		}
		catch (Exception arg)
		{
			Plugin.Log.LogWarning($"Player visual failed for {TraderId}; keeping trader shell visible: {arg}");
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			_playerVisual = null;
			Renderer[] componentsInChildren2 = GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].enabled = true;
			}
		}
	}

	private static void FixHelmetRootCrown()
	{
		if (_crownFixed || ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("HelmetRootCrown");
		if (itemPrefab == null)
		{
			return;
		}
		_crownFixed = true;
		int num = 0;
		PlayerClothWindShelter[] componentsInChildren = itemPrefab.GetComponentsInChildren<PlayerClothWindShelter>(includeInactive: true);
		foreach (PlayerClothWindShelter playerClothWindShelter in componentsInChildren)
		{
			if (!playerClothWindShelter.GetComponents<Component>().Any((Component c) => c != null && c.GetType().Name == "MagicaCloth"))
			{
				UnityEngine.Object.DestroyImmediate(playerClothWindShelter, allowDestroyingAssets: true);
				num++;
			}
		}
		if (num > 0)
		{
			Plugin.Log.LogDebug($"HelmetRootCrown: {num} PlayerClothWindShelter without a MagicaCloth taken off (a flaw of the game's prefab).");
		}
	}

	private void ApplyTestOutfit(Transform visual)
	{
		if (!TestOutfits.TryGetValue(TraderId, out (string, string) value))
		{
			return;
		}
		TraderOutfit traderOutfit = LoadOutfit(TraderId, value);
		VisEquipment component = visual.GetComponent<VisEquipment>();
		if (component == null)
		{
			throw new MissingComponentException(Tr.T("Player visual has no VisEquipment."));
		}
		_rightHand = traderOutfit.RightHand;
		_leftHand = traderOutfit.LeftHand;
		if (Women.Contains(TraderId))
		{
			component.SetModel(1);
		}
		bool flag = SetGhostItem(component, TraderId, "m_helmetItem", "SetHelmetItem", traderOutfit.Helmet);
		bool flag2 = SetGhostItem(component, TraderId, "m_chestItem", "SetChestItem", traderOutfit.Chest);
		bool flag3 = SetGhostItem(component, TraderId, "m_legItem", "SetLegItem", traderOutfit.Legs);
		bool flag4 = SetVisibleItem(component, TraderId, "m_rightItem", "SetRightItem", traderOutfit.RightHand);
		bool flag5 = SetVisibleItem(component, TraderId, "m_leftItem", "SetLeftItem", traderOutfit.LeftHand);
		bool flag6 = SetVisibleItem(component, TraderId, "m_shoulderItem", "SetShoulderItem", traderOutfit.Cape);
		bool flag7 = SetGhostItem(component, TraderId, "m_hairItem", "SetHairItem", Customization("Hair", traderOutfit.Hair ?? ""));
		bool flag8 = SetGhostItem(component, TraderId, "m_beardItem", "SetBeardItem", Customization("Beard", traderOutfit.Beard ?? ""));
		bool flag9 = SetSkinColor(component, TraderId, TestSkin.TryGetValue(TraderId, out var value2) ? new Color?(value2) : ((Color?)null));
		bool flag10 = SetHairColor(component, TraderId, TestHairColor.TryGetValue(TraderId, out var value3) ? new Color?(value3) : ((Color?)null));
		try
		{
			MethodInfo method = typeof(VisEquipment).GetMethod("UpdateVisuals", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			if (method == null)
			{
				Plugin.Log.LogWarning("VisEquipment.UpdateVisuals unavailable for " + TraderId + ".");
			}
			else
			{
				method.Invoke(component, null);
			}
		}
		catch (Exception innerException)
		{
			throw new InvalidOperationException("Outfit refresh failed for " + TraderId, innerException);
		}
		Plugin.Log.LogDebug($"Native outfit {TraderId}: helmet={flag}, chest={flag2}, legs={flag3}, weapon={flag4}, shield={flag5}, cape={flag6}, hair={flag7}, beard={flag8}, skin={flag9}, hairColor={flag10}.");
		if (TraderId == "rudy_warg")
		{
			Plugin.Log.LogDebug("Rudy Warg gear: " + traderOutfit.Helmet + ", " + traderOutfit.Chest + ", " + traderOutfit.Legs + ", " + traderOutfit.RightHand + "; cape=" + (string.IsNullOrEmpty(traderOutfit.Cape) ? "none" : traderOutfit.Cape) + ".");
		}
	}

	private static bool SetSkinColor(VisEquipment equipment, string traderId, Color? color)
	{
		return InvokeColorSetter(equipment, traderId, "SetSkinColor", color);
	}

	private static bool SetHairColor(VisEquipment equipment, string traderId, Color? color)
	{
		return InvokeColorSetter(equipment, traderId, "SetHairColor", color);
	}

	private static bool InvokeColorSetter(VisEquipment equipment, string traderId, string methodName, Color? color)
	{
		if (!color.HasValue)
		{
			return false;
		}
		try
		{
			MethodInfo method = typeof(VisEquipment).GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				Plugin.Log.LogWarning("VisEquipment." + methodName + " unavailable for " + traderId + ".");
				return false;
			}
			Color value = color.Value;
			ParameterInfo[] parameters = method.GetParameters();
			object obj = ((parameters.Length == 1 && parameters[0].ParameterType == typeof(Vector3)) ? ((object)new Vector3(value.r, value.g, value.b)) : ((object)value));
			method.Invoke(equipment, new object[1] { obj });
			return true;
		}
		catch (Exception arg)
		{
			Plugin.Log.LogWarning($"{methodName} failed for {traderId}: {arg}");
			return false;
		}
	}

	private static string Customization(string prefix, string wanted)
	{
		if (string.IsNullOrWhiteSpace(wanted) || ObjectDB.instance == null)
		{
			return string.Empty;
		}
		if (ObjectDB.instance.GetItemPrefab(wanted) != null)
		{
			return wanted;
		}
		GameObject gameObject = (from p in ObjectDB.instance.m_items
			where p != null && p.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
			orderby p.name.Length
			select p).ThenBy((GameObject p) => p.name, StringComparer.Ordinal).FirstOrDefault((GameObject p) => p.name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0 || (p.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? string.Empty).IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0);
		string text = ((gameObject != null) ? gameObject.name : (prefix + "3"));
		Plugin.Log.LogDebug("Outfit " + prefix.ToLowerInvariant() + " '" + wanted + "' -> " + text);
		return text;
	}

	private static bool SetGhostItem(VisEquipment equipment, string traderId, string fieldName, string methodName, string prefabName)
	{
		if (string.IsNullOrWhiteSpace(prefabName))
		{
			return false;
		}
		if (ObjectDB.instance?.GetItemPrefab(prefabName) == null)
		{
			Plugin.Log.LogWarning("Outfit item unavailable for " + traderId + ": " + prefabName);
			return false;
		}
		try
		{
			FieldInfo field = typeof(VisEquipment).GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(int))
			{
				field.SetValue(equipment, prefabName.GetStableHashCode());
				return true;
			}
			Plugin.Log.LogWarning("Local appearance field " + fieldName + " unavailable for " + traderId + "; using native setter.");
			return EquipNativeItem(equipment, traderId, methodName, prefabName);
		}
		catch (Exception arg)
		{
			Plugin.Log.LogWarning($"Outfit item failed for {traderId} / {prefabName}: {arg}");
			return false;
		}
	}

	private static bool SetVisibleItem(VisEquipment equipment, string traderId, string fieldName, string methodName, string prefabName)
	{
		if (string.IsNullOrWhiteSpace(prefabName))
		{
			return false;
		}
		if (ObjectDB.instance?.GetItemPrefab(prefabName) == null)
		{
			Plugin.Log.LogWarning("Outfit item unavailable for " + traderId + ": " + prefabName);
			return false;
		}
		if (EquipNativeItem(equipment, traderId, methodName, prefabName))
		{
			return true;
		}
		return SetGhostItem(equipment, traderId, fieldName, methodName, prefabName);
	}

	private static bool EquipNativeItem(VisEquipment equipment, string traderId, string methodName, string prefabName)
	{
		try
		{
			MethodInfo methodInfo = typeof(VisEquipment).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo candidate) => candidate.Name == methodName && candidate.GetParameters().Length != 0 && (candidate.GetParameters()[0].ParameterType == typeof(string) || candidate.GetParameters()[0].ParameterType == typeof(int)));
			if (methodInfo == null)
			{
				throw new MissingMethodException("VisEquipment", methodName);
			}
			ParameterInfo[] parameters = methodInfo.GetParameters();
			object[] array = new object[parameters.Length];
			array[0] = ((parameters[0].ParameterType == typeof(int)) ? ((object)prefabName.GetStableHashCode()) : prefabName);
			for (int num = 1; num < parameters.Length; num++)
			{
				ref object reference = ref array[num];
				object obj;
				if (parameters[num].HasDefaultValue)
				{
					obj = parameters[num].DefaultValue;
				}
				else if (parameters[num].ParameterType == typeof(int) && parameters[num].Name == "quality")
				{
					obj = 1;
				}
				else
				{
					obj = (parameters[num].ParameterType.IsValueType ? Activator.CreateInstance(parameters[num].ParameterType) : null);
				}
				reference = obj;
			}
			methodInfo.Invoke(equipment, array);
			return true;
		}
		catch (Exception arg)
		{
			Plugin.Log.LogWarning($"Native outfit setter failed for {traderId} / {prefabName}: {arg}");
			return false;
		}
	}

	public static void InitializeOutfitFiles()
	{
		foreach (KeyValuePair<string, (string, string)> testOutfit in TestOutfits)
		{
			LoadOutfit(testOutfit.Key, testOutfit.Value);
		}
	}

	private static TraderOutfit LoadOutfit(string traderId, (string Chest, string Legs) defaults)
	{
		TestHelmets.TryGetValue(traderId, out string value);
		TraderOutfit traderOutfit = new TraderOutfit
		{
			Helmet = (value ?? ""),
			Chest = defaults.Chest,
			Legs = defaults.Legs,
			RightHand = (TestWeapons.TryGetValue(traderId, out string value2) ? value2 : ""),
			LeftHand = (TestShields.TryGetValue(traderId, out string value3) ? value3 : ""),
			Cape = (TestCapes.TryGetValue(traderId, out string value4) ? value4 : ""),
			Hair = (TestHair.TryGetValue(traderId, out string value5) ? value5 : ""),
			Beard = (TestBeards.TryGetValue(traderId, out string value6) ? value6 : "")
		};
		if (traderId == "ragnar_turnipson")
		{
			traderOutfit = new TraderOutfit
			{
				Hair = "ponytail",
				Beard = "long"
			};
		}
		try
		{
			string text = Path.Combine(Paths.ConfigPath, "ImmersiveTrader", "outfits");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, traderId + ".json");
			if (!File.Exists(text2))
			{
				File.WriteAllText(text2, JsonUtility.ToJson(traderOutfit, prettyPrint: true));
				WorldCheck.ConfigNote("Created trader outfit file: " + text2);
				return traderOutfit;
			}
			TraderOutfit traderOutfit2 = JsonUtility.FromJson<TraderOutfit>(File.ReadAllText(text2));
			if (traderOutfit2 == null || traderOutfit2.Helmet == null || traderOutfit2.Chest == null || traderOutfit2.Legs == null)
			{
				throw new InvalidDataException(Tr.T("Outfit must define Helmet, Chest and Legs."));
			}
			bool flag = false;
			if (traderId == "rudy_warg" && (traderOutfit2.Helmet != traderOutfit.Helmet || traderOutfit2.Chest != traderOutfit.Chest || traderOutfit2.Legs != traderOutfit.Legs || traderOutfit2.RightHand != traderOutfit.RightHand || !string.IsNullOrEmpty(traderOutfit2.Cape)))
			{
				traderOutfit2.Helmet = traderOutfit.Helmet;
				traderOutfit2.Chest = traderOutfit.Chest;
				traderOutfit2.Legs = traderOutfit.Legs;
				traderOutfit2.RightHand = traderOutfit.RightHand;
				traderOutfit2.Cape = "";
				flag = true;
			}
			if (traderId == "midka" && traderOutfit2.Helmet == "HelmetLeather" && traderOutfit2.Chest == "ArmorLeatherChest" && traderOutfit2.Legs == "ArmorLeatherLegs")
			{
				traderOutfit2.Helmet = traderOutfit.Helmet;
				traderOutfit2.Chest = traderOutfit.Chest;
				traderOutfit2.Legs = traderOutfit.Legs;
				flag = true;
			}
			if (traderId == "encek" && traderOutfit2.Helmet == "HelmetIron" && traderOutfit2.Chest == "ArmorIronChest" && traderOutfit2.Legs == "ArmorIronLegs")
			{
				traderOutfit2.Helmet = traderOutfit.Helmet;
				traderOutfit2.Chest = traderOutfit.Chest;
				traderOutfit2.Legs = traderOutfit.Legs;
				flag = true;
			}
			if (traderId == "cmok" && traderOutfit2.Helmet == "HelmetMage" && traderOutfit2.Chest == "ArmorMageChest" && traderOutfit2.Legs == "ArmorMageLegs")
			{
				traderOutfit2.Helmet = traderOutfit.Helmet;
				traderOutfit2.Chest = traderOutfit.Chest;
				traderOutfit2.Legs = traderOutfit.Legs;
				flag = true;
			}
			if (traderId == "ragnar_turnipson" && traderOutfit2.Chest == "ArmorPaddedCuirass" && traderOutfit2.Legs == "ArmorPaddedGreaves")
			{
				File.WriteAllText(text2, JsonUtility.ToJson(traderOutfit, prettyPrint: true));
				WorldCheck.ConfigNote("Updated default trader outfit: " + text2);
				return traderOutfit;
			}
			if (traderId == "ragnar_turnipson" && traderOutfit2.Chest == "ArmorFenringChest" && traderOutfit2.Legs == "ArmorFenringLegs")
			{
				traderOutfit2.Chest = traderOutfit.Chest;
				traderOutfit2.Legs = traderOutfit.Legs;
				flag = true;
			}
			if (traderId == "ylva_frost" && traderOutfit2.Helmet == "HelmetFenring" && traderOutfit2.Chest == "ArmorFenringChest" && traderOutfit2.Legs == "ArmorFenringLegs")
			{
				traderOutfit2.Helmet = traderOutfit.Helmet;
				traderOutfit2.Chest = traderOutfit.Chest;
				traderOutfit2.Legs = traderOutfit.Legs;
				flag = true;
			}
			if (traderOutfit2.LeftHand == null || (traderOutfit2.LeftHand.Length == 0 && traderOutfit.LeftHand.Length > 0))
			{
				traderOutfit2.LeftHand = traderOutfit.LeftHand;
				flag = true;
			}
			if (traderOutfit2.RightHand == null || (traderOutfit2.RightHand.Length == 0 && traderOutfit.RightHand.Length > 0))
			{
				traderOutfit2.RightHand = traderOutfit.RightHand;
				flag = true;
			}
			if (new Dictionary<string, string>
			{
				["grimvald"] = "FishingRod",
				["rudy_warg"] = "Stagbreaker",
				["mokra_dzika"] = "Torch",
				["hrothgar"] = "BowHuntsman",
				["ylva_frost"] = "Frostner",
				["bjarki_goldtooth"] = "Porcupine",
				["ragnar_turnipson"] = "Cultivator",
				["grelka"] = "SwordMistwalker",
				["spalony_zenek"] = "SwordNiedhogg",
				["skjold_cinderborn"] = "StaffFireball"
			}.TryGetValue(traderId, out var value7) && traderOutfit2.RightHand == value7 && traderOutfit.RightHand.Length > 0 && traderOutfit2.RightHand != traderOutfit.RightHand)
			{
				traderOutfit2.RightHand = traderOutfit.RightHand;
				flag = true;
			}
			if (string.IsNullOrEmpty(traderOutfit2.Cape) && traderOutfit.Cape.Length > 0)
			{
				traderOutfit2.Cape = traderOutfit.Cape;
				flag = true;
			}
			if (string.IsNullOrEmpty(traderOutfit2.Hair) && traderOutfit.Hair.Length > 0)
			{
				traderOutfit2.Hair = traderOutfit.Hair;
				flag = true;
			}
			if (string.IsNullOrEmpty(traderOutfit2.Beard) && traderOutfit.Beard.Length > 0)
			{
				traderOutfit2.Beard = traderOutfit.Beard;
				flag = true;
			}
			if (flag)
			{
				File.WriteAllText(text2, JsonUtility.ToJson(traderOutfit2, prettyPrint: true));
				WorldCheck.ConfigNote("Updated default trader outfit: " + text2);
			}
			return traderOutfit2;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Outfit configuration for " + traderId + " could not be read; using defaults: " + ex.Message);
			return traderOutfit;
		}
	}
}
