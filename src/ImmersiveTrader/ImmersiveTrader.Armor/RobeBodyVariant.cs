using UnityEngine;

namespace ImmersiveTrader.Armor;

internal sealed class RobeBodyVariant : MonoBehaviour
{
	private VisEquipment wearer;

	private SkinnedMeshRenderer[] skins;

	private int current = -1;

	private void OnEnable()
	{
		current = -1;
		Refresh();
	}

	private void LateUpdate()
	{
		Refresh();
	}

	internal void Refresh()
	{
		if (wearer == null)
		{
			wearer = GetComponentInParent<VisEquipment>();
		}
		if (wearer == null)
		{
			return;
		}
		int modelIndex = wearer.GetModelIndex();
		if (modelIndex != current)
		{
			current = modelIndex;
			if (skins == null)
			{
				skins = GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			}
			SkinnedMeshRenderer bodyModel = wearer.m_bodyModel;
			SkinnedMeshRenderer[] array = skins;
			foreach (SkinnedMeshRenderer skinnedMeshRenderer in array)
			{
				skinnedMeshRenderer.rootBone = bodyModel.rootBone;
				skinnedMeshRenderer.bones = bodyModel.bones;
				skinnedMeshRenderer.quality = SkinQuality.Bone4;
				skinnedMeshRenderer.gameObject.SetActive(skinnedMeshRenderer.name == ((modelIndex == 0) ? "male" : "female"));
			}
		}
	}
}
