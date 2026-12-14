using System.Collections.Generic;
using UnityEngine;

namespace VNEI.Logic.Compatibility;

public class PlanBuild
{
	private static List<string> disableToolPieces = new List<string>
	{
		"piece_bpcapture", "piece_bpselectadd", "piece_bpselectremove", "piece_bpselectedit", "piece_bpsnappoint", "piece_bpcenterpoint", "piece_bpterrainmod", "piece_bpdelete", "piece_bpterrain", "piece_bpobjects",
		"piece_bppaint", "piece_plan_delete"
	};

	public static void Init()
	{
		Indexing.OnDisableItems += delegate(GameObject prefab)
		{
			if (prefab.GetComponent<global::PlanBuild.Plans.PlanPiece>())
			{
				Indexing.DisableItem(prefab.name, "is PlanBuild PlanPiece");
			}
		};
		Indexing.AfterDisableItems += delegate
		{
			foreach (string disableToolPiece in disableToolPieces)
			{
				Indexing.DisableItem(disableToolPiece, "is PlanBuild tool piece");
			}
		};
	}
}
