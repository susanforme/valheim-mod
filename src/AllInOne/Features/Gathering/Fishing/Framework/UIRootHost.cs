using UnityEngine;

namespace AllInOne.Angling.Framework;

internal class UIRootHost : MonoBehaviour
{
	private void Update()
	{
		InputBlocker.Tick();
		UIPanels.Tick();
	}
}
