// Adapted from Meldurson, LetMeTameYou 0.1.1.
using UnityEngine;

namespace AllInOne.Domestication;

internal class ZDOChanger : MonoBehaviour
{
	public string newName = null;

	private void Awake()
	{
		ZNetView component = base.gameObject.GetComponent<ZNetView>();
		if (!component || !component.IsValid())
		{
			return;
		}
		if (newName == null)
		{
			newName = base.gameObject.name.Replace("_tamed", "").Replace("(Clone)", "");
		}
		if (!ZNetScene.instance.GetPrefab(newName.GetStableHashCode()))
		{
			DBG.blogWarning(Loc.T("ZDOChanger.Prefab_not_found") + newName);
			return;
		}
		base.gameObject.name = newName + "(Clone)";
		if (component.IsOwner()) component.GetZDO().SetPrefab(newName.GetStableHashCode());
	}
}
