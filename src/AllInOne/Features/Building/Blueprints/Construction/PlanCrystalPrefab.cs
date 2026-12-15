using System;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanCrystalPrefab
{
	private const string PrefabName = "PlanCrystal";

	private const string LocalizationName = "plan_crystal";

	public static bool ShowRealTextures;

	private static Sprite CrystalIcon;

	private static CustomItem PlanCrystalItem;

	public static void Create(AssetBundle planbuildBundle)
	{
		CrystalIcon = planbuildBundle.LoadAsset<Sprite>("plan_crystal");
		PrefabManager.OnVanillaPrefabsAvailable += CreatePlanCrystalItem;
		if (!AllInOne.Settings.Dedicated) ItemManager.OnItemsRegistered += FixShader;
	}

	private static void CreatePlanCrystalItem()
	{
		try
		{
			AllInOne.AllInOnePlugin.Log.LogDebug("Creating PlanCrystal item");
			PlanCrystalItem = new CustomItem("PlanCrystal", "GreydwarfEye", new ItemConfig
			{
				Name = "$item_plan_crystal",
				Description = "$item_plan_crystal_description",
				Icons = new Sprite[1] { CrystalIcon },
				CraftingStation = "piece_workbench",
				Requirements = new RequirementConfig[1]
				{
					new RequirementConfig
					{
						Item = "GreydwarfEye",
						Amount = 1
					}
				}
			});
			ItemDrop.ItemData.SharedData shared = PlanCrystalItem.ItemDrop.m_itemData.m_shared;
			StatusEffect statusEffect = ScriptableObject.CreateInstance(typeof(StatusEffect)) as StatusEffect;
			statusEffect.m_icon = CrystalIcon;
			statusEffect.m_startMessageType = MessageHud.MessageType.Center;
			statusEffect.m_startMessage = "$message_plan_crystal_start";
			statusEffect.m_stopMessageType = MessageHud.MessageType.Center;
			statusEffect.m_stopMessage = "$message_plan_crystal_stop";
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("PlanCrystalStartEffect", "vfx_blocked");
			gameObject.AddComponent<StartPlanCrystalStatusEffect>();
			statusEffect.m_startEffects = new EffectList
			{
				m_effectPrefabs = new EffectList.EffectData[1]
				{
					new EffectList.EffectData
					{
						m_enabled = true,
						m_prefab = gameObject,
						m_attach = true
					}
				}
			};
			GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab("PlanCrystalStopEffect", "vfx_blocked");
			gameObject2.AddComponent<StopPlanCrystalStatusEffect>();
			statusEffect.m_stopEffects = new EffectList
			{
				m_effectPrefabs = new EffectList.EffectData[1]
				{
					new EffectList.EffectData
					{
						m_enabled = true,
						m_prefab = gameObject2,
						m_attach = true
					}
				}
			};
			shared.m_equipStatusEffect = statusEffect;
			shared.m_itemType = ItemDrop.ItemData.ItemType.Utility;
			shared.m_maxStackSize = 1;
			shared.m_centerCamera = true;
			shared.m_maxQuality = 1;
			ItemManager.Instance.AddItem(PlanCrystalItem);
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error caught while creating the PlanCrytal item: {arg}");
		}
		finally
		{
			PrefabManager.OnVanillaPrefabsAvailable -= CreatePlanCrystalItem;
		}
	}

	private static void FixShader()
	{
		ShaderHelper.UpdateTextures(PlanCrystalItem.ItemDrop.m_itemData.m_dropPrefab, ShaderHelper.ShaderState.Supported);
	}
}
