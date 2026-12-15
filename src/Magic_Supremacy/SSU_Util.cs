using System;
using System.Reflection;
using UnityEngine;
internal static class SSU_Util
{
	private static readonly BindingFlags InstAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
	private static readonly MethodInfo MI_UpdateWeaponLoading = typeof(Player).GetMethod("UpdateWeaponLoading", InstAll, null, new Type[2]
	{
		typeof(ItemDrop.ItemData),
		typeof(float)
	}, null);
	private static readonly MethodInfo MI_UpdateAttackBowDraw = typeof(Player).GetMethod("UpdateAttackBowDraw", InstAll, null, new Type[2]
	{
		typeof(ItemDrop.ItemData),
		typeof(float)
	}, null);
	private static readonly MethodInfo MI_InPlaceMode = typeof(Player).GetMethod("InPlaceMode", InstAll, null, Type.EmptyTypes, null);
	public static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return null;
		}
		if (item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name;
		}
		try
		{
			ObjectDB instance = ObjectDB.instance;
			if (instance != null)
			{
				foreach (GameObject item2 in instance.m_items)
				{
					if ((bool)item2 && item2.GetComponent<ItemDrop>()?.m_itemData?.m_shared == item.m_shared)
					{
						return item2.name;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static FieldInfo FindField(Type t, string name)
	{
		while (t != null)
		{
			FieldInfo field = t.GetField(name, InstAll);
			if (field != null)
			{
				return field;
			}
			t = t.BaseType;
		}
		return null;
	}

	public static T GetField<T>(object obj, string name)
	{
		if (obj == null)
		{
			return default;
		}
		FieldInfo fieldInfo = FindField(obj.GetType(), name);
		if (fieldInfo == null)
		{
			return default;
		}
		object value = fieldInfo.GetValue(obj);
		if (value is T)
		{
			return (T)value;
		}
		try
		{
			return (T)Convert.ChangeType(value, typeof(T));
		}
		catch
		{
			return default;
		}
	}

	public static void SetField(object obj, string name, object value)
	{
		if (obj != null)
		{
			FieldInfo fieldInfo = FindField(obj.GetType(), name);
			if (!(fieldInfo == null))
			{
				fieldInfo.SetValue(obj, value);
			}
		}
	}

	private static bool CallBoolNoArgs(object obj, MethodInfo mi)
	{
		if (obj == null || mi == null)
		{
			return false;
		}
		try
		{
			object obj2 = mi.Invoke(obj, Array.Empty<object>());
			bool flag = default;
			int num;
			if (obj2 is bool)
			{
				flag = (bool)obj2;
				num = 1;
			}
			else
			{
				num = 0;
			}
			return (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		}
		catch
		{
			return false;
		}
	}

	public static bool InPlaceMode(Player p)
	{
		return CallBoolNoArgs(p, MI_InPlaceMode);
	}

	public static void CallUpdateWeaponLoading(Player p, ItemDrop.ItemData weapon, float dt)
	{
		if (p == null || MI_UpdateWeaponLoading == null)
		{
			return;
		}
		try
		{
			MI_UpdateWeaponLoading.Invoke(p, new object[2] { weapon, dt });
		}
		catch
		{
		}
	}

	public static void CallUpdateAttackBowDraw(Player p, ItemDrop.ItemData weapon, float dt)
	{
		if (p == null || MI_UpdateAttackBowDraw == null)
		{
			return;
		}
		try
		{
			MI_UpdateAttackBowDraw.Invoke(p, new object[2] { weapon, dt });
		}
		catch
		{
		}
	}

	public static void HandleLoopingAbort(Player p)
	{
		object field = GetField<object>(p, "m_currentAttack");
		if (field == null || !GetField<bool>(field, "m_loopingAttack"))
		{
			return;
		}
		bool field2 = GetField<bool>(p, "m_currentAttackIsSecondary");
		bool field3 = GetField<bool>(p, "m_attackHold");
		bool field4 = GetField<bool>(p, "m_secondaryAttackHold");
		if (field2 ? field4 : field3)
		{
			return;
		}
		MethodInfo method = field.GetType().GetMethod("Abort", InstAll, null, Type.EmptyTypes, null);
		if (method == null)
		{
			return;
		}
		try
		{
			method.Invoke(field, Array.Empty<object>());
		}
		catch
		{
		}
	}

	public static void HandleSlingshotAttackInput(Player p, float dt)
	{
		if (p == null)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = p.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared == null || currentWeapon.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow || !currentWeapon.m_shared.m_attack.m_bowDraw || !SSU_Whitelist.Match(GetPrefabName(currentWeapon)) || InPlaceMode(p))
		{
			return;
		}
		CallUpdateWeaponLoading(p, currentWeapon, dt);
		bool field = GetField<bool>(p, "m_secondaryAttackHold");
		bool field2 = GetField<bool>(p, "m_attackHold");
		bool flag = currentWeapon.m_shared.m_secondaryAttack != null;
		bool flag2;
		if (SSU_State.IsSecondaryDrawActive(p))
		{
			flag2 = true;
		}
		else
		{
			flag2 = (flag & field) && !field2;
			if (flag2)
			{
				SSU_State.SetSecondaryDrawActive(p, active: true);
			}
		}
		if (flag2)
		{
			ItemDrop.ItemData.SharedData shared = currentWeapon.m_shared;
			Attack attack = shared.m_attack;
			Attack secondaryAttack = shared.m_secondaryAttack;
			if (secondaryAttack == null)
			{
				CallUpdateAttackBowDraw(p, currentWeapon, dt);
			}
			else
			{
				bool field3 = GetField<bool>(p, "m_attackHold");
				try
				{
					shared.m_attack = secondaryAttack;
					SetField(p, "m_attackHold", field);
					CallUpdateAttackBowDraw(p, currentWeapon, dt);
				}
				finally
				{
					shared.m_attack = attack;
					SetField(p, "m_attackHold", field3);
				}
				float field4 = GetField<float>(p, "m_attackDrawTime");
				if (!field && field4 <= 0f)
				{
					SSU_State.SetSecondaryDrawActive(p, active: false);
				}
			}
		}
		else
		{
			CallUpdateAttackBowDraw(p, currentWeapon, dt);
		}
		HandleLoopingAbort(p);
	}
}
