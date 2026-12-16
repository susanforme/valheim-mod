using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class RootSpot : MonoBehaviour, Interactable
{
	internal QuestDef Q;

	internal int Step;

	internal ObjectiveDef O;

	private float next;

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || !(user is Player))
		{
			return false;
		}
		return QuestSites.RootPlaced(Q, Step, O, this);
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	internal string Prompt()
	{
		return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] " + ((O != null && !string.IsNullOrEmpty(O.Prompt)) ? O.Prompt : Tr.T("Set up the extractor")));
	}

	private void Update()
	{
		if (!(Time.time < next))
		{
			next = Time.time + 1f;
			if (Q == null || QuestProgress.GetState(Q) != QuestState.Active || QuestProgress.Step(Q) != Step)
			{
				Object.Destroy(this);
			}
		}
	}

	private void OnDestroy()
	{
		QuestMarkers.ReleaseRoot(gameObject);
	}
}
