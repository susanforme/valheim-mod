using UnityEngine;

namespace Hooked.Framework;

internal class UIRootHost : MonoBehaviour
{
	private void Update()
	{
		InputBlocker.Tick();
		UIPanels.Tick();
	}
}
