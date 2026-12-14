// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class StationBadgeUI : MonoBehaviour
{
	public Image Icon;

	public Text LevelText;

	public float IconSize;

	public void Apply(PinnedRecipeData data, int fontSize)
	{
		bool flag = data != null && !data.IsGroup && data.StationName != null && data.StationIcon != null && PinModule.ShowStationRequirement.Value;
		if (base.gameObject.activeSelf != flag)
		{
			base.gameObject.SetActive(flag);
		}
		if (!flag)
		{
			return;
		}
		if (Icon != null)
		{
			Icon.sprite = data.StationIcon;
			Icon.color = Color.white;
		}
		if (LevelText != null)
		{
			bool flag2 = data.StationLevel > 0;
			if (LevelText.gameObject.activeSelf != flag2)
			{
				LevelText.gameObject.SetActive(flag2);
			}
			LevelText.text = (flag2 ? data.StationLevel.ToString() : "");
			LevelText.fontSize = fontSize;
			LevelText.color = StationBadge.ColorFor(data.StationState);
		}
	}
}
