using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal sealed class NineStepsDoom : MonoBehaviour
{
	private Character _character;

	private ZDOID _attacker;

	private int _stepsLeft;

	internal void Begin(Character character, ZDOID attacker)
	{
		_character = character;
		_attacker = attacker;
		_stepsLeft = NineSteps.Steps;
		character.GetSEMan().RemoveStatusEffect(SEMan.s_statusEffectPoison, quiet: true);
		NineSteps.ShowDoomed(character);
		NineSteps.PlayFx("sfx_Poison_Start", character);
		ApplySlow();
		float stepInterval = NineSteps.StepInterval;
		InvokeRepeating("Step", stepInterval, stepInterval);
	}

	[UsedImplicitly]
	private void Step()
	{
		if (_character == null || _character.IsDead() || _character.m_nview == null || !_character.m_nview.IsValid() || !_character.m_nview.IsOwner())
		{
			EpicLoot.Log("[NineSteps] Doom dropped: the creature died early or changed owner");
			Object.Destroy(this);
			return;
		}
		_stepsLeft--;
		NineSteps.PlayFx("vfx_poisonarrow_hit", _character);
		if (_stepsLeft > 0)
		{
			NineSteps.ShowText(_character, DamageText.TextType.Normal, _stepsLeft.ToString());
			ApplySlow();
		}
		else
		{
			Kill();
			Object.Destroy(this);
		}
	}

	private void ApplySlow()
	{
		float num = Slow.ClampMultiplier(NineSteps.SlowMultiplier);
		if (num < 1f && !_character.IsBoss())
		{
			_character.m_nview.InvokeRPC(0L, "epic loot slow", num);
		}
	}

	private void Kill()
	{
		HitData hitData = new HitData
		{
			m_point = _character.GetCenterPoint(),
			m_hitType = HitData.HitType.Poisoned
		};
		hitData.m_damage.m_damage = _character.GetMaxHealth() * 100f;
		GameObject gameObject = ZNetScene.instance?.FindInstance(_attacker);
		bool flag = false;
		if (gameObject != null && gameObject.TryGetComponent<Character>(out var component))
		{
			hitData.SetAttacker(component);
			flag = true;
		}
		_character.ApplyDamage(hitData, showDamageText: false, triggerEffects: false);
		EpicLoot.Log($"[NineSteps] {Utils.GetPrefabName(_character.gameObject)} took its last step: health now {_character.GetHealth():0.#}, " + (flag ? ("kill credited to " + gameObject.name) : "attacker not found, kill uncredited"));
	}
}
