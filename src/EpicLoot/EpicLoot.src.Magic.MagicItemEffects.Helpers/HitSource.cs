using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class HitSource
{
	internal struct Scope
	{
		public bool Bonus;

		public ItemDrop.ItemData PreviousWeapon;
	}

	public sealed class BonusSource : MonoBehaviour
	{
	}

	private static int _bonusDepth;

	public static bool IsBonusHit => _bonusDepth > 0;

	public static ItemDrop.ItemData FiringWeapon { get; private set; }

	public static void DealBonusDamage(IDestructible target, HitData hit)
	{
		_bonusDepth++;
		try
		{
			target.Damage(hit);
		}
		finally
		{
			_bonusDepth--;
		}
	}

	public static void MarkBonusSource(GameObject source)
	{
		if (source != null && !source.TryGetComponent<BonusSource>(out var _))
		{
			source.AddComponent<BonusSource>();
		}
	}

	internal static Scope Enter(Component source, Character owner, ItemDrop.ItemData weapon)
	{
		Scope result = new Scope
		{
			PreviousWeapon = FiringWeapon
		};
		if (source != null && source.TryGetComponent<BonusSource>(out var _))
		{
			result.Bonus = true;
			_bonusDepth++;
		}
		if (weapon != null && owner != null && owner == Player.m_localPlayer)
		{
			FiringWeapon = weapon;
		}
		return result;
	}

	internal static void Exit(Scope scope)
	{
		if (scope.Bonus)
		{
			_bonusDepth--;
		}
		FiringWeapon = scope.PreviousWeapon;
	}

	internal static void MarkIfBonus(Component instance)
	{
		if (IsBonusHit && instance != null)
		{
			MarkBonusSource(instance.gameObject);
		}
	}
}
