using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

public sealed class RnrLevelLock : MonoBehaviour
{
	private void Start()
	{
		Character component = GetComponent<Character>();
		ZNetView component2 = GetComponent<ZNetView>();
		if (!(component == null) && !(component2 == null) && component2.IsValid() && component2.IsOwner() && component.GetLevel() != 1)
		{
			float health = component.GetHealth();
			component.SetLevel(1);
			component.SetHealth(Mathf.Min(health, component.GetMaxHealth()));
		}
	}
}
