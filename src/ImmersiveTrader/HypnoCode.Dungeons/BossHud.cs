using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Dungeons;

public sealed class BossHud : MonoBehaviour
{
	internal const string HostName = "HC_BossHud";

	internal Character Boss;

	private GradientBar gradient;

	private void Start()
	{
		Color[] array = Difficulty.NameColours(Boss);
		Transform parent = base.transform.parent;
		if (array == null || array.Length < 2 || parent == null)
		{
			return;
		}
		Transform transform = parent.Find("Name");
		if (transform != null)
		{
			transform.localScale = Vector3.one * 1.2f;
		}
		Transform transform2 = parent.Find("Health/health_fast");
		GuiBar guiBar = ((transform2 != null) ? transform2.GetComponent<GuiBar>() : null);
		if (!(guiBar == null) && !(guiBar.m_bar == null) && !(guiBar.m_bar.GetComponent<Image>() == null))
		{
			gradient = guiBar.m_bar.GetComponent<GradientBar>();
			if (gradient == null)
			{
				gradient = guiBar.m_bar.gameObject.AddComponent<GradientBar>();
			}
			gradient.Colours = array;
			gradient.Bar = guiBar;
		}
	}

	private void LateUpdate()
	{
		if (gradient != null)
		{
			gradient.Pulse = Difficulty.Pulse();
		}
	}
}
