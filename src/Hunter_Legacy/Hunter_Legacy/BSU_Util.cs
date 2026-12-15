using System;
using System.Reflection;
using UnityEngine;

namespace Hunter_Legacy;

internal static class BSU_Util
{
	public static ItemDrop.ItemData GetEquippedBow(Humanoid h)
	{
		ItemDrop.ItemData itemData = h?.GetCurrentWeapon();
		if (itemData?.m_shared == null)
		{
			return null;
		}
		if (itemData.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			return null;
		}
		return itemData;
	}

	public static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return null;
		}
		if (item.m_dropPrefab != null)
		{
			return CleanPrefabName(item.m_dropPrefab.name);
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
						return CleanPrefabName(item2.name);
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string CleanPrefabName(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return prefabName;
		}
		return prefabName.Replace("(Clone)", "").Trim();
	}

	public static bool SecondaryPressedThisFrame()
	{
		try
		{
			if (ZInput.GetButtonDown("SecondaryAttack"))
			{
				return true;
			}
		}
		catch
		{
		}
		try
		{
			if (ZInput.GetButtonDown("Attack2"))
			{
				return true;
			}
		}
		catch
		{
		}
		try
		{
			if (ZInput.GetButtonDown("SecAttack"))
			{
				return true;
			}
		}
		catch
		{
		}
		try
		{
			if (Input.GetKeyDown(KeyCode.Mouse2))
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool CallBoolNoArgs(object obj, string methodName)
	{
		if (obj == null)
		{
			return false;
		}
		Type type = obj.GetType();
		while (type != null)
		{
			MethodInfo method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			if (method != null && method.ReturnType == typeof(bool))
			{
				try
				{
					return (bool)method.Invoke(obj, Array.Empty<object>());
				}
				catch
				{
					return false;
				}
			}
			type = type.BaseType;
		}
		return false;
	}

	public static bool IsInAttackStrict(Humanoid h)
	{
		if (CallBoolNoArgs(h, "InAttack"))
		{
			return true;
		}
		if (CallBoolNoArgs(h, "IsAttacking"))
		{
			return true;
		}
		return false;
	}

	public static void ResetBowDrawState(Humanoid h, ItemDrop.ItemData bow)
	{
		if (h == null)
		{
			return;
		}
		try
		{
			SetField(h, "m_attackDrawTime", 0f);
			string text = bow?.m_shared?.m_attack?.m_drawAnimationState;
			if (!string.IsNullOrEmpty(text))
			{
				ZSyncAnimation zSyncAnimation = FindZAnim(h);
				if (zSyncAnimation != null)
				{
					zSyncAnimation.SetBool(text, value: false);
				}
			}
		}
		catch
		{
		}
	}

	public static float GetAttackCooldown(object attackObj)
	{
		if (attackObj == null)
		{
			return 0.35f;
		}
		try
		{
			FieldInfo field = attackObj.GetType().GetField("m_attackCooldown", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(float))
			{
				float num = (float)field.GetValue(attackObj);
				if (num > 0f)
				{
					return num;
				}
			}
		}
		catch
		{
		}
		return 0.5f;
	}

	public static void ClearStuckCurrentAttackIfSafe(Humanoid h, float lastStartTime, float cooldown)
	{
		if (IsInAttackStrict(h) || Time.time < lastStartTime + Mathf.Max(0.1f, cooldown) + 0.035f)
		{
			return;
		}
		try
		{
			if (GetField(h, "m_currentAttack") is Attack)
			{
				SetField(h, "m_currentAttack", null);
			}
		}
		catch
		{
		}
	}

	private static FieldInfo FindField(Type type, string name)
	{
		while (type != null)
		{
			FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field;
			}
			type = type.BaseType;
		}
		return null;
	}

	private static object GetField(object obj, string name)
	{
		if (obj == null)
		{
			return null;
		}
		return FindField(obj.GetType(), name)?.GetValue(obj);
	}

	private static void SetField(object obj, string name, object value)
	{
		if (obj != null)
		{
			FieldInfo fieldInfo = FindField(obj.GetType(), name);
			if (fieldInfo != null)
			{
				fieldInfo.SetValue(obj, value);
			}
		}
	}

	private static Rigidbody FindBody(Humanoid h)
	{
		Rigidbody rigidbody = GetField(h, "m_body") as Rigidbody;
		if (rigidbody != null)
		{
			return rigidbody;
		}
		try
		{
			return h.GetComponent<Rigidbody>();
		}
		catch
		{
			return null;
		}
	}

	private static ZSyncAnimation FindZAnim(Humanoid h)
	{
		ZSyncAnimation zSyncAnimation = GetField(h, "m_zanim") as ZSyncAnimation;
		if (zSyncAnimation != null)
		{
			return zSyncAnimation;
		}
		try
		{
			return h.GetComponent<ZSyncAnimation>();
		}
		catch
		{
			return null;
		}
	}

	private static CharacterAnimEvent FindAnimEvent(Humanoid h)
	{
		CharacterAnimEvent characterAnimEvent = GetField(h, "m_animEvent") as CharacterAnimEvent;
		if (characterAnimEvent != null)
		{
			return characterAnimEvent;
		}
		try
		{
			return h.GetComponentInChildren<CharacterAnimEvent>();
		}
		catch
		{
			return null;
		}
	}

	private static VisEquipment FindVisEquipment(Humanoid h)
	{
		VisEquipment visEquipment = GetField(h, "m_visEquipment") as VisEquipment;
		if (visEquipment != null)
		{
			return visEquipment;
		}
		try
		{
			return h.GetComponent<VisEquipment>();
		}
		catch
		{
			return null;
		}
	}

	public static bool TryStartSecondary(Humanoid h, ItemDrop.ItemData item)
	{
		if (h == null || item?.m_shared == null)
		{
			return false;
		}
		Attack secondaryAttack = item.m_shared.m_secondaryAttack;
		if (secondaryAttack == null)
		{
			return false;
		}
		Rigidbody rigidbody = FindBody(h);
		ZSyncAnimation zSyncAnimation = FindZAnim(h);
		CharacterAnimEvent characterAnimEvent = FindAnimEvent(h);
		VisEquipment visEquipment = FindVisEquipment(h);
		if (rigidbody == null)
		{
			BSU_Log.Err("Secondary start failed: Rigidbody not found.");
			return false;
		}
		if (zSyncAnimation == null)
		{
			BSU_Log.Err("Secondary start failed: ZSyncAnimation not found.");
			return false;
		}
		if (characterAnimEvent == null)
		{
			BSU_Log.Err("Secondary start failed: CharacterAnimEvent not found.");
			return false;
		}
		if (visEquipment == null)
		{
			BSU_Log.Err("Secondary start failed: VisEquipment not found.");
			return false;
		}
		Attack previousAttack = GetField(h, "m_previousAttack") as Attack;
		if (GetField(h, "m_currentAttack") is Attack attack)
		{
			try
			{
				attack.Stop();
			}
			catch
			{
			}
			previousAttack = attack;
			SetField(h, "m_previousAttack", attack);
			SetField(h, "m_currentAttack", null);
		}
		Attack attack2 = secondaryAttack.Clone();
		if (attack2 == null)
		{
			BSU_Log.Err("Secondary start failed: Attack.Clone() returned null.");
			return false;
		}
		float timeSinceLastAttack = h.GetTimeSinceLastAttack();
		float attackDrawPercentage = h.GetAttackDrawPercentage();
		bool flag;
		try
		{
			flag = attack2.Start(h, rigidbody, zSyncAnimation, characterAnimEvent, visEquipment, item, previousAttack, timeSinceLastAttack, attackDrawPercentage);
		}
		catch (Exception ex)
		{
			BSU_Log.Err("Secondary Attack.Start exception: " + ex.GetType().Name + ": " + ex.Message);
			return false;
		}
		if (!flag)
		{
			return false;
		}
		ResetBowDrawState(h, item);
		SetField(h, "m_currentAttack", attack2);
		SetField(h, "m_currentAttackIsSecondary", true);
		return true;
	}
}
