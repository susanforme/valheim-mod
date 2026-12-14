using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace LongshipUpgrades;

public class LongshipCustomizableParts : MonoBehaviour
{
	public static bool prefabInit = false;

	private Ship m_ship;

	private ZNetView m_nview;

	private ZDO m_zdo;

	private Container m_container;

	private bool m_customMast;

	private WearNTear m_wnt;

	private GameObject m_beamMast;

	private GameObject m_beamTent;

	private GameObject m_beamMesh;

	private GameObject m_beamTentCollider;

	private GameObject m_beamSailCollider;

	private GameObject m_insects;

	private GameObject m_tent;

	private GameObject m_lantern;

	private GameObject m_holdersRight;

	private GameObject m_holdersLeft;

	private GameObject m_mastUpgrade;

	private GameObject m_storageUpgrade;

	private GameObject m_healthUpgrade;

	private GameObject m_shieldsStyles;

	private GameObject m_headStyles;

	private GameObject m_turrets;

	private GameObject m_turretsUpgrade;

	private GameObject m_itemstandObject;

	private GameObject m_wispUpgrade;

	private GameObject m_mapTableUpgrade;

	private GameObject m_mast;

	private GameObject m_ropes;

	private GameObject m_sail;

	private GameObject m_wisp;

	private GameObject m_mapTable;

	private MeshRenderer m_lampRenderer;

	private Light m_light;

	private ParticleSystem m_flare;

	private ShipTrophyStand m_trophyStand;

	private EffectArea m_fireWarmth;

	private GameObject[] m_containerPartsLvl1;

	private GameObject[] m_containerPartsLvl2;

	private GameObject[] m_protectiveParts;

	private GameObject[] m_heads;

	private bool m_containerUpgradedLvl1;

	private bool m_containerUpgradedLvl2;

	private bool m_healthUpgraded;

	private bool m_ashlandsUpgraded;

	private bool m_isLampLightDisabled;

	private int m_headStyle;

	private int m_shieldsStyle;

	private int m_tentStyle;

	private int m_sailStyle;

	private GameObject m_destroyedLootPrefab;

	public const string prefabName = "VikingShip";

	public const string turretName = "piece_turret";

	public const string moderBossStone = "BossStone_DragonQueen";

	public const string wisptorchName = "piece_groundtorch_mist";

	public const string mapTablePrefabName = "maptable";

	private static bool prefabInitialized = false;

	public static int prefabInt = "VikingShip".GetStableHashCode();

	private static Shader shaderStandard;

	private static Material standSharedMaterial;

	private static Material storageSharedMaterial;

	private static Material plankSharedMaterial;

	private static GameObject s_lanternPrefab;

	private static GameObject s_turretPrefab;

	private static GameObject s_standBossDragonPrefab;

	private static GameObject s_wisptorchPrefab;

	private static GameObject s_mapTablePrefab;

	private static Color flareColor;

	private static bool isNightTime;

	private static bool isTimeToLight = true;

	public static readonly int s_mastUpgraded = (AllInOne.SaveKeys.ShipPrefix + "MastUpgraded").GetStableHashCode();

	public static readonly int s_mastRemoved = (AllInOne.SaveKeys.ShipPrefix + "MastRemoved").GetStableHashCode();

	public static readonly int s_lanternUpgraded = (AllInOne.SaveKeys.ShipPrefix + "LanternUpgraded").GetStableHashCode();

	public static readonly int s_lanternDisabled = (AllInOne.SaveKeys.ShipPrefix + "LanternDisabled").GetStableHashCode();

	public static readonly int s_tentUpgraded = (AllInOne.SaveKeys.ShipPrefix + "TentUpgraded").GetStableHashCode();

	public static readonly int s_tentDisabled = (AllInOne.SaveKeys.ShipPrefix + "TentDisabled").GetStableHashCode();

	public static readonly int s_lightsDisabled = (AllInOne.SaveKeys.ShipPrefix + "LightDisabled").GetStableHashCode();

	public static readonly int s_wispUpgraded = (AllInOne.SaveKeys.ShipPrefix + "WispUpgraded").GetStableHashCode();

	public static readonly int s_wispRemoved = (AllInOne.SaveKeys.ShipPrefix + "WispRemoved").GetStableHashCode();

	public static readonly int s_mapTableUpgraded = (AllInOne.SaveKeys.ShipPrefix + "MapTableUpgraded").GetStableHashCode();

	public static readonly int s_mapDataCompressed = (AllInOne.SaveKeys.ShipPrefix + "MapDataCompressed").GetStableHashCode();

	public static readonly int s_containerUpgradedLvl1 = (AllInOne.SaveKeys.ShipPrefix + "ContainerUpgradedLvl1").GetStableHashCode();

	public static readonly int s_containerUpgradedLvl2 = (AllInOne.SaveKeys.ShipPrefix + "ContainerUpgradedLvl2").GetStableHashCode();

	public static readonly int s_healthUpgraded = (AllInOne.SaveKeys.ShipPrefix + "HealthUpgraded").GetStableHashCode();

	public static readonly int s_ashlandsUpgraded = (AllInOne.SaveKeys.ShipPrefix + "AshlandsUpgraded").GetStableHashCode();

	public static readonly int s_turretsUpgraded = (AllInOne.SaveKeys.ShipPrefix + "TurretsUpgraded").GetStableHashCode();

	public static readonly int s_turretsDisabled = (AllInOne.SaveKeys.ShipPrefix + "TurretsDisabled").GetStableHashCode();

	public static readonly int s_headStyle = (AllInOne.SaveKeys.ShipPrefix + "HeadStyle").GetStableHashCode();

	public static readonly int s_shieldsStyle = (AllInOne.SaveKeys.ShipPrefix + "ShieldsStyle").GetStableHashCode();

	public static readonly int s_tentStyle = (AllInOne.SaveKeys.ShipPrefix + "TentStyle").GetStableHashCode();

	public static readonly int s_sailStyle = (AllInOne.SaveKeys.ShipPrefix + "SailStyle").GetStableHashCode();

	public bool blocksIsDirty;

	public readonly Dictionary<Renderer, MaterialPropertyBlock> s_propertyBlocks = new Dictionary<Renderer, MaterialPropertyBlock>();

	public static Texture2D s_ashlandsHull = new Texture2D(2, 2);

	public static Texture2D s_ashlandsHullDamaged = new Texture2D(2, 2);

	public const int piece_nonsolid = 16;

	public const int vehicle = 28;

	public static List<Texture2D> customTents = new List<Texture2D>();

	public static List<Texture2D> customSails = new List<Texture2D>();

	public static List<Texture2D> customShields = new List<Texture2D>();

	private static readonly Dictionary<string, EffectList> buildEffects = new Dictionary<string, EffectList>();

	public static EffectList partEffects = new EffectList();

	public const int fabricSwitch = 0;

	public const int woodSwitch = 1;

	public const int lampEnable = 2;

	public const int lampDisable = 3;

	public const int turretsEnable = 4;

	public const int turretsDisable = 5;

	public const int wisptorchEnable = 6;

	private static readonly Dictionary<GameObject, LongshipCustomizableParts> s_allInstances = new Dictionary<GameObject, LongshipCustomizableParts>();

	private static readonly List<HitData.DamageModPair> s_fireResistantModifiers = new List<HitData.DamageModPair>
	{
		new HitData.DamageModPair
		{
			m_type = HitData.DamageType.Fire,
			m_modifier = HitData.DamageModifier.VeryResistant
		}
	};

	private static readonly int s_shipMapDataRevision = (AllInOne.SaveKeys.ShipPrefix + "ShipMapDataRevision").GetStableHashCode();

	private float m_nextShipMapDataRequestTime;

	private int m_lastRequestedShipMapRevision;

	private bool imported;
	internal static readonly int importedKey = (AllInOne.SaveKeys.ShipPrefix + "Imported").GetStableHashCode();
	private static readonly (int Old, int Current)[] fields = System.Array.ConvertAll(
		new string[] { "MastUpgraded", "MastRemoved", "LanternUpgraded", "LanternDisabled", "TentUpgraded", "TentDisabled", "LightDisabled", "WispUpgraded", "WispRemoved", "MapTableUpgraded", "MapDataCompressed", "ContainerUpgradedLvl1", "ContainerUpgradedLvl2", "HealthUpgraded", "AshlandsUpgraded", "TurretsUpgraded", "TurretsDisabled", "HeadStyle", "ShieldsStyle", "TentStyle", "SailStyle", "ShipMapDataRevision" },
		name => (name.GetStableHashCode(), (AllInOne.SaveKeys.ShipPrefix + name).GetStableHashCode()));

	private bool ImportShip() => ImportShip(m_nview);

	internal static bool ImportShip(ZNetView view)
	{
		if (!view || !view.IsValid()) return false;
		var m_zdo = view.GetZDO();
		if (m_zdo.GetBool(importedKey)) return true;
		if (!view.IsOwner()) return false;
		foreach (var field in fields)
		{
			int value = m_zdo.GetInt(field.Old, int.MinValue);
			if (value != int.MinValue && m_zdo.GetInt(field.Current, int.MinValue) == int.MinValue)
				m_zdo.Set(field.Current, value);
		}
		m_zdo.Set(importedKey, true);
		return true;
	}

	private void Awake()
	{
		if (prefabInit)
		{
			return;
		}
		m_ship = GetComponent<Ship>();
		m_wnt = GetComponent<WearNTear>();
		m_nview = GetComponent<ZNetView>();
		m_zdo = m_nview?.GetZDO();
		imported = ImportShip();
		base.enabled = m_nview.IsValid();
		m_lastRequestedShipMapRevision = 0;
		m_container = (from container in GetComponentsInChildren<Container>()
			where container.gameObject.name == "piece_chest"
			select container).FirstOrDefault();
		m_destroyedLootPrefab = m_container?.m_destroyedLootPrefab;
		if ((bool)m_wnt)
		{
			m_wnt.m_onDestroyed = (Action)Delegate.Combine(m_wnt.m_onDestroyed, new Action(OnDestroyed));
		}
		if (buildEffects.Count == 0)
		{
			ObjectDB.instance?.m_recipes.Where((Recipe recipe) => recipe.m_craftingStation != null && recipe.m_craftingStation.m_craftItemEffects.HasEffects()).Do(delegate(Recipe recipe)
			{
				buildEffects[recipe.m_craftingStation.m_name] = recipe.m_craftingStation.m_craftItemEffects;
			});
		}
		CheckEffects();
		GetHildirMapTable();
		s_allInstances.Add(base.gameObject, this);
	}

	private void Start()
	{
		if (!prefabInit)
		{
			InitializeParts();
		}
	}

	private void OnDisable()
	{
		UpdateFireWarmth(heatActive: false);
	}

	public void OnDestroy()
	{
		if (!prefabInit)
		{
			UpdateFireWarmth(heatActive: false);
			s_allInstances.Remove(base.gameObject);
		}
	}

