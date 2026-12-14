using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Plans;

internal class OdinLevelPrefab
{
	private int radius = 10;

	private float distance = 1f;

	private KitbashObject odinLevelPrefab;

	public OdinLevelPrefab(AssetBundle planbuildBundle)
	{
		odinLevelPrefab = KitbashManager.Instance.AddKitbash(planbuildBundle.LoadAsset<GameObject>("piece_odin_level"), new KitbashConfig
		{
			Layer = "piece",
			KitbashSources = new List<KitbashSourceConfig>
			{
				new KitbashSourceConfig
				{
					SourcePrefab = "SurtlingCore",
					SourcePath = "attach/core",
					TargetParentPath = "new",
					Scale = Vector3.one * 0.1104584f
				}
			}
		});
		KitbashObject kitbashObject = odinLevelPrefab;
		kitbashObject.OnKitbashApplied = (Action)Delegate.Combine(kitbashObject.OnKitbashApplied, new Action(InitLaserGrid));
		CustomPiece customPiece = new CustomPiece(odinLevelPrefab.Prefab, fixReference: false, new PieceConfig
		{
			PieceTable = "Hammer",
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "SurtlingCore",
					Recover = true
				}
			}
		});
		PieceManager.Instance.AddPiece(customPiece);
		customPiece.PiecePrefab.AddComponent<OdinLevel>();
	}

	private void InitLaserGrid()
	{
		Material material = Resources.FindObjectsOfTypeAll<Material>().First((Material k) => k.name == "Default-Line");
		int num = 1 + (int)Math.Ceiling((float)radius * 2f / distance);
		List<GameObject> list = new List<GameObject>();
		int num2 = 0;
		for (int num3 = -2; num3 <= 2; num3++)
		{
			for (int num4 = -2; num4 <= 2; num4++)
			{
				Color color = ((num3 == 0 && num4 == 0) ? Color.red : Color.gray);
				list.Add(CreateLaser(num2++, new Vector3(-2f, num3, num4), new Vector3(2f, num3, num4), material, color));
				list.Add(CreateLaser(num2++, new Vector3(num3, -2f, num4), new Vector3(num3, 2f, num4), material, color));
				list.Add(CreateLaser(num2++, new Vector3(num3, num4, -2f), new Vector3(num3, num4, 2f), material, color));
			}
		}
	}

	private GameObject CreateLaser(int i, Vector3 first, Vector3 second, Material material, Color color)
	{
		GameObject gameObject = new GameObject("laser_" + i, typeof(LineRenderer));
		LineRenderer component = gameObject.GetComponent<LineRenderer>();
		component.useWorldSpace = false;
		component.material = material;
		component.startColor = color;
		component.endColor = color;
		component.startWidth = 0.005f;
		component.endWidth = 0.005f;
		component.SetPositions(new Vector3[2] { first, second });
		gameObject.transform.SetParent(odinLevelPrefab.Prefab.transform);
		return gameObject;
	}
}
