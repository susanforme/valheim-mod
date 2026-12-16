using System.Collections;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal sealed class BfGenderVariant : MonoBehaviour
{
	public SkinnedMeshRenderer male;

	public SkinnedMeshRenderer female;

	private int shown = -1;

	private int tick;

	private void Start()
	{
		Apply();
		StartCoroutine(Later());
	}

	private IEnumerator Later()
	{
		yield return new WaitForSeconds(3f);
		Player componentInParent = GetComponentInParent<Player>();
		if (componentInParent != null && componentInParent == Player.m_localPlayer)
		{
			BfGear.Diag((string m) =>
			{
				Plugin.Log.LogInfo(m);
			});
		}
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