	// Ship trim and equipment don't need a full rebuild at physics frequency.
	private float nextRefresh;
	private void FixedUpdate()
	{
		if (Time.time < nextRefresh || !AllInOne.Settings.Ready) return;
		nextRefresh = Time.time + 0.15f;
		if (prefabInit)
		{
			return;
		}
		if (m_zdo == null || !m_ship)
		{
			UpdateFireWarmth(heatActive: false);
			return;
		}
		if (!imported && !(imported = ImportShip())) return;
		RequestMissingShipMapData();
		m_customMast = LongshipUpgrades.mastEnabled.Value && m_zdo.GetBool(s_mastUpgraded);
		m_mastUpgrade?.SetActive((LongshipUpgrades.mastEnabled.Value && !m_customMast) || LongshipUpgrades.mastRemovable.Value);
		m_mast?.SetActive(!m_zdo.GetBool(s_mastRemoved));
		m_ropes?.SetActive(m_mast.activeSelf);
		m_wisp?.SetActive(LongshipUpgrades.wispEnabled.Value && m_mast.activeSelf && m_zdo.GetBool(s_wispUpgraded) && !m_zdo.GetBool(s_wispRemoved));
		m_mapTable?.SetActive(LongshipUpgrades.mapTableEnabled.Value && m_zdo.GetBool(s_mapTableUpgraded));
		m_beamTent?.SetActive(m_customMast && (LongshipUpgrades.lanternEnabled.Value || LongshipUpgrades.tentEnabled.Value));
		m_beamMast?.SetActive(!m_mast.activeSelf && m_beamTent != null && m_beamTent.activeInHierarchy);
		m_beamSailCollider?.SetActive((!m_beamMast || !m_beamMast.activeSelf) && m_mast.activeSelf);
		m_wispUpgrade?.SetActive(LongshipUpgrades.wispEnabled.Value && m_mast.activeSelf);
		m_mapTableUpgrade?.SetActive(LongshipUpgrades.mapTableEnabled.Value && !m_mapTable.activeSelf);
		m_tent?.SetActive(m_customMast && LongshipUpgrades.tentEnabled.Value && m_zdo.GetBool(s_tentUpgraded) && !m_zdo.GetBool(s_tentDisabled));
		m_lantern?.SetActive(LongshipUpgrades.lanternEnabled.Value && m_customMast && m_zdo.GetBool(s_lanternUpgraded) && !m_zdo.GetBool(s_lanternDisabled));
		m_holdersRight?.SetActive(IsTentActive());
		m_holdersLeft?.SetActive(IsTentActive());
		UpdateFireWarmth(LongshipUpgrades.tentHeat.Value && (bool)m_lantern && m_lantern.activeInHierarchy && IsTentActive());
		m_turretsUpgrade?.SetActive(LongshipUpgrades.turretsEnabled.Value);
		m_turrets?.SetActive(LongshipUpgrades.turretsEnabled.Value && m_zdo.GetBool(s_turretsUpgraded));
		m_itemstandObject?.SetActive(LongshipUpgrades.itemStandEnabled.Value);
		bool flag = false;
		if (m_light != null && (bool)m_lantern && m_lantern.activeInHierarchy && (m_isLampLightDisabled != m_zdo.GetBool(s_lightsDisabled) || (flag = isTimeToLight != IsTimeToLight()) || isNightTime != IsNightTime()))
		{
			isNightTime = IsNightTime();
			isTimeToLight = IsTimeToLight();
			if (LongshipUpgrades.lanternAutoSwtich.Value && flag && m_nview.IsValid() && m_nview.IsOwner())
			{
				m_zdo.Set(s_lightsDisabled, !isTimeToLight);
			}
			m_isLampLightDisabled = m_zdo.GetBool(s_lightsDisabled);
			UpdateLights();
		}
		if ((bool)m_beamMesh)
		{
			m_beamMesh.transform.localPosition = new Vector3(0f, 0f, IsTentActive() ? 0f : (-0.9f));
			m_beamMesh.transform.localScale = new Vector3(1f, 1f, IsTentActive() ? 1f : 0.5f);
			m_beamTentCollider.transform.localPosition = new Vector3(0f, 1.58f, IsTentActive() ? 0.23f : (-0.49f));
			m_beamTentCollider.transform.localScale = new Vector3(0.16f, 0.16f, IsTentActive() ? 2.05f : 0.6f);
		}
		if (LongshipUpgrades.containerEnabled.Value && (bool)m_storageUpgrade && m_containerUpgradedLvl2 != m_zdo.GetBool(s_containerUpgradedLvl2))
		{
			m_containerUpgradedLvl2 = m_zdo.GetBool(s_containerUpgradedLvl2);
			m_containerPartsLvl2?.Do(delegate(GameObject part)
			{
				part?.SetActive(m_containerUpgradedLvl2);
			});
			if (m_containerUpgradedLvl2 && m_container.m_height < LongshipUpgrades.containerHeight.Value)
			{
				string text = m_container.GetType().Name;
				if (m_nview.IsOwner())
				{
					m_zdo.Set("HasFields", value: true);
					m_zdo.Set(("HasFields" + text).GetStableHashCode(), value: true);
					m_zdo.Set(text + ".m_height", LongshipUpgrades.containerHeight.Value);
				}
				m_container.m_height = LongshipUpgrades.containerHeight.Value;
			}
			if (m_containerUpgradedLvl2 && m_container.GetInventory().GetHeight() < LongshipUpgrades.containerHeight.Value)
			{
				string text2 = m_container.GetInventory().GetType().Name;
				if (m_nview.IsOwner())
				{
					m_zdo.Set("HasFields", value: true);
					m_zdo.Set(("HasFields" + text2).GetStableHashCode(), value: true);
					m_zdo.Set(text2 + ".m_height", LongshipUpgrades.containerHeight.Value);
				}
				m_container.GetInventory().m_height = LongshipUpgrades.containerHeight.Value;
			}
		}
		if (LongshipUpgrades.containerEnabled.Value && (bool)m_storageUpgrade && m_containerUpgradedLvl1 != m_zdo.GetBool(s_containerUpgradedLvl1))
		{
			m_containerUpgradedLvl1 = m_zdo.GetBool(s_containerUpgradedLvl1);
			m_containerPartsLvl1?.Do(delegate(GameObject part)
			{
				part?.SetActive(m_containerUpgradedLvl1);
			});
			if (m_containerUpgradedLvl1 && m_container.m_width < LongshipUpgrades.containerWidth.Value)
			{
				m_container.m_width = LongshipUpgrades.containerWidth.Value;
				string text3 = m_container.GetType().Name;
				if (m_nview.IsOwner())
				{
					m_zdo.Set("HasFields", value: true);
					m_zdo.Set(("HasFields" + text3).GetStableHashCode(), value: true);
					m_zdo.Set(text3 + ".m_width", LongshipUpgrades.containerWidth.Value);
				}
			}
			if (m_containerUpgradedLvl1 && m_container.GetInventory().GetWidth() < LongshipUpgrades.containerWidth.Value)
			{
				m_container.GetInventory().m_width = LongshipUpgrades.containerWidth.Value;
				string text4 = m_container.GetInventory().GetType().Name;
				if (m_nview.IsOwner())
				{
					m_zdo.Set("HasFields", value: true);
					m_zdo.Set(("HasFields" + text4).GetStableHashCode(), value: true);
					m_zdo.Set(text4 + ".m_width", LongshipUpgrades.containerWidth.Value);
				}
			}
		}
		m_storageUpgrade?.SetActive(LongshipUpgrades.containerEnabled.Value && !m_containerUpgradedLvl2);
		bool flag2 = false;
		if (LongshipUpgrades.healthEnabled.Value && m_protectiveParts != null && (bool)m_wnt && m_healthUpgraded != m_zdo.GetBool(s_healthUpgraded))
		{
			m_healthUpgraded = m_zdo.GetBool(s_healthUpgraded);
			m_protectiveParts.Do(delegate(GameObject part)
			{
				part?.SetActive(m_healthUpgraded);
			});
			if (m_healthUpgraded && m_wnt.m_health < (float)LongshipUpgrades.healthUpgradeLvl1.Value)
			{
				m_wnt.m_health = LongshipUpgrades.healthUpgradeLvl1.Value;
				flag2 = true;
			}
		}
		if (LongshipUpgrades.healthEnabled.Value && (bool)m_wnt)
		{
			if (m_ashlandsUpgraded != (m_ashlandsUpgraded = m_zdo.GetBool(s_ashlandsUpgraded)))
			{
				if (m_ashlandsUpgraded && LongshipUpgrades.healthUpgradeLvl2.Value > 0 && m_wnt.m_health < (float)LongshipUpgrades.healthUpgradeLvl2.Value)
				{
					m_wnt.m_health = LongshipUpgrades.healthUpgradeLvl2.Value;
					flag2 = true;
				}
				string text5 = m_ship.GetType().Name;
				if (m_nview.IsOwner())
				{
					m_zdo.Set("HasFields", value: true);
					m_zdo.Set(("HasFields" + text5).GetStableHashCode(), value: true);
					m_zdo.Set(text5 + ".m_ashlandsReady", value: true);
					text5 = m_wnt.GetType().Name;
					m_zdo.Set(("HasFields" + text5).GetStableHashCode(), value: true);
					m_zdo.Set(text5 + ".m_ashDamageResist", value: true);
					m_zdo.Set(text5 + ".m_burnable", value: false);
				}
				UpdateHullPropertyBlocks();
			}
			if (m_ashlandsUpgraded && LongshipUpgrades.ashlandsProtection.Value)
			{
				m_ship.m_ashlandsReady = true;
				m_ship.m_ashlandsDmgTimer = 0f;
				if (m_ship.m_ashdamageEffects.activeSelf)
				{
					m_ship.m_ashdamageEffects.SetActive(value: false);
					m_ship.m_ashlandsFxAudio.Do(delegate(AudioSource item)
					{
						item.Stop();
					});
				}
				if (!m_wnt.m_ashDamageResist)
				{
					m_wnt.m_ashDamageResist = true;
					m_wnt.m_burnable = false;
					m_wnt.m_damages.Apply(s_fireResistantModifiers);
				}
			}
		}
		if (flag2 && m_nview.IsValid() && m_nview.IsOwner())
		{
			m_nview.InvokeRPC(ZNetView.Everybody, "RPC_HealthChanged", m_nview.GetZDO().GetFloat(ZDOVars.s_health, m_wnt.m_health));
		}
		m_healthUpgrade?.SetActive(LongshipUpgrades.healthEnabled.Value && !m_ashlandsUpgraded);
		if (LongshipUpgrades.changeShields.Value && LongshipUpgrades.healthEnabled.Value && m_protectiveParts != null && m_healthUpgraded && m_shieldsStyle != m_zdo.GetInt(s_shieldsStyle))
		{
			m_shieldsStyle = m_zdo.GetInt(s_shieldsStyle);
			if (LongshipUpgrades.maxShields.Value != 0 && m_shieldsStyle > LongshipUpgrades.maxShields.Value && m_nview.IsValid() && m_nview.IsOwner())
			{
				m_shieldsStyle %= LongshipUpgrades.maxShields.Value;
				m_zdo.Set(s_shieldsStyle, m_shieldsStyle);
			}
			UpdateShieldsPropertyBlocks();
		}
		m_shieldsStyles?.SetActive(m_healthUpgraded);
		if (LongshipUpgrades.changeTent.Value && IsTentActive() && m_tentStyle != m_zdo.GetInt(s_tentStyle))
		{
			m_tentStyle = m_zdo.GetInt(s_tentStyle);
			UpdateTentPropertyBlocks();
		}
		if (LongshipUpgrades.changeSail.Value && m_sail != null && m_sail.activeInHierarchy && m_sailStyle != m_zdo.GetInt(s_sailStyle))
		{
			m_sailStyle = m_zdo.GetInt(s_sailStyle);
			UpdateSailPropertyBlocks();
		}
		if (LongshipUpgrades.changeHead.Value && m_heads != null && (bool)m_wnt && m_headStyle != m_zdo.GetInt(s_headStyle))
		{
			m_headStyle = m_zdo.GetInt(s_headStyle);
			for (int num = 0; num < m_heads.Length; num++)
			{
				m_heads[num].SetActive(m_headStyle == num + 1);
			}
			GameObject[] array = new GameObject[3]
			{
				m_wnt.m_new.transform.Find("skull_head").gameObject,
				m_wnt.m_worn.transform.Find("skull_head").gameObject,
				m_wnt.m_broken.transform.Find("skull_head").gameObject
			};
			foreach (GameObject gameObject in array)
			{
				gameObject.SetActive(m_headStyle == 0);
			}
		}
		m_headStyles?.SetActive(LongshipUpgrades.changeHead.Value);
		SetPropertyBlocks();
	}

