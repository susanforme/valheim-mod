using System.Collections;
using UnityEngine;

namespace Magic_Supremacy;

public sealed class MemoryDiagnosticsRunner : MonoBehaviour
{
	private IEnumerator Start()
	{
		yield return new WaitForSecondsRealtime(10f);
		TextureQualitySystem.Snapshot("10 SECONDS AFTER STARTUP");
		yield return new WaitForSecondsRealtime(50f);
		TextureQualitySystem.Snapshot("60 SECONDS AFTER STARTUP");
		yield return new WaitForSecondsRealtime(120f);
		TextureQualitySystem.Snapshot("180 SECONDS AFTER STARTUP");
		Object.Destroy(gameObject);
	}
}
