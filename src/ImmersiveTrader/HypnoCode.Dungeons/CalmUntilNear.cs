using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class CalmUntilNear : MonoBehaviour
{
	internal float Wake = 11f;

	private BaseAI ai;

	private Character character;

	private float view;

	private float hear;

	private float alert;

	private void Start()
	{
		ai = GetComponent<BaseAI>();
		character = GetComponent<Character>();
		if (ai == null)
		{
			Object.Destroy(this);
			return;
		}
		view = ai.m_viewRange;
		hear = ai.m_hearRange;
		MonsterAI monsterAI = ai as MonsterAI;
		if (monsterAI != null)
		{
			alert = monsterAI.m_alertRange;
		}
		ai.m_viewRange = 3f;
		ai.m_hearRange = 3f;
		if (monsterAI != null)
		{
			monsterAI.m_alertRange = 0f;
		}
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		bool num = localPlayer != null && (localPlayer.transform.position - transform.position).sqrMagnitude < Wake * Wake;
		bool flag = character != null && character.GetHealth() < character.GetMaxHealth() - 0.5f;
		if (num || flag)
		{
			Object.Destroy(this);
		}
	}

	private void OnDestroy()
	{
		if (!(ai == null))
		{
			ai.m_viewRange = view;
			ai.m_hearRange = hear;
			MonsterAI monsterAI = ai as MonsterAI;
			if (monsterAI != null)
			{
				monsterAI.m_alertRange = alert;
			}
		}
	}
}
