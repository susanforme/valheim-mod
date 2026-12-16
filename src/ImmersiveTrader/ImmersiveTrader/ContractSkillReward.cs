using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class ContractSkillReward
{
	public static bool TryGrant(Player player, Skills.SkillType type, int levels, out float before, out float after)
	{
		before = (after = 0f);
		try
		{
			object obj = AccessTools.Method(typeof(Player), "GetSkills")?.Invoke(player, null) ?? AccessTools.Field(typeof(Player), "m_skills")?.GetValue(player);
			MethodInfo methodInfo = AccessTools.Method(typeof(Skills), "GetSkill", new Type[1] { typeof(Skills.SkillType) });
			object obj2 = ((obj == null) ? null : methodInfo?.Invoke(obj, new object[1] { type }));
			if (obj2 == null)
			{
				throw new InvalidOperationException($"Skill {type} is unavailable.");
			}
			FieldInfo fieldInfo = AccessTools.Field(obj2.GetType(), "m_level");
			FieldInfo fieldInfo2 = AccessTools.Field(obj2.GetType(), "m_accumulator");
			MethodInfo methodInfo2 = AccessTools.Method(obj2.GetType(), "GetNextLevelRequirement");
			if (fieldInfo == null || fieldInfo2 == null || methodInfo2 == null)
			{
				throw new InvalidOperationException("Valheim skill fields are unavailable.");
			}
			before = Convert.ToSingle(fieldInfo.GetValue(obj2));
			after = Mathf.Min(100f, before + (float)levels);
			if (after <= before)
			{
				return false;
			}
			float num = Convert.ToSingle(methodInfo2.Invoke(obj2, null));
			float num2 = Convert.ToSingle(fieldInfo2.GetValue(obj2));
			float num3 = ((num > 0f) ? Mathf.Clamp01(num2 / num) : 0f);
			try
			{
				fieldInfo.SetValue(obj2, after);
				float num4 = ((after < 100f) ? Convert.ToSingle(methodInfo2.Invoke(obj2, null)) : 0f);
				fieldInfo2.SetValue(obj2, (after < 100f) ? (num3 * num4) : 0f);
			}
			catch
			{
				fieldInfo.SetValue(obj2, before);
				fieldInfo2.SetValue(obj2, num2);
				throw;
			}
			return true;
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Contract skill reward failed for {type}: {arg}");
			return false;
		}
	}

	public static TraderOfferDefinition? PickMaxedGift(Player player, string traderId, out GameObject? prefab)
	{
		prefab = null;
		(TraderOfferDefinition, GameObject)[] array = (from x in TraderShop.GetAvailableOffers(player, traderId)
			select (offer: x, prefab: ObjectDB.instance?.GetItemPrefab(x.ItemPrefab)) into x
			where x.prefab != null && player.GetInventory().CanAddItem(x.prefab, x.offer.Stack)
			select x).ToArray();
		if (array.Length == 0)
		{
			return null;
		}
		(TraderOfferDefinition, GameObject) tuple = array[UnityEngine.Random.Range(0, array.Length)];
		prefab = tuple.Item2;
		return tuple.Item1;
	}

	public static string GiveMaxedGift(Player player, TraderOfferDefinition offer, GameObject prefab)
	{
		player.GetInventory().AddItem(prefab, offer.Stack);
		if (offer.Stack <= 1)
		{
			return offer.Label;
		}
		return $"{offer.Stack}x {offer.Label}";
	}
}
