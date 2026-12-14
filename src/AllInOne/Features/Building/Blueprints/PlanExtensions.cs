using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PlanBuild;

internal static class Extensions
{
	public static void Highlight(this WearNTear self, Color color, float highlightTime = 0f)
	{
		if (!AllInOne.Settings.Dedicated) AllInOne.CommunityPatch.Client.BuildingBatch.Suspend(self);
		if (self.m_oldMaterials == null)
		{
			self.m_oldMaterials = new List<WearNTear.OldMeshData>();
			foreach (Renderer highlightRenderer in self.GetHighlightRenderers())
			{
				WearNTear.OldMeshData item = default(WearNTear.OldMeshData);
				item.m_materials = highlightRenderer.sharedMaterials;
				item.m_color = new Color[item.m_materials.Length];
				item.m_emissiveColor = new Color[item.m_materials.Length];
				for (int i = 0; i < item.m_materials.Length; i++)
				{
					if (item.m_materials[i].HasProperty("_Color"))
					{
						item.m_color[i] = item.m_materials[i].GetColor("_Color");
					}
					if (item.m_materials[i].HasProperty("_EmissionColor"))
					{
						item.m_emissiveColor[i] = item.m_materials[i].GetColor("_EmissionColor");
					}
				}
				item.m_renderer = highlightRenderer;
				self.m_oldMaterials.Add(item);
			}
		}
		IEnumerable<WearNTear.OldMeshData> enumerable = self.m_oldMaterials.Where((WearNTear.OldMeshData mat) => mat.m_renderer);
		foreach (WearNTear.OldMeshData item2 in enumerable)
		{
			Material[] materials = item2.m_renderer.materials;
			IEnumerable<Material> enumerable2 = materials.Where((Material material) => material.HasProperty("_EmissionColor") && material.HasProperty("_Color"));
			foreach (Material item3 in enumerable2)
			{
				item3.SetColor("_EmissionColor", color * 0.3f);
				item3.color = color;
			}
		}
		self.CancelInvoke("ResetHighlight");
		if (highlightTime > 0f)
		{
			self.Invoke("ResetHighlight", highlightTime);
		}
	}

	public static ZDOID? GetZDOID(this Piece piece)
	{
		return piece?.m_nview?.GetZDO()?.m_uid;
	}

	public static ZDOID? GetZDOID(this WearNTear wearNTear)
	{
		return wearNTear?.m_nview?.GetZDO()?.m_uid;
	}
}
