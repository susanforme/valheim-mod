using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestLaid : MonoBehaviour
{
	private float goneSince = -1f;

	private float next;

	private void Update()
	{
		if (!(Time.time < next))
		{
			next = Time.time + 0.25f;
			if (QuestSites.Supported(transform.position))
			{
				goneSince = -1f;
			}
			else if (goneSince < 0f)
			{
				goneSince = Time.time;
			}
			else if (!(Time.time - goneSince < 10f))
			{
				Plugin.Instance.LoggerGarden("Quest thing " + name + ": what it stood on at " + transform.position.ToString("F1") + " is gone, it is laid anew.");
				Object.Destroy(gameObject);
			}
		}
	}
}
