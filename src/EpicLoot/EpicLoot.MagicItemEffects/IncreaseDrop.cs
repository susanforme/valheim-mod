using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public abstract class IncreaseDrop
{
	public const int PercentEffectVersion = 2;

	private const float BonusEffectCooldown = 0.25f;

	private static float _nextEffectTime;

	private readonly Dictionary<string, int> _pendingTotals = new Dictionary<string, int>();

	private Vector3 _pendingPosition;

	private bool _batching;

	public string MagicEffect { get; set; }

	public string ZDOVar { get; set; }

	public float LegacyValueScale { get; set; }

	public string FillerItem { get; set; }

	public HashSet<string> BetterItems { get; set; }

	public static int VersionFor(string effectType)
	{
		if (!(effectType == MagicEffectType.IncreaseMiningDrop) && !(effectType == MagicEffectType.IncreaseTreeDrop))
		{
			return 1;
		}
		return 2;
	}

	public static bool ConvertLegacyValue(MagicItemEffect effect)
	{
		if (effect == null || effect.Version >= 2)
		{
			return false;
		}
		IncreaseDrop increaseDrop = null;
		if (effect.EffectType == MagicEffectType.IncreaseMiningDrop)
		{
			increaseDrop = IncreaseMiningDrop.Instance;
		}
		else if (effect.EffectType == MagicEffectType.IncreaseTreeDrop)
		{
			increaseDrop = IncreaseTreeDrop.Instance;
		}
		if (increaseDrop == null)
		{
			return false;
		}
		effect.EffectValue *= increaseDrop.LegacyValueScale;
		effect.Version = 2;
		return true;
	}

	public void Publish(Player player, ZDO zdo)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffect);
		if (totalActiveMagicEffectValue != zdo.GetFloat(ZDOVar))
		{
			zdo.Set(ZDOVar, totalActiveMagicEffectValue);
		}
	}

	public float BonusOf(Character character)
	{
		if (character is Player player && ((Character)player).m_nview != null)
		{
			ZDO zDO = ((Character)player).m_nview.GetZDO();
			if (zDO != null)
			{
				return zDO.GetFloat(ZDOVar);
			}
		}
		return 0f;
	}

	public static bool IsCheated(Character character)
	{
		if (character is Player player)
		{
			return player.GetInventory().CheatedDamagingItemEquipped();
		}
		return false;
	}

	public static Vector3 GroundedDropPosition(DropOnDestroyed dropper)
	{
		Vector3 position = dropper.transform.position;
		float groundHeight = ZoneSystem.instance.GetGroundHeight(position);
		if (position.y < groundHeight)
		{
			position.y = groundHeight + 0.1f;
		}
		return position + Vector3.up * dropper.m_spawnYOffset;
	}

	public void BeginBatch(Vector3 feedbackPosition)
	{
		_batching = true;
		_pendingPosition = feedbackPosition;
	}

	public void EndBatch()
	{
		_batching = false;
		ShowPendingBonus();
	}

	public void Grant(Character attacker, DropTable dropTable, Vector3 position, HitData conversionHit = null)
	{
		Grant(BonusOf(attacker), IsCheated(attacker), dropTable, position, conversionHit);
	}

	public void Grant(float percent, bool cheated, DropTable dropTable, Vector3 position, HitData conversionHit = null)
	{
		if (percent <= 0f || dropTable == null || dropTable.IsEmpty())
		{
			return;
		}
		float num = percent / 100f;
		int num2 = Mathf.FloorToInt(num);
		if (Random.value < num - (float)num2)
		{
			num2++;
		}
		if (num2 == 0)
		{
			return;
		}
		bool flag = SkipsFiller(dropTable);
		Dictionary<GameObject, int> dictionary = new Dictionary<GameObject, int>();
		for (int i = 0; i < num2; i++)
		{
			foreach (GameObject drop in dropTable.GetDropList())
			{
				ItemDrop component = drop.GetComponent<ItemDrop>();
				if (!(component == null) && (!flag || !(drop.name == FillerItem)))
				{
					int dropCount = 1;
					GameObject key = ((conversionHit != null) ? Game.instance.CheckDropConversion(conversionHit, component, drop, ref dropCount) : drop);
					dictionary.TryGetValue(key, out var value);
					dictionary[key] = value + dropCount;
				}
			}
		}
		foreach (KeyValuePair<GameObject, int> item in dictionary)
		{
			Spawn(item.Key, item.Value, position, cheated);
			AddToPendingBonus(item.Key, item.Value, position);
		}
		if (!_batching)
		{
			ShowPendingBonus();
		}
	}

	private bool SkipsFiller(DropTable dropTable)
	{
		bool flag = false;
		bool flag2 = false;
		foreach (DropTable.DropData drop in dropTable.m_drops)
		{
			if (!(drop.m_item == null))
			{
				string name = drop.m_item.name;
				if (name == FillerItem)
				{
					flag = true;
				}
				else if (BetterItems == null || BetterItems.Contains(name))
				{
					flag2 = true;
				}
			}
		}
		return flag & flag2;
	}

	private static void Spawn(GameObject prefab, int amount, Vector3 position, bool cheated)
	{
		int b = Mathf.Max(1, prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize);
		while (amount > 0)
		{
			int num = Mathf.Min(amount, b);
			Quaternion rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			ItemDrop component = Object.Instantiate(prefab, position + Random.insideUnitSphere * 0.3f, rotation).GetComponent<ItemDrop>();
			ItemDrop.OnCreateNew(component, cheated);
			component.SetStack(num);
			amount -= num;
		}
	}

	private void AddToPendingBonus(GameObject prefab, int amount, Vector3 position)
	{
		if (!_batching)
		{
			_pendingPosition = position;
		}
		string name = prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
		_pendingTotals.TryGetValue(name, out var value);
		_pendingTotals[name] = value + amount;
	}

	private void ShowPendingBonus()
	{
		if (_pendingTotals.Count == 0)
		{
			return;
		}
		if (DamageText.instance != null)
		{
			foreach (KeyValuePair<string, int> pendingTotal in _pendingTotals)
			{
				DamageText.instance.ShowText(DamageText.TextType.Bonus, _pendingPosition, $"+{pendingTotal.Value} {pendingTotal.Key}");
			}
		}
		PlayBonusEffect(_pendingPosition);
		_pendingTotals.Clear();
	}

	private static void PlayBonusEffect(Vector3 position)
	{
		if (!(Time.time < _nextEffectTime) && !(InventoryGui.instance == null))
		{
			_nextEffectTime = Time.time + 0.25f;
			InventoryGui.instance.m_craftBonusEffect.Create(position, Quaternion.identity);
		}
	}
}
