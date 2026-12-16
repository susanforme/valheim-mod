using UnityEngine;

namespace ImmersiveTrader.Armor;

internal sealed class AsGenderVariant : MonoBehaviour
{
	public SkinnedMeshRenderer male;

	public SkinnedMeshRenderer female;

	private int shown = -1;

	private int tick;

	private void Start()
	{
		Apply();
	}

	private void Update()
	{
		if (++tick % 45 == 0)
		{
			Apply();
		}
	}

	private void Apply()
	{
		int num = 0;
		try
		{
			VisEquipment componentInParent = GetComponentInParent<VisEquipment>();
			if (componentInParent != null)
			{
				num = componentInParent.GetModelIndex();
			}
		}
		catch
		{
			num = 0;
		}
		if (num != shown)
		{
			shown = num;
			if (male != null)
			{
				male.enabled = num == 0;
			}
			if (female != null)
			{
				female.enabled = num != 0;
			}
		}
	}
}
