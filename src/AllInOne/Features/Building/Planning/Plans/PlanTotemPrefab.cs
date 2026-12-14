using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanTotemPrefab
{
	public const string PlanTotemPieceName = "piece_plan_totem";

	public static KitbashObject PlanTotemKitbash;

	public static void UpdateGlowColor(GameObject prefab)
	{
		if ((bool)prefab)
		{
			MeshRenderer component = prefab.transform.Find("new/totem").GetComponent<MeshRenderer>();
			component.materials.First((Material material) => material.name.StartsWith("Guardstone_OdenGlow_mat")).SetColor("_EmissionColor", Config.GlowColorConfig.Value);
		}
	}

	public static void Create(AssetBundle planbuildBundle)
	{
		PlanTotemKitbash = KitbashManager.Instance.AddKitbash(planbuildBundle.LoadAsset<GameObject>("piece_plan_totem"), new KitbashConfig
		{
			FixReferences = true,
			KitbashSources = new List<KitbashSourceConfig>
			{
				new KitbashSourceConfig
				{
					Name = "totem",
					TargetParentPath = "new",
					SourcePrefab = "guard_stone",
					SourcePath = "new/default",
					Scale = Vector3.one * 0.6f
				},
				new KitbashSourceConfig
				{
					Name = "chest",
					TargetParentPath = "new",
					SourcePrefab = "piece_chest_private",
					SourcePath = "New",
					Position = new Vector3(0f, 0f, 0.591f),
					Scale = Vector3.one * 0.9f,
					Rotation = Quaternion.Euler(180f, 180f, 180f)
				},
				new KitbashSourceConfig
				{
					Name = "hammer",
					TargetParentPath = "new/pivot",
					SourcePrefab = "Hammer",
					SourcePath = "attach/hammer",
					Position = new Vector3(0.07f, 1.9f, 0f),
					Rotation = Quaternion.Euler(0f, 0f, 20f),
					Scale = Vector3.one * 0.3f
				}
			}
		});
		KitbashObject planTotemKitbash = PlanTotemKitbash;
		planTotemKitbash.OnKitbashApplied = (Action)Delegate.Combine(planTotemKitbash.OnKitbashApplied, (Action)delegate
		{
			GameObject connectionPrefab = PrefabManager.Instance.GetPrefab("forge_ext1").GetComponent<StationExtension>().m_connectionPrefab;
			GameObject connectionPrefab2 = PrefabManager.Instance.CreateClonedPrefab("vfx_PlanBuildConnection", connectionPrefab);
			GameObject prefab = PlanTotemKitbash.Prefab;
			if (!AllInOne.Settings.Dedicated) ShaderHelper.UpdateTextures(prefab.transform.Find("new/pivot/hammer").gameObject, ShaderHelper.ShaderState.Supported);
			PlanTotem planTotem = prefab.AddComponent<PlanTotem>();
			PlanTotem.m_connectionPrefab = connectionPrefab2;
			planTotem.m_name = "$piece_plan_totem_container";
			planTotem.m_open = prefab.transform.Find("new/chest/privatechesttop_open").gameObject;
			planTotem.m_closed = prefab.transform.Find("new/chest/privatechesttop_closed").gameObject;
			if (AllInOne.Settings.Dedicated) return;
			MeshRenderer component = prefab.transform.Find("new/totem").GetComponent<MeshRenderer>();
			component.materials.First((Material material) => material.name.StartsWith("Guardstone_OdenGlow_mat")).SetColor("_EmissionColor", Config.GlowColorConfig.Value);
			CircleProjector componentInChildren = prefab.GetComponentInChildren<CircleProjector>(includeInactive: true);
			componentInChildren.m_prefab = PrefabManager.Instance.GetPrefab("guard_stone").GetComponentInChildren<CircleProjector>().m_prefab;
			componentInChildren.m_radius = Config.RadiusConfig.Value;
		});
		CustomPiece customPiece = new CustomPiece(PlanTotemKitbash.Prefab, fixReference: false, new PieceConfig
		{
			PieceTable = "Hammer",
			Usage = new string[2]
			{
				PieceUsages.Misc,
				PieceUsages.Building
			},
			Requirements = new RequirementConfig[2]
			{
				new RequirementConfig
				{
					Item = "Wood",
					Amount = 1,
					Recover = true
				},
				new RequirementConfig
				{
					Item = "GreydwarfEye",
					Amount = 1,
					Recover = true
				}
			}
		});
		PieceManager.Instance.AddPiece(customPiece);
	}
}
