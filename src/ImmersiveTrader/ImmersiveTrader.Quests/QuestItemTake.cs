using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestItemTake : MonoBehaviour
{
	private const float Reach = 3f;

	private const float Facing = 30f;

	private static readonly MethodInfo TakeInput = AccessTools.Method(typeof(Player), "TakeInput");

	internal float Asked = -1f;

	private float pressed = -1f;

	private ItemDrop drop;

	private ZNetView view;

	private void Awake()
	{
		drop = GetComponent<ItemDrop>();
		view = GetComponent<ZNetView>();
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || localPlayer.IsDead() || !drop || drop.m_itemData == null || drop.m_itemData.m_shared == null || !view || !view.IsValid())
		{
			return;
		}
		long num = QuestMarkers.OwnerOf(gameObject);
		if (num != 0L && num != localPlayer.GetPlayerID())
		{
			return;
		}
		ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
		if (shared.m_questItem && localPlayer.HaveUniqueKey(shared.m_name))
		{
			localPlayer.RemoveUniqueKey(shared.m_name);
		}
		if (Utils.DistanceXZ(localPlayer.transform.position, transform.position) > 3f || Mathf.Abs(localPlayer.transform.position.y - transform.position.y) > 4f)
		{
			pressed = -1f;
		}
		else if (pressed < 0f)
		{
			if (Meant(localPlayer))
			{
				pressed = Time.time;
			}
		}
		else if (!(Time.time - pressed < 0.3f))
		{
			bool flag = Asked < pressed - 0.05f;
			pressed = -1f;
			if (flag)
			{
				string prefabName = Utils.GetPrefabName(gameObject);
				Plugin.Instance.LoggerGarden("Quest item '" + prefabName + "': [E] was pressed at it and the game did not pass it on (another mod took the key or the look); the mod picks it up itself.");
				QuestTrouble.KeyTaken(prefabName);
				Asked = Time.time;
				drop.Pickup(localPlayer);
			}
		}
	}

	private bool Meant(Player player)
	{
		if ((!ZInput.GetButtonDown("Use") && !ZInput.GetButtonDown("JoyUse")) || Hud.InRadial() || !QuestKey.Clear)
		{
			return false;
		}
		try
		{
			if (TakeInput != null && !(bool)TakeInput.Invoke(player, null))
			{
				return false;
			}
		}
		catch (Exception)
		{
		}
		GameObject hoverObject = player.GetHoverObject();
		if ((bool)hoverObject)
		{
			if (!(hoverObject == gameObject))
			{
				return hoverObject.transform.IsChildOf(transform);
			}
			return true;
		}
		Camera mainCamera = Utils.GetMainCamera();
		if (!mainCamera)
		{
			return true;
		}
		Vector3 to = transform.position - mainCamera.transform.position;
		if (!(to.sqrMagnitude < 0.01f))
		{
			return Vector3.Angle(mainCamera.transform.forward, to) <= 30f;
		}
		return true;
	}
}