	private void UpdateFireWarmth(bool heatActive)
	{
		if (!m_fireWarmth)
		{
			return;
		}
		Collider collider = m_fireWarmth.m_collider;
		heatActive = heatActive && m_fireWarmth.isActiveAndEnabled && (bool)collider && collider.enabled;
		m_fireWarmth.m_isHeatType = heatActive;
		m_fireWarmth.m_type = (heatActive ? (EffectArea.Type.Heat | EffectArea.Type.Fire) : EffectArea.Type.None);
		List<Character> collidedWithCharacter = m_fireWarmth.m_collidedWithCharacter;
		if (!heatActive)
		{
			collidedWithCharacter.Clear();
			return;
		}
		for (int num = collidedWithCharacter.Count - 1; num >= 0; num--)
		{
			if (!IsInsideFireWarmth(collidedWithCharacter[num], collider))
			{
				collidedWithCharacter.RemoveAt(num);
			}
		}
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && !collidedWithCharacter.Contains(localPlayer) && IsInsideFireWarmth(localPlayer, collider))
		{
			collidedWithCharacter.Add(localPlayer);
		}
	}

	private static bool IsInsideFireWarmth(Character character, Collider areaCollider)
	{
		if (!character || !character.isActiveAndEnabled || !character.IsPlayer() || character.IsDead() || !character.m_nview || !character.m_nview.IsValid() || !character.IsOwner())
		{
			return false;
		}
		CapsuleCollider collider = character.GetCollider();
		if (!collider || !collider.enabled || !collider.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (!areaCollider.bounds.Intersects(collider.bounds))
		{
			return false;
		}
		Transform transform = areaCollider.transform;
		Transform transform2 = collider.transform;
		Vector3 direction;
		float distance;
		return Physics.ComputePenetration(areaCollider, transform.position, transform.rotation, collider, transform2.position, transform2.rotation, out direction, out distance);
	}

	internal void PartEffect(Vector3 position, int variant) => partEffects.Create(position, Quaternion.identity, null, 1f, variant);
	internal static void BuiltEffect(string station, Vector3 position)
	{
		if (!string.IsNullOrWhiteSpace(station) && buildEffects.TryGetValue(station, out var effects))
			effects?.Create(position, Quaternion.identity);
	}

	private void RequestMissingShipMapData()
	{
		if (!LongshipUpgrades.ShipMapsEnabled || !m_zdo.GetBool(s_mapTableUpgraded) || !m_zdo.GetBool(s_mapDataCompressed))
		{
			m_lastRequestedShipMapRevision = 0;
			m_nextShipMapDataRequestTime = 0f;
			return;
		}
		int num = m_zdo.GetInt(s_shipMapDataRevision);
		if (num > 0)
		{
			if (LongshipUpgrades.TryGetShipMapData(m_zdo.m_uid, out var entry) && entry.Data != null && entry.Revision >= num)
			{
				m_lastRequestedShipMapRevision = 0;
			}
			else if (!(Time.time < m_nextShipMapDataRequestTime) || m_lastRequestedShipMapRevision != num)
			{
				m_lastRequestedShipMapRevision = num;
				m_nextShipMapDataRequestTime = Time.time + 2f;
				LongshipUpgrades.RequestShipMapDataFromServer(m_zdo, num);
			}
		}
	}

	private void UpdateSailPropertyBlocks()
	{
		Renderer renderer = m_sail?.GetComponentInChildren<Renderer>();
		if (!(renderer == null))
		{
			if (m_sailStyle == 0 || customSails.Count == 0)
			{
				ResetPropertyBlock(renderer);
			}
			else
			{
				SetPropertyBlock(renderer, ShaderProps._MainTex, customSails[(m_sailStyle - 1) % ((LongshipUpgrades.maxSails.Value == 0) ? customSails.Count : Math.Min(LongshipUpgrades.maxSails.Value, customSails.Count))]);
			}
		}
	}

	private void UpdateTentPropertyBlocks()
	{
		Renderer renderer = m_tent?.GetComponentInChildren<Renderer>();
		if (!(renderer == null))
		{
			if (m_tentStyle == 0 || customTents.Count == 0)
			{
				ResetPropertyBlock(renderer);
			}
			else
			{
				SetPropertyBlock(renderer, ShaderProps._MainTex, customTents[(m_tentStyle - 1) % ((LongshipUpgrades.maxTents.Value == 0) ? customTents.Count : Math.Min(LongshipUpgrades.maxTents.Value, customTents.Count))]);
			}
		}
	}

	private void UpdateHullPropertyBlocks()
	{
		if (!m_ashlandsUpgraded || LongshipUpgrades.healthUpgradeLvl2.Value <= 0 || !LongshipUpgrades.ashlandsProtection.Value)
		{
			return;
		}
		foreach (Renderer item in new List<Renderer>
		{
			m_wnt.m_new.transform.Find("hull").gameObject.GetComponent<Renderer>(),
			m_wnt.m_new.transform.Find("skull_head").gameObject.GetComponent<Renderer>()
		})
		{
			SetPropertyBlock(item, ShaderProps._MainTex, s_ashlandsHull);
		}
		foreach (Renderer item2 in new List<Renderer>
		{
			m_wnt.m_worn.transform.Find("hull").gameObject.GetComponent<Renderer>(),
			m_wnt.m_broken.transform.Find("hull").gameObject.GetComponent<Renderer>(),
			m_wnt.m_worn.transform.Find("skull_head").gameObject.GetComponent<Renderer>(),
			m_wnt.m_broken.transform.Find("skull_head").gameObject.GetComponent<Renderer>()
		})
		{
			SetPropertyBlock(item2, ShaderProps._MainTex, s_ashlandsHullDamaged);
		}
		if (m_heads == null)
		{
			return;
		}
		foreach (Renderer item3 in m_heads.Select((GameObject head) => head.GetComponent<Renderer>()))
		{
			SetPropertyBlock(item3, ShaderProps._MainTex, s_ashlandsHull);
		}
	}

	private void UpdateShieldsPropertyBlocks()
	{
		if (!LongshipUpgrades.changeShields.Value || !LongshipUpgrades.healthEnabled.Value || m_protectiveParts == null || !m_healthUpgraded)
		{
			return;
		}
		int style = ((m_shieldsStyle > 3) ? ((m_shieldsStyle - 1) % 3 + 1) : m_shieldsStyle);
		int num = ((m_shieldsStyle > 3) ? ((m_shieldsStyle - 4) / 3) : (-1));
		foreach (Renderer item in m_protectiveParts.Select((GameObject head) => head.GetComponent<Renderer>()))
		{
			ResetPropertyBlock(item);
			SetPropertyBlock(item, ShaderProps._Style, style);
			if (-1 < num && num < customShields.Count)
			{
				SetPropertyBlock(item, LongshipPropertyBlocks._StyleTex, customShields[num]);
			}
		}
	}

	private void UpdatePropertyBlocks()
	{
		s_propertyBlocks.Keys.Do(delegate(Renderer renderer)
		{
			renderer.SetPropertyBlock(null);
		});
		s_propertyBlocks.Clear();
		UpdateHullPropertyBlocks();
		UpdateShieldsPropertyBlocks();
		UpdateTentPropertyBlocks();
		UpdateSailPropertyBlocks();
		SetPropertyBlocks();
	}

	private void UpdateLights()
	{
		m_insects?.SetActive(isNightTime && !m_isLampLightDisabled);
		if ((bool)m_light)
		{
			m_light.gameObject.SetActive(!m_isLampLightDisabled);
			m_light.color = LongshipUpgrades.lanternLightColor.Value;
		}
		Color value = LongshipUpgrades.lanternLightColor.Value;
		value.a = 0f;
		if ((bool)m_flare)
		{
			m_flare.gameObject.SetActive(!m_isLampLightDisabled);
			ParticleSystem.MainModule main = m_flare.main;
			main.startColor = Color.Lerp(flareColor, value, 0.5f);
		}
		if ((bool)m_lampRenderer)
		{
			SetPropertyBlock(m_lampRenderer, ShaderProps._EmissionColor, m_isLampLightDisabled ? Color.grey : (Color.white + value));
		}
	}

	private void SetPropertyBlock(Renderer renderer, int nameID, Texture2D tex)
	{
		if (!(renderer == null))
		{
			GetPropertyBlock(renderer).SetTexture(nameID, tex);
		}
	}

	private void SetPropertyBlock(Renderer renderer, int nameID, int style)
	{
		if (!(renderer == null))
		{
			GetPropertyBlock(renderer).SetInt(nameID, style);
		}
	}

	private void SetPropertyBlock(Renderer renderer, int nameID, Color color)
	{
		if (!(renderer == null))
		{
			GetPropertyBlock(renderer).SetColor(nameID, color);
		}
	}

	private void ResetPropertyBlock(Renderer renderer)
	{
		if (s_propertyBlocks.ContainsKey(renderer))
		{
			renderer.SetPropertyBlock(null);
			s_propertyBlocks.Remove(renderer);
			blocksIsDirty = true;
		}
	}

	private MaterialPropertyBlock GetPropertyBlock(Renderer renderer)
	{
		blocksIsDirty = true;
		if (!s_propertyBlocks.TryGetValue(renderer, out var value))
		{
			value = new MaterialPropertyBlock();
			s_propertyBlocks[renderer] = value;
		}
		return value;
	}

	private void CombinePropertyBlocks(MaterialPropertyBlock propertyBlockToCombine)
	{
		foreach (MaterialPropertyBlock value in s_propertyBlocks.Values)
		{
			if (propertyBlockToCombine.HasColor(ShaderProps._Color))
			{
				value.SetColor(ShaderProps._Color, propertyBlockToCombine.GetColor(ShaderProps._Color));
				blocksIsDirty = true;
			}
			if (propertyBlockToCombine.HasColor(ShaderProps._EmissionColor))
			{
				value.SetColor(ShaderProps._EmissionColor, propertyBlockToCombine.GetColor(ShaderProps._EmissionColor));
				blocksIsDirty = true;
			}
		}
		SetPropertyBlocks();
	}

	private void SetPropertyBlocks()
	{
		if (blocksIsDirty)
		{
			s_propertyBlocks.Do(delegate(KeyValuePair<Renderer, MaterialPropertyBlock> rendererBlock)
			{
				rendererBlock.Key.SetPropertyBlock(rendererBlock.Value.isEmpty ? null : rendererBlock.Value);
			});
		}
		blocksIsDirty = false;
	}

	private void InitializeParts()
	{
		m_mast = base.transform.Find("ship/visual/Mast")?.gameObject;
		m_ropes = base.transform.Find("ship/visual/ropes")?.gameObject;
		m_sail = base.transform.Find("ship/visual/Mast/Karve_Sail/Karve_Sail")?.gameObject;
		Transform transform = base.transform.Find("ship/visual/Customize");
		if (!transform)
		{
			return;
		}
		transform.gameObject.SetActive(value: true);
		m_holdersRight = transform.Find("ShipTentHolders")?.gameObject;
		m_holdersLeft = transform.Find("ShipTentHolders (1)")?.gameObject;
		m_holdersRight?.SetActive(value: false);
		m_holdersLeft?.SetActive(value: false);
		Transform transform2 = transform.Find("storage");
		if ((bool)transform2)
		{
			List<GameObject> list = new List<GameObject>();
			List<GameObject> list2 = new List<GameObject>();
			List<GameObject> list3 = new List<GameObject>();
			for (int i = 0; i < transform2.childCount; i++)
			{
				GameObject gameObject = transform2.GetChild(i).gameObject;
				if (gameObject.name.StartsWith("barrel"))
				{
					list.Add(gameObject);
				}
				else if (gameObject.name.StartsWith("Shield"))
				{
					list3.Add(gameObject);
				}
				else
				{
					list2.Add(gameObject);
				}
				gameObject.SetActive(value: false);
			}
			m_containerPartsLvl1 = list.ToArray();
			m_containerPartsLvl2 = list2.ToArray();
			m_protectiveParts = list3.ToArray();
			UnityEngine.Random.State state = UnityEngine.Random.state;
			UnityEngine.Random.InitState((int)m_zdo.m_uid.ID);
			for (int j = 0; j < list.Count; j++)
			{
				list[j].transform.localEulerAngles += new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f);
				switch (j)
				{
				case 0:
					list[j].transform.localPosition = new Vector3(-0.69f, 0.18f, -0.88f);
					break;
				case 1:
					list[j].transform.localPosition = new Vector3(-0.36f, 0.18f, -0.87f);
					break;
				}
				BoxCollider componentInChildren = list[j].GetComponentInChildren<BoxCollider>();
				GameObject gameObject2 = componentInChildren.gameObject;
				UnityEngine.Object.Destroy(componentInChildren);
				gameObject2.AddComponent<CapsuleCollider>();
			}
			for (int k = 0; k < list2.Count; k++)
			{
				switch (k)
				{
				case 0:
				case 5:
				{
					Transform transform3 = new GameObject("ladder_TargetPoint").transform;
					transform3.SetParent(list2[k].transform, worldPositionStays: false);
					transform3.localPosition = new Vector3(0.4f, 0.82f, 0f);
					transform3.localEulerAngles = new Vector3(0f, 270f, 0f);
					Ladder ladder = list2[k].AddComponent<Ladder>();
					ladder.m_useDistance = 1.5f;
					ladder.m_targetPos = transform3;
					ladder.m_name = "$lu_box_name";
					continue;
				}
				case 1:
					list2[k].transform.localPosition = new Vector3(0.08f, 0f, -0.45f);
					break;
				case 3:
					list2[k].transform.localPosition = new Vector3(0f, 0f, -0.84f);
					list2[k].transform.localScale = new Vector3(0.35f, 0.4f, 0.35f);
					break;
				case 4:
					list2[k].transform.localPosition = new Vector3(0.36f, -0.02f, -0.82f);
					list2[k].transform.localScale = new Vector3(0.35f, 0.4f, 0.35f);
					break;
				case 6:
					list2[k].transform.localPosition = new Vector3(0f, 0.26f, -0.57f);
					break;
				case 8:
					list2[k].transform.localScale = new Vector3(0.35f, 0.4f, 0.35f);
					break;
				}
				list2[k].transform.localEulerAngles += new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f);
			}
			UnityEngine.Random.state = state;
		}
		Transform transform4 = transform.Find("ShipTen2_beam");
		if ((bool)transform4)
		{
			m_beamMast = UnityEngine.Object.Instantiate(transform4.gameObject, transform4.parent);
			m_beamMast.name = "ShipTen2_mast";
			m_beamMast.transform.localEulerAngles += new Vector3(90f, 0.1f, 0f);
			m_beamMast.transform.localPosition = new Vector3(0.58f, 0.35f, 0f);
			m_beamMast.SetActive(value: false);
			transform4.localPosition += new Vector3(0.1f, 0f, 0f);
			m_beamTent = transform4.gameObject;
			m_beamTent.SetActive(value: false);
			m_beamMesh = transform4.GetComponentInChildren<Renderer>().gameObject;
			Transform transform5 = AddCollider(m_beamMast.transform, "mast_beam", typeof(BoxCollider));
			transform5.localPosition = new Vector3(0f, 1.58f, -0.48f);
			transform5.localScale = new Vector3(0.16f, 0.16f, 2.5f);
			Transform transform6 = AddCollider(transform4, "lantern_beam", typeof(BoxCollider));
			transform6.localPosition = new Vector3(0f, 1.58f, -1.41f);
			transform6.localScale = new Vector3(0.16f, 0.16f, 0.8f);
			Transform transform7 = AddCollider(transform4, "tent_beam", typeof(BoxCollider));
			transform7.localPosition = new Vector3(0f, 1.58f, 0.23f);
			transform7.localScale = new Vector3(0.16f, 0.16f, 2.05f);
			Transform transform8 = AddCollider(transform4, "sail_beam", typeof(BoxCollider));
			transform8.localPosition = new Vector3(0f, 1.4f, -0.9f);
			transform8.localScale = new Vector3(0.23f, 0.55f, 0.2f);
			m_beamTentCollider = transform7.gameObject;
			m_beamSailCollider = transform8.gameObject;
			if (LongshipUpgrades.lanternEnabled.Value)
			{
				LongshipPartController longshipPartController = transform6.gameObject.AddComponent<LongshipPartController>();
				longshipPartController.m_name = "$lu_part_lantern_name";
				longshipPartController.m_zdoPartDisabled = (LongshipUpgrades.lanternRemovable.Value ? s_lanternDisabled : 0);
				longshipPartController.m_messageEnable = "$lu_part_lantern_enable";
				longshipPartController.m_enableEffects = 1;
				longshipPartController.m_messageDisable = "$lu_part_lantern_disable";
				longshipPartController.m_disableEffects = 1;
				longshipPartController.m_nview = m_nview;
				longshipPartController.m_useDistance = 3f;
				longshipPartController.AddUpgradeRequirement(s_lanternUpgraded, "$lu_part_lantern_upgrade", LongshipUpgrades.ParseRequirements(LongshipUpgrades.lanternUpgradeRecipe.Value), LongshipUpgrades.lanternStation.Value, LongshipUpgrades.lanternStationLvl.Value, LongshipUpgrades.lanternStationRange.Value);
			}
			if (LongshipUpgrades.tentEnabled.Value)
			{
				LongshipPartController longshipPartController2 = transform7.gameObject.AddComponent<LongshipPartController>();
				longshipPartController2.m_name = "$lu_part_tent_name";
				longshipPartController2.m_zdoPartDisabled = (LongshipUpgrades.tentRemovable.Value ? s_tentDisabled : 0);
				longshipPartController2.m_messageEnable = "$lu_part_tent_enable";
				longshipPartController2.m_enableEffects = 0;
				longshipPartController2.m_messageDisable = "$lu_part_tent_disable";
				longshipPartController2.m_disableEffects = 0;
				longshipPartController2.m_nview = m_nview;
				longshipPartController2.m_useDistance = 3f;
				longshipPartController2.AddUpgradeRequirement(s_tentUpgraded, "$lu_part_tent_upgrade", LongshipUpgrades.ParseRequirements(LongshipUpgrades.tentUpgradeRecipe.Value), LongshipUpgrades.tentStation.Value, LongshipUpgrades.tentStationLvl.Value, LongshipUpgrades.tentStationRange.Value);
			}
			if (LongshipUpgrades.changeSail.Value)
			{
				LongshipPartController longshipPartController3 = transform8.gameObject.AddComponent<LongshipPartController>();
				longshipPartController3.m_name = "$lu_part_sail_name";
				longshipPartController3.m_nview = m_nview;
				longshipPartController3.m_messageSwitch = "$lu_part_sail_switch";
				longshipPartController3.m_zdoPartVariant = s_sailStyle;
				longshipPartController3.m_variants = customSails.Count + 1;
				longshipPartController3.m_switchEffects = 0;
			}
		}
		Transform transform9 = transform.Find("ShipTen2 (1)");
		if ((bool)transform9)
		{
			m_tent = transform9.gameObject;
			Transform transform10 = new GameObject("colliders").transform;
			transform10.SetParent(m_tent.transform, worldPositionStays: false);
			Transform transform11 = AddCollider(transform10, "collider_right", typeof(BoxCollider));
			transform11.localPosition = new Vector3(1.58f, 1.18f, -0.65f);
			transform11.localScale = new Vector3(1.9f, 0.01f, 2.6f);
			transform11.localEulerAngles = new Vector3(0f, 0f, -6f);
			Transform transform12 = AddCollider(transform10, "collider_left", typeof(BoxCollider));
			transform12.localPosition = new Vector3(-1.05f, 0.95f, -0.65f);
			transform12.localScale = new Vector3(1f, 0.01f, 2.5f);
			transform12.localEulerAngles = new Vector3(0f, 0f, 23f);
			Transform transform13 = AddCollider(transform10, "collider_left (1)", typeof(BoxCollider));
			transform13.localPosition = new Vector3(-2.1f, 0.7f, -0.55f);
			transform13.localScale = new Vector3(1.15f, 0.01f, 3f);
			transform13.localEulerAngles = new Vector3(0f, 0f, 6f);
			m_tent.SetActive(value: false);
			if (LongshipUpgrades.changeTent.Value)
			{
				for (int l = 0; l < transform10.childCount; l++)
				{
					LongshipPartController longshipPartController4 = transform10.GetChild(l).gameObject.AddComponent<LongshipPartController>();
					longshipPartController4.m_name = "$lu_part_tent_name";
					longshipPartController4.m_nview = m_nview;
					longshipPartController4.m_messageSwitch = "$lu_part_tent_switch";
					longshipPartController4.m_zdoPartVariant = s_tentStyle;
					longshipPartController4.m_variants = customTents.Count + 1;
					longshipPartController4.m_switchEffects = 0;
				}
			}
		}
		if (s_lanternPrefab == null)
		{
			s_lanternPrefab = PrefabAudio.Clone(ObjectDB.instance.GetItemPrefab("Lantern")?.transform.Find("attach/equiped")?.gameObject);
		}
		if ((bool)s_lanternPrefab)
		{
			m_lantern = new GameObject("Lantern")
			{
				layer = 28
			};
			Transform transform14 = m_lantern.transform;
			transform14.SetParent(transform, worldPositionStays: false);
			transform14.localScale = Vector3.one * 0.45f;
			Transform transform15 = UnityEngine.Object.Instantiate(s_lanternPrefab, transform14).transform;
			transform15.name = "Lamp";
			transform15.localPosition = new Vector3(0.23f, 1.9f, 0f);
			transform15.gameObject.layer = 28;
			m_light = transform15.GetComponentInChildren<Light>();
			m_light.color = LongshipUpgrades.lanternLightColor.Value;
			m_flare = transform15.Find("flare").GetComponent<ParticleSystem>();
			if (flareColor == Color.clear)
			{
				flareColor = m_flare.main.startColor.color;
			}
			m_lampRenderer = transform15.Find("default").GetComponent<MeshRenderer>();
			ConfigurableJoint component = transform15.GetComponent<ConfigurableJoint>();
			component.autoConfigureConnectedAnchor = false;
			component.connectedBody = GetComponent<Rigidbody>();
			component.connectedAnchor = new Vector3(0f, 3.01f, -0.45f);
			transform15.GetComponent<CapsuleCollider>().height = 0.44f;
			Transform transform16 = AddCollider(transform14, "collider", typeof(BoxCollider));
			transform16.localPosition = new Vector3(0.2f, 2f, 0f);
			transform16.localScale = new Vector3(0.02f, 0.02f, 0.5f);
			transform16.localEulerAngles = new Vector3(90f, 0f, 0f);
			Transform transform17 = transform.Find("TraderLamp");
			if ((bool)transform17)
			{
				transform17.gameObject.SetActive(value: false);
				Transform transform18 = transform17.Find("insects");
				if ((bool)transform18)
				{
					m_insects = UnityEngine.Object.Instantiate(transform18.gameObject, transform14);
					m_insects.name = "insects";
					m_insects.SetActive(value: false);
					m_insects.transform.localPosition = new Vector3(0.42f, 1.85f, 0f);
					m_insects.layer = 8;
				}
			}
			GameObject gameObject3 = AddCollider(transform, "FireWarmth", typeof(SphereCollider)).gameObject;
			gameObject3.layer = 14;
			gameObject3.transform.localPosition = new Vector3(-1f, 0f, 0f);
			gameObject3.transform.localScale = Vector3.one * 0.45f;
			SphereCollider component2 = gameObject3.GetComponent<SphereCollider>();
			component2.radius = 3f;
			component2.isTrigger = true;
			m_fireWarmth = gameObject3.gameObject.AddComponent<EffectArea>();
			m_fireWarmth.m_playerOnly = true;
			if (LongshipUpgrades.lanternSwitchable.Value)
			{
				LongshipPartController longshipPartController5 = transform14.gameObject.AddComponent<LongshipPartController>();
				longshipPartController5.m_name = "$lu_part_lamp_name";
				longshipPartController5.m_zdoPartDisabled = s_lightsDisabled;
				longshipPartController5.m_messageEnable = "$lu_part_lamp_enable";
				longshipPartController5.m_messageDisable = "$lu_part_lamp_disable";
				longshipPartController5.m_enableEffects = 2;
				longshipPartController5.m_disableEffects = 3;
				longshipPartController5.m_nview = m_nview;
				longshipPartController5.m_useDistance = 2f;
			}
			transform15.gameObject.SetActive(value: true);
			m_lantern.SetActive(value: false);
		}
		GameObject gameObject4 = new GameObject("interactive");
		Transform transform19 = gameObject4.transform;
		transform19.SetParent(transform, worldPositionStays: false);
		if (LongshipUpgrades.mastEnabled.Value || LongshipUpgrades.mastRemovable.Value)
		{
			Transform transform20 = AddCollider(transform19, "mast_controller", typeof(BoxCollider));
			transform20.localPosition = new Vector3(-0.05f, 0.08f, 0f);
			transform20.localScale = new Vector3(0.6f, 0.17f, 0.26f);
			m_mastUpgrade = transform20.gameObject;
			m_mastUpgrade.layer = 16;
			m_mastUpgrade.SetActive(value: true);
			LongshipPartController longshipPartController6 = transform20.gameObject.AddComponent<LongshipPartController>();
			longshipPartController6.m_name = "$lu_part_mast_name";
			longshipPartController6.m_zdoPartDisabled = (LongshipUpgrades.mastRemovable.Value ? s_mastRemoved : 0);
			longshipPartController6.m_messageEnable = "$lu_part_mast_enable";
			longshipPartController6.m_messageDisable = "$lu_part_mast_disable";
			longshipPartController6.m_enableEffects = 1;
			longshipPartController6.m_disableEffects = 1;
			longshipPartController6.m_nview = m_nview;
			longshipPartController6.m_useDistance = 2.5f;
			longshipPartController6.AddUpgradeRequirement(LongshipUpgrades.mastEnabled.Value ? s_mastUpgraded : 0, "$lu_part_mast_upgrade", LongshipUpgrades.ParseRequirements(LongshipUpgrades.mastUpgradeRecipe.Value), LongshipUpgrades.mastStation.Value, LongshipUpgrades.mastStationLvl.Value, LongshipUpgrades.mastStationRange.Value);
		}
		if ((bool)m_container)
		{
			Transform transform21 = AddCollider(transform19, "storage_controller", typeof(BoxCollider));
			transform21.localPosition = new Vector3(-1.9f, -0.02f, 0f);
			transform21.localScale = new Vector3(0.45f, 0.45f, 0.18f);
			transform21.localEulerAngles = new Vector3(0f, 270f, 0f);
			BoxCollider component3 = m_container.GetComponent<BoxCollider>();
			BoxCollider component4 = transform21.GetComponent<BoxCollider>();
			component4.center = component3.center;
			component4.size = component3.size;
			LongshipPartController longshipPartController7 = transform21.gameObject.AddComponent<LongshipPartController>();
			longshipPartController7.m_name = (m_container.m_name.StartsWith("$") ? m_container.m_name : "$msg_cart_storage");
			longshipPartController7.m_nview = m_nview;
			longshipPartController7.AddUpgradeRequirement(s_containerUpgradedLvl1, "$lu_part_container_upgrade1", LongshipUpgrades.ParseRequirements(LongshipUpgrades.containerLvl1UpgradeRecipe.Value), LongshipUpgrades.containerLvl1Station.Value, LongshipUpgrades.containerLvl1StationLvl.Value, LongshipUpgrades.containerLvl1StationRange.Value);
			longshipPartController7.AddUpgradeRequirement(s_containerUpgradedLvl2, "$lu_part_container_upgrade2", LongshipUpgrades.ParseRequirements(LongshipUpgrades.containerLvl2UpgradeRecipe.Value), LongshipUpgrades.containerLvl2Station.Value, LongshipUpgrades.containerLvl2StationLvl.Value, LongshipUpgrades.containerLvl2StationRange.Value);
			m_storageUpgrade = transform21.gameObject;
			m_storageUpgrade.layer = 16;
			m_storageUpgrade.SetActive(value: false);
		}
		Transform healthParent;
		if (m_protectiveParts != null)
		{
			m_healthUpgrade = new GameObject("health");
			healthParent = m_healthUpgrade.transform;
			healthParent.SetParent(transform19, worldPositionStays: false);
			Transform transform22 = base.transform.Find("ship/colliders/left_side");
			if ((bool)transform22)
			{
				for (int m = 1; m < Mathf.Min(transform22.childCount, 5); m++)
				{
					AddHealthController(transform22, m, "health_controller_left", 0.01f);
				}
			}
			Transform transform23 = base.transform.Find("ship/colliders/left_side (1)");
			if ((bool)transform23)
			{
				for (int n = 1; n < Mathf.Min(transform23.childCount, 5); n++)
				{
					AddHealthController(transform23, n, "health_controller_right", -0.01f);
				}
			}
		}
		if (m_protectiveParts != null)
		{
			m_shieldsStyles = new GameObject("shields");
			Transform transform24 = m_shieldsStyles.transform;
			transform24.SetParent(transform19, worldPositionStays: false);
			Transform transform25 = AddCollider(transform24, "shield_controller_right", typeof(BoxCollider));
			transform25.localPosition = new Vector3(-1.16f, 0.2f, 1.11f);
			transform25.localScale = new Vector3(0.95f, 0.45f, 0.05f);
			transform25.localEulerAngles = new Vector3(3f, 355f, 0f);
			Transform transform26 = AddCollider(transform24, "shield_controller_right (1)", typeof(BoxCollider));
			transform26.localPosition = new Vector3(-0.23f, 0.2f, 1.16f);
			transform26.localScale = new Vector3(0.91f, 0.43f, 0.05f);
			transform26.localEulerAngles = new Vector3(3f, 0f, 0f);
			Transform transform27 = AddCollider(transform24, "shield_controller_right (2)", typeof(BoxCollider));
			transform27.localPosition = new Vector3(1.35f, 0.16f, 1.05f);
			transform27.localScale = new Vector3(1.5f, 0.45f, 0.05f);
			transform27.localEulerAngles = new Vector3(3f, 8f, 0f);
			Transform transform28 = AddCollider(transform24, "shield_controller_left", typeof(BoxCollider));
			transform28.localPosition = new Vector3(-1.18f, 0.27f, -1.11f);
			transform28.localScale = new Vector3(0.95f, 0.45f, 0.05f);
			transform28.localEulerAngles = new Vector3(0f, 4f, 0f);
			Transform transform29 = AddCollider(transform24, "shield_controller_left (1)", typeof(BoxCollider));
			transform29.localPosition = new Vector3(-0.25f, 0.27f, -1.16f);
			transform29.localScale = new Vector3(0.89f, 0.45f, 0.05f);
			transform29.localEulerAngles = new Vector3(0f, 2f, 0f);
			Transform transform30 = AddCollider(transform24, "shield_controller_left (2)", typeof(BoxCollider));
			transform30.localPosition = new Vector3(1.33f, 0.23f, -1.1f);
			transform30.localScale = new Vector3(1.37f, 0.45f, 0.05f);
			transform30.localEulerAngles = new Vector3(0f, 352f, 0f);
			if (LongshipUpgrades.changeShields.Value)
			{
				for (int num = 0; num < transform24.childCount; num++)
				{
					LongshipPartController longshipPartController8 = transform24.GetChild(num).gameObject.AddComponent<LongshipPartController>();
					longshipPartController8.m_name = "$lu_part_shields_name";
					longshipPartController8.m_nview = m_nview;
					longshipPartController8.m_messageSwitch = "$lu_part_shields_switch";
					longshipPartController8.m_zdoPartVariant = s_shieldsStyle;
					longshipPartController8.m_variants = 4 + 3 * customShields.Count;
					longshipPartController8.m_switchEffects = 1;
				}
			}
		}
		Transform transform31 = transform.parent.Find("unused");
		if ((bool)transform31)
		{
			Material sharedMaterial = m_wnt?.m_new?.transform?.Find("skull_head")?.GetComponent<MeshRenderer>().sharedMaterial;
			GameObject gameObject5 = new GameObject("heads");
			Transform transform32 = gameObject5.transform;
			transform32.SetParent(transform, worldPositionStays: false);
			List<GameObject> list4 = new List<GameObject>();
			Transform transform33 = transform31.Find("carnyx_head");
			if ((bool)transform33)
			{
				GameObject gameObject6 = UnityEngine.Object.Instantiate(transform33.gameObject, transform32, worldPositionStays: true);
				gameObject6.name = transform33.name;
				gameObject6.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
				gameObject6.SetActive(value: false);
				list4.Add(gameObject6);
			}
			Transform transform34 = transform31.Find("dragon_head");
			if ((bool)transform34)
			{
				GameObject gameObject7 = UnityEngine.Object.Instantiate(transform34.gameObject, transform32, worldPositionStays: true);
				gameObject7.name = transform34.name;
				gameObject7.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
				gameObject7.SetActive(value: false);
				list4.Add(gameObject7);
			}
			Transform transform35 = transform31.Find("oseberg_head");
			if ((bool)transform35)
			{
				GameObject gameObject8 = UnityEngine.Object.Instantiate(transform35.gameObject, transform32, worldPositionStays: true);
				gameObject8.name = transform35.name;
				gameObject8.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
				gameObject8.SetActive(value: false);
				gameObject8.transform.localPosition = Vector3.zero;
				list4.Add(gameObject8);
			}
			m_heads = list4.ToArray();
		}
		if (m_heads != null)
		{
			Transform transform36 = AddCollider(transform19, "heads_controller", typeof(BoxCollider));
			transform36.localPosition = new Vector3(-3.9f, 0.53f, 0f);
			transform36.localScale = new Vector3(0.1f, 0.45f, 0.4f);
			transform36.localEulerAngles = new Vector3(0f, 0f, 63f);
			m_headStyles = transform36.gameObject;
			m_headStyles.layer = 16;
			m_headStyles.SetActive(value: true);
			LongshipPartController longshipPartController9 = transform36.gameObject.AddComponent<LongshipPartController>();
			longshipPartController9.m_name = "$lu_part_head_name";
			longshipPartController9.m_nview = m_nview;
			longshipPartController9.m_messageSwitch = "$lu_part_head_switch";
			longshipPartController9.m_zdoPartVariant = s_headStyle;
			longshipPartController9.m_variants = 4;
			longshipPartController9.m_switchEffects = 1;
		}
		if ((object)s_turretPrefab == null)
		{
			s_turretPrefab = Resources.FindObjectsOfTypeAll<Turret>().FirstOrDefault((Turret ws) => ws.name == "piece_turret")?.gameObject;
		}
		if (s_turretPrefab != null)
		{
			m_turrets = new GameObject("turrets")
			{
				layer = 28
			};
			Transform transform37 = m_turrets.transform;
			transform37.SetParent(transform, worldPositionStays: false);
			Transform transform38 = AddCollider(transform19, "turrets_controller", typeof(BoxCollider));
			transform38.localPosition = new Vector3(-3.35f, 0.1f, 0f);
			transform38.localScale = new Vector3(0.04f, 0.35f, 0.45f);
			m_turretsUpgrade = transform38.gameObject;
			m_turretsUpgrade.layer = 16;
			m_turretsUpgrade.SetActive(value: true);
			LongshipPartController longshipPartController10 = transform38.gameObject.AddComponent<LongshipPartController>();
			longshipPartController10.m_name = "$lu_part_turrets_name";
			longshipPartController10.m_nview = m_nview;
			longshipPartController10.m_zdoPartDisabled = s_turretsDisabled;
			longshipPartController10.m_messageEnable = "$lu_part_turrets_enable";
			longshipPartController10.m_enableEffects = 4;
			longshipPartController10.m_messageDisable = "$lu_part_turrets_disable";
			longshipPartController10.m_disableEffects = 5;
			longshipPartController10.AddUpgradeRequirement(s_turretsUpgraded, "$lu_part_turrets_upgrade", LongshipUpgrades.ParseRequirements(LongshipUpgrades.turretsUpgradeRecipe.Value), LongshipUpgrades.turretsStation.Value, LongshipUpgrades.turretsStationLvl.Value, LongshipUpgrades.turretsStationRange.Value);
			GameObject gameObject9 = UnityEngine.Object.Instantiate(s_turretPrefab.transform.Find("New").gameObject, transform37, worldPositionStays: false);
			gameObject9.name = "turret_right";
			gameObject9.layer = 16;
			gameObject9.SetActive(value: true);
			gameObject9.transform.Find("Base").gameObject.SetActive(value: false);
			gameObject9.transform.localScale = Vector3.one * 0.25f;
			gameObject9.transform.localPosition = new Vector3(-3.3f, -0.01f, 0.53f);
			gameObject9.transform.localEulerAngles = new Vector3(0f, 350f, 0f);
			BoxCollider boxCollider = gameObject9.AddComponent<BoxCollider>();
			boxCollider.center = new Vector3(0f, 0.7f, 0.1f);
			boxCollider.size = new Vector3(1f, 2f, 1f);
			GameObject gameObject10 = UnityEngine.Object.Instantiate(gameObject9, transform37, worldPositionStays: true);
			gameObject10.name = "turret_left";
			gameObject10.transform.localPosition = new Vector3(-3.3f, -0.01f, -0.53f);
			gameObject10.transform.localEulerAngles = new Vector3(0f, 190f, 0f);
			Turret component5 = s_turretPrefab.GetComponent<Turret>();
			ShipTurret.m_shootEffect = component5.m_shootEffect;
			ShipTurret.m_addAmmoEffect = component5.m_addAmmoEffect;
			ShipTurret.m_reloadEffect = component5.m_reloadEffect;
			ShipTurret.m_warmUpStartEffect = component5.m_warmUpStartEffect;
			ShipTurret.m_newTargetEffect = component5.m_newTargetEffect;
			ShipTurret.m_lostTargetEffect = component5.m_lostTargetEffect;
			ShipTurret.m_setTargetEffect = component5.m_setTargetEffect;
			gameObject9.AddComponent<ShipTurret>().SetPositionAtShip(isLeft: false).FillAllowedAmmo(component5.m_allowedAmmo)
				.FillTrophyTargets(component5.m_configTargets)
				.m_destroyedLootPrefab = m_destroyedLootPrefab;
			gameObject10.AddComponent<ShipTurret>().SetPositionAtShip(isLeft: true).FillAllowedAmmo(component5.m_allowedAmmo)
				.FillTrophyTargets(component5.m_configTargets)
				.m_destroyedLootPrefab = m_destroyedLootPrefab;
		}
		if ((object)s_standBossDragonPrefab == null)
		{
			s_standBossDragonPrefab = Resources.FindObjectsOfTypeAll<ItemStand>().FirstOrDefault((ItemStand ws) => ws.transform.root.gameObject.name == "BossStone_DragonQueen")?.gameObject;
		}
		if (s_standBossDragonPrefab != null)
		{
			m_itemstandObject = new GameObject("ItemStand_Bow")
			{
				layer = 28
			};
			Transform transform39 = m_itemstandObject.transform;
			transform39.SetParent(transform, worldPositionStays: false);
			m_itemstandObject.SetActive(value: false);
			GameObject gameObject11 = UnityEngine.Object.Instantiate(s_standBossDragonPrefab, transform39, worldPositionStays: false);
			gameObject11.name = "itemstand";
			gameObject11.layer = 16;
			UnityEngine.Object.Destroy(gameObject11.transform.Find("model/wood_pole (2)").gameObject);
			Transform transform40 = gameObject11.transform.Find("model");
			transform40.gameObject.layer = 16;
			transform40.gameObject.SetActive(value: true);
			Transform transform41 = transform40.Find("plate");
			transform41.localScale = Vector3.one * 0.3f;
			transform41.gameObject.layer = 16;
			UnityEngine.Object.Destroy(transform41.GetComponent<MeshCollider>());
			MeshRenderer component6 = transform41.GetComponent<MeshRenderer>();
			if (standSharedMaterial == null)
			{
				standSharedMaterial = new Material(component6.sharedMaterial)
				{
					shader = shaderStandard
				};
			}
			component6.sharedMaterial = standSharedMaterial;
			Transform transform42 = gameObject11.transform.Find("attach_trophie");
			transform42.localPosition = Vector3.zero;
			transform42.localScale = Vector3.one * 0.75f;
			transform42.gameObject.layer = 16;
			Transform transform43 = gameObject11.transform.Find("dropspawn");
			transform43.localPosition = new Vector3(0.01f, 0.5f, -0.69f);
			transform43.gameObject.layer = 16;
			gameObject11.transform.localScale = Vector3.one * 0.45f;
			gameObject11.transform.localPosition = new Vector3(-4.6f, 0.7f, 0f);
			gameObject11.transform.localEulerAngles = new Vector3(0f, 270f, 0f);
			gameObject11.GetComponent<BoxCollider>().size = new Vector3(0.75f, 1f, 0.5f);
			ItemStand component7 = gameObject11.GetComponent<ItemStand>();
			m_trophyStand = gameObject11.AddComponent<ShipTrophyStand>();
			m_trophyStand.m_activatePowerEffects = component7.m_activatePowerEffects;
			m_trophyStand.m_activatePowerEffectsPlayer = component7.m_activatePowerEffectsPlayer;
			m_trophyStand.m_attachOther = component7.m_attachOther;
			m_trophyStand.m_dropSpawnPoint = component7.m_dropSpawnPoint;
			m_trophyStand.m_effects = component7.m_effects;
			m_trophyStand.m_destroyEffects = component7.m_destroyEffects;
			UnityEngine.Object.Destroy(component7);
			if (LongshipUpgrades.itemStandDisableSpeaking.Value)
			{
				m_itemstandObject.GetComponentInChildren<RandomSpeak>()?.gameObject.SetActive(value: false);
			}
			m_itemstandObject.SetActive(value: true);
		}
		if ((object)s_wisptorchPrefab == null)
		{
			s_wisptorchPrefab = ZNetScene.instance.GetPrefab("piece_groundtorch_mist")?.gameObject;
		}
		if (s_wisptorchPrefab != null)
		{
			m_wisp = UnityEngine.Object.Instantiate(s_wisptorchPrefab.transform.Find("_enabled").gameObject, transform, worldPositionStays: false);
			m_wisp.name = "wisptorch";
			m_wisp.layer = 16;
			m_wisp.SetActive(value: false);
			m_wisp.transform.localScale = Vector3.one * 0.35f;
			m_wisp.transform.localPosition = new Vector3(-0.125f, 4.77f, -0.002f);
			Transform transform44 = m_wisp.transform.Find("Particle System Force Field");
			Demister component8 = transform44.GetComponent<Demister>();
			component8.m_disableForcefieldDelay = 0f;
			component8.CancelInvoke("DisableForcefield");
			transform44.GetComponent<ParticleSystemForceField>().endRange = 13f;
			transform44.localPosition = new Vector3(-2f, -10f, 0f);
			ParticleSystem.MainModule main = m_wisp.transform.Find("sparcs_front").GetComponent<ParticleSystem>().main;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			if (LongshipUpgrades.wispEnabled.Value)
			{
				Transform transform45 = AddCollider(transform19, "wisp_controller", typeof(BoxCollider));
				transform45.localPosition = new Vector3(-0.13f, 1.22f, 0f);
				transform45.localScale = new Vector3(0.11f, 0.25f, 0.12f);
				m_wispUpgrade = transform45.gameObject;
				m_wispUpgrade.layer = 16;
				m_wispUpgrade.SetActive(value: true);
				LongshipPartController longshipPartController11 = transform45.gameObject.AddComponent<LongshipPartController>();
				longshipPartController11.m_name = "$lu_part_wisp_name";
				longshipPartController11.m_zdoPartDisabled = s_wispRemoved;
				longshipPartController11.m_enableEffects = 6;
				longshipPartController11.m_disableEffects = 1;
				longshipPartController11.m_nview = m_nview;
				longshipPartController11.AddUpgradeRequirement(s_wispUpgraded, "$lu_part_wisp_upgrade", LongshipUpgrades.ParseRequirements(LongshipUpgrades.wispUpgradeRecipe.Value), LongshipUpgrades.wispStation.Value, LongshipUpgrades.wispStationLvl.Value, LongshipUpgrades.wispStationRange.Value);
			}
		}
		if (s_mapTablePrefab != null)
		{
			m_mapTable = UnityEngine.Object.Instantiate(s_mapTablePrefab, transform, worldPositionStays: false);
			m_mapTable.name = "maptable";
			m_mapTable.layer = 16;
			m_mapTable.SetActive(value: false);
			m_mapTable.transform.localScale = Vector3.one * 0.45f;
			m_mapTable.transform.localPosition = new Vector3(-1.14f, -0.05f, -0.73f);
			m_mapTable.transform.localEulerAngles = new Vector3(0f, 342.6f, 0f);
			MapTable component9 = m_mapTable.GetComponent<MapTable>();
			component9.m_nview = m_nview;
			component9.m_nview.Register<ZPackage>("MapData", component9.RPC_MapData);
			component9.m_readSwitch = component9.transform.Find("ReadMap").GetComponent<Switch>();
			component9.m_readSwitch.m_onUse = (Switch.Callback)Delegate.Combine(component9.m_readSwitch.m_onUse, new Switch.Callback(component9.OnRead));
			component9.m_readSwitch.m_onHover = (Switch.TooltipCallback)Delegate.Combine(component9.m_readSwitch.m_onHover, new Switch.TooltipCallback(component9.GetReadHoverText));
			component9.m_writeSwitch = component9.transform.Find("WriteMap").GetComponent<Switch>();
			component9.m_writeSwitch.m_onUse = (Switch.Callback)Delegate.Combine(component9.m_writeSwitch.m_onUse, new Switch.Callback(component9.OnWrite));
			component9.m_writeSwitch.m_onHover = (Switch.TooltipCallback)Delegate.Combine(component9.m_writeSwitch.m_onHover, new Switch.TooltipCallback(component9.GetWriteHoverText));
			if (LongshipUpgrades.mapTableEnabled.Value)
			{
				Transform transform46 = AddCollider(transform19, "mapTable_controller", typeof(BoxCollider));
				transform46.localPosition = m_mapTable.transform.localPosition;
				transform46.localScale = new Vector3(0.27f, 0.04f, 0.27f);
				transform46.localEulerAngles = m_mapTable.transform.localEulerAngles;
				m_mapTableUpgrade = transform46.gameObject;
				m_mapTableUpgrade.layer = 16;
				m_mapTableUpgrade.SetActive(value: true);
				LongshipPartController longshipPartController12 = transform46.gameObject.AddComponent<LongshipPartController>();
				longshipPartController12.m_name = "$lu_part_maptable_name";
				longshipPartController12.m_nview = m_nview;
				longshipPartController12.AddUpgradeRequirement(s_mapTableUpgraded, "$lu_part_maptable_upgrade", LongshipUpgrades.ParseRequirements(LongshipUpgrades.mapTableUpgradeRecipe.Value), LongshipUpgrades.mapTableStation.Value, LongshipUpgrades.mapTableStationLvl.Value, LongshipUpgrades.mapTableStationRange.Value);
			}
		}
		void AddHealthController(Transform parent, int num2, string name, float offset)
		{
			GameObject gameObject12 = UnityEngine.Object.Instantiate(parent.GetChild(num2).gameObject, healthParent, worldPositionStays: true);
			gameObject12.name = ((num2 == 0) ? name : $"{name} ({num2})");
			gameObject12.transform.localPosition += new Vector3(0f, 0f, offset);
			LongshipPartController longshipPartController13 = gameObject12.gameObject.AddComponent<LongshipPartController>();
			longshipPartController13.m_nview = m_nview;
			longshipPartController13.m_name = "$lu_part_hull_name";
			longshipPartController13.AddUpgradeRequirement(s_healthUpgraded, "$lu_part_hull_upgrade1", LongshipUpgrades.ParseRequirements(LongshipUpgrades.healthUpgradeRecipe.Value), LongshipUpgrades.healthLvl1Station.Value, LongshipUpgrades.healthLvl1StationLvl.Value, LongshipUpgrades.healthLvl1StationRange.Value);
			if (LongshipUpgrades.healthUpgradeLvl2.Value != 0)
			{
				longshipPartController13.AddUpgradeRequirement(s_ashlandsUpgraded, Localization.instance.Localize("$lu_part_hull_upgrade2", LongshipUpgrades.ashlandsProtection.Value ? "\n$lu_part_hull_upgrade2_ashlands" : ""), LongshipUpgrades.ParseRequirements(LongshipUpgrades.ashlandsUpgradeRecipe.Value), LongshipUpgrades.healthLvl2Station.Value, LongshipUpgrades.healthLvl2StationLvl.Value, LongshipUpgrades.healthLvl2StationRange.Value);
			}
			gameObject12.gameObject.SetActive(value: true);
			gameObject12.gameObject.layer = 16;
		}
	}

	public void OnDestroyed()
	{
		if (m_nview.IsValid() && m_nview.IsOwner())
		{
			DropItemStand();
			DropSpentUpgrades();
		}
	}

	private void DropItemStand()
	{
		if (!m_trophyStand || !m_trophyStand.HaveAttachment())
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(m_trophyStand.GetAttachedItem());
		if (!itemPrefab)
		{
			return;
		}
		Vector3 vector = Vector3.zero;
		Quaternion quaternion = Quaternion.identity;
		Transform transform = itemPrefab.transform.Find("attach");
		if ((bool)itemPrefab.transform.Find("attachobj") && (bool)transform)
		{
			quaternion = transform.transform.localRotation;
			vector = transform.transform.localPosition;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab, m_trophyStand.m_dropSpawnPoint.position + vector, m_trophyStand.m_dropSpawnPoint.rotation * quaternion);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		component.LoadFromExternalZDO(m_trophyStand.m_nview.GetZDO());
		gameObject.GetComponent<Rigidbody>().linearVelocity = Vector3.up * 4f;
		if ((bool)m_destroyedLootPrefab)
		{
			Inventory inventory = SpawnContainer(m_destroyedLootPrefab);
			if (inventory.AddItem(component.m_itemData))
			{
				ZNetScene.instance.Destroy(gameObject);
			}
		}
	}

	public void DropSpentUpgrades()
	{
		if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoBuildCost))
		{
			return;
		}
		Dictionary<int, Piece.Requirement[]> dictionary = new Dictionary<int, Piece.Requirement[]>();
		LongshipPartController[] componentsInChildren = GetComponentsInChildren<LongshipPartController>(includeInactive: true);
		foreach (LongshipPartController longshipPartController in componentsInChildren)
		{
			longshipPartController.AddSpentUpgrades(dictionary);
		}
		if (dictionary.Count != 0)
		{
			dictionary.Values.Do(delegate(Piece.Requirement[] itemsToDrop)
			{
				DropRequirements(itemsToDrop.ToList());
			});
		}
	}

	public void DropRequirements(List<Piece.Requirement> itemsToDrop)
	{
		if ((bool)m_destroyedLootPrefab)
		{
			Inventory inventory = SpawnContainer(m_destroyedLootPrefab);
			while (itemsToDrop.Count > 0)
			{
				Piece.Requirement requirement = itemsToDrop[0];
				if (requirement.m_amount <= 0)
				{
					itemsToDrop.RemoveAt(0);
				}
				else if (inventory.AddItem(ObjectDB.instance.GetItemPrefab(requirement.m_resItem.name), 1))
				{
					requirement.m_amount--;
				}
				else if (!inventory.HaveEmptySlot())
				{
					inventory = SpawnContainer(m_destroyedLootPrefab);
				}
				else
				{
					itemsToDrop.RemoveAt(0);
				}
			}
			return;
		}
		while (itemsToDrop.Count > 0)
		{
			Piece.Requirement requirement2 = itemsToDrop[0];
			while (requirement2.m_amount > 0)
			{
				Vector3 position = base.transform.position + Vector3.up * 0.5f + UnityEngine.Random.insideUnitSphere * 0.3f;
				Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f);
				ItemDrop component = UnityEngine.Object.Instantiate(ObjectDB.instance.GetItemPrefab(requirement2.m_resItem.name), position, rotation).GetComponent<ItemDrop>();
				if (component == null)
				{
					break;
				}
				component.SetStack(requirement2.m_amount);
				requirement2.m_amount -= component.m_itemData.m_stack;
			}
			itemsToDrop.RemoveAt(0);
		}
	}

	public Inventory SpawnContainer(GameObject lootContainerPrefab)
	{
		Vector3 position = base.transform.position + UnityEngine.Random.insideUnitSphere * 1f;
		return UnityEngine.Object.Instantiate(lootContainerPrefab, position, UnityEngine.Random.rotation).GetComponent<Container>().GetInventory();
	}

	public bool IsTentActive()
	{
		return m_tent != null && m_tent.activeInHierarchy;
	}

	public bool IsHeatActive()
	{
		return m_fireWarmth != null && m_fireWarmth.m_isHeatType;
	}

	private static bool IsNightTime()
	{
		return EnvMan.IsNight();
	}

	private static bool IsTimeToLight()
	{
		if (!EnvMan.IsDaylight() || !EnvMan.instance)
		{
			return true;
		}
		float dayFraction = EnvMan.instance.GetDayFraction();
		if (!(dayFraction <= 0.28f))
		{
			return dayFraction >= 0.71f;
		}
		return true;
	}

	internal static void OnGlobalStart()
	{
		shaderStandard = null;
		isNightTime = false;
		isTimeToLight = true;
		FixPrefab();
	}

	internal static void OnGlobalDestroy()
	{
		shaderStandard = null;
		PrefabAudio.Clear();
		partEffects.m_effectPrefabs = Array.Empty<EffectList.EffectData>();
		s_lanternPrefab = null;
		s_turretPrefab = null;
		s_standBossDragonPrefab = null;
		s_wisptorchPrefab = null;
		UnityEngine.Object.Destroy(s_mapTablePrefab);
		s_mapTablePrefab = null;
	}

	private static void FixPrefab()
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab("VikingShip") ?? Resources.FindObjectsOfTypeAll<Ship>().FirstOrDefault((Ship ws) => ws.name == "VikingShip")?.gameObject;
		if (gameObject == null)
		{
			return;
		}
		shaderStandard = gameObject.transform.Find("piece_chest/visual/Cube").GetComponent<MeshRenderer>().sharedMaterial.shader;
		Transform transform = gameObject.transform.Find("ship/visual/Customize/storage");
		for (int num = 0; num < transform.childCount; num++)
		{
			Transform child = transform.GetChild(num);
			if (child.name.StartsWith("default"))
			{
				MeshRenderer component = child.GetComponent<MeshRenderer>();
				if (storageSharedMaterial == null || (object)storageSharedMaterial == null)
				{
					storageSharedMaterial = new Material(component.sharedMaterial)
					{
						shader = shaderStandard
					};
				}
				else
				{
					storageSharedMaterial.shader = shaderStandard;
				}
				component.sharedMaterial = storageSharedMaterial;
			}
		}
		MeshRenderer component2 = gameObject.transform.Find("ship/visual/hull_worn/plank").GetComponent<MeshRenderer>();
		if (plankSharedMaterial == null || (object)plankSharedMaterial == null)
		{
			plankSharedMaterial = new Material(component2.sharedMaterial)
			{
				shader = shaderStandard
			};
		}
		else
		{
			plankSharedMaterial.shader = shaderStandard;
		}
		component2.sharedMaterial = plankSharedMaterial;
		gameObject.transform.Find("ship/visual/hull_worn/plank (1)").GetComponent<MeshRenderer>().sharedMaterial = plankSharedMaterial;
		gameObject.transform.Find("ship/visual/hull_broken/plank").GetComponent<MeshRenderer>().sharedMaterial = plankSharedMaterial;
		gameObject.transform.Find("ship/visual/hull_broken/plank (1)").GetComponent<MeshRenderer>().sharedMaterial = plankSharedMaterial;
		if (!prefabInitialized)
		{
			prefabInitialized = true;
			Transform transform2 = gameObject.transform.Find("ship/visual/Customize/ShipTen2_beam");
			transform2.localPosition += new Vector3(0f, 0.1f, 0f);
			transform2.gameObject.layer = 28;
			Transform transform3 = gameObject.transform.Find("ship/visual/Customize/ShipTen2 (1)");
			transform3.localPosition += new Vector3(0f, 0.08f, 0f);
			Transform transform4 = gameObject.transform.Find("OnboardTrigger");
			transform4.localScale += new Vector3(0.1f, 2f, 0f);
			transform4.localPosition += new Vector3(-0.05f, 1f, 0f);
			Material sharedMaterial = transform3.GetComponentInChildren<MeshRenderer>().sharedMaterial;
			sharedMaterial.SetFloat("_RippleSpeed", 75f);
			sharedMaterial.SetFloat("_RippleDistance", 1.25f);
			gameObject.transform.Find("ship/visual/Mast").localPosition += new Vector3(0f, 0.21f, 0f);
			gameObject.transform.Find("ship/visual/Customize/ShipTentHolders").localPosition += new Vector3(0f, 0.01f, 0f);
			Transform transform5 = gameObject.transform.Find("ship/visual/Customize/ShipTentHolders (1)");
			transform5.localPosition += new Vector3(0.1f, -0.18f, 0.11f);
			transform5.localEulerAngles += new Vector3(0f, 5f, 6.6f);
			Transform transform6 = gameObject.transform.Find("ship/visual/Customize/TraderLamp");
			transform6.gameObject.SetActive(value: false);
			prefabInit = true;
			gameObject.AddComponent<LongshipCustomizableParts>();
			prefabInit = false;
		}
	}

	private static Transform AddCollider(Transform transform, string name, Type type)
	{
		Transform transform2 = new GameObject(name, type).transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.gameObject.layer = 28;
		return transform2;
	}

	internal static void AddCustomTent(string filename)
	{
		AddCustomTexture(customTents, filename);
	}

	internal static void AddCustomSail(string filename)
	{
		AddCustomTexture(customSails, filename);
	}

	internal static void AddCustomShields(string filename)
	{
		AddCustomTexture(customShields, filename);
	}

	private static void AddCustomTexture(List<Texture2D> list, string filename)
	{
		Texture2D tex = new Texture2D(2, 2);
		if (LongshipUpgrades.LoadTextureFromConfigDirectory(filename, ref tex))
		{
			list.Add(tex);
		}
	}

	private static void CheckEffects()
	{
		List<EffectList.EffectData> effectPrefabs;
		if (!partEffects.HasEffects())
		{
			effectPrefabs = new List<EffectList.EffectData>();
			AddEffect(0, "vfx_Place_HildirFabricRoll");
			AddEffect(1, "sfx_gui_repairitem_workbench");
			AddEffect(2, "sfx_FireAddFuel");
			AddEffect(3, "fx_candle_off");
			AddEffect(4, "fx_guardstone_permitted_add");
			AddEffect(5, "fx_guardstone_permitted_removed");
			AddEffect(6, "sfx_demister_start");
			partEffects.m_effectPrefabs = effectPrefabs.ToArray();
		}
		void AddEffect(int variant, string prefabName)
		{
			GameObject gameObject = PrefabAudio.Clone(ZNetScene.instance.GetPrefab(prefabName));
			effectPrefabs.Insert(variant, new EffectList.EffectData
			{
				m_prefab = gameObject,
				m_enabled = (gameObject != null),
				m_variant = variant
			});
		}
	}

	internal static void UpdatePropertyBlocks(GameObject go)
	{
		if (s_allInstances.TryGetValue(go, out var value))
		{
			value.UpdatePropertyBlocks();
		}
	}

	internal static void CombinePropertyBlocks(GameObject go, MaterialPropertyBlock propertyBlockToCombine)
	{
		if (s_allInstances.TryGetValue(go, out var value))
		{
			value.CombinePropertyBlocks(propertyBlockToCombine);
		}
	}

	internal static bool HasShipComponent(GameObject go)
	{
		return s_allInstances.ContainsKey(go);
	}

	internal static bool TryGetShipComponent(Ship ship, out LongshipCustomizableParts parts)
	{
		return s_allInstances.TryGetValue(ship.gameObject, out parts) || ship.TryGetComponent<LongshipCustomizableParts>(out parts);
	}

	private static void GetHildirMapTable()
	{
		if (!s_mapTablePrefab)
		{
			ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation loc) => loc.m_prefabName == "Hildir_camp");
			if (zoneLocation != null && zoneLocation.m_prefab.IsValid)
			{
				zoneLocation.m_prefab.Load();
				s_mapTablePrefab = UnityEngine.Object.Instantiate(zoneLocation.m_prefab.Asset.transform.Find("stuff/hildir_maptable")?.gameObject);
				s_mapTablePrefab.name = "LongshipUpgrades_MapTable";
				s_mapTablePrefab.SetActive(value: false);
				Transform transform = s_mapTablePrefab.transform.Find("default");
				LongshipUpgrades.FixMeshRendererProperties(transform.GetComponent<MeshRenderer>());
				zoneLocation.m_prefab.Release();
				UnityEngine.Object.DestroyImmediate(transform.GetComponent<MeshCollider>());
				UnityEngine.Object.DestroyImmediate(s_mapTablePrefab.GetComponent<Vegvisir>());
				UnityEngine.Object.DestroyImmediate(s_mapTablePrefab.GetComponent<LODGroup>());
				UnityEngine.Object.DestroyImmediate(s_mapTablePrefab.transform.Find("low")?.gameObject);
				Transform transform2 = AddCollider(s_mapTablePrefab.transform, "ReadMap", typeof(BoxCollider));
				transform2.localPosition = new Vector3(-0.2f, 0.9f, 0f);
				transform2.localScale = new Vector3(0.4f, 0.1f, 0.6f);
				Switch obj = transform2.gameObject.AddComponent<Switch>();
				obj.m_name = "$piece_cartographytable";
				transform2.gameObject.layer = 28;
				transform2.gameObject.SetActive(value: true);
				Transform transform3 = AddCollider(s_mapTablePrefab.transform, "WriteMap", typeof(BoxCollider));
				transform3.localPosition = new Vector3(0.2f, 0.9f, 0f);
				transform3.localScale = new Vector3(0.4f, 0.1f, 0.6f);
				Switch obj2 = transform3.gameObject.AddComponent<Switch>();
				obj2.m_name = "$piece_cartographytable";
				transform3.gameObject.layer = 28;
				transform3.gameObject.SetActive(value: true);
				MapTable mapTable = s_mapTablePrefab.AddComponent<MapTable>();
				mapTable.m_writeEffects = ZNetScene.instance.GetPrefab("piece_cartographytable")?.GetComponent<MapTable>()?.m_writeEffects;
				mapTable.m_name = "$piece_cartographytable";
			}
		}
	}
}
