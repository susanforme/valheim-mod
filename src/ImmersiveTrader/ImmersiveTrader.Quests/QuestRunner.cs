using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ImmersiveTrader.Quests;

internal sealed class QuestRunner : MonoBehaviour
{
	private const float CloseDistance = 8f;

	private float nextTick;

	private LineRenderer ring;

	private QuestDef ringQuest;

	private int ringStep = -1;

	private float ringBuilt;

	private bool resumed;

	private void LateUpdate()
	{
		TraderDock.Late();
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		QuestKey.Watch();
		bool flag = QuestReader.IsOpen && Input.GetKeyDown(KeyCode.Escape);
		if (QuestReader.IsOpen && (flag || !localPlayer || localPlayer.IsDead()))
		{
			QuestReader.Hide();
		}
		if (QuestWindow.IsOpen && !flag && (!localPlayer || localPlayer.IsDead() || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab) || ((bool)QuestWindow.Anchor && (QuestWindow.Anchor.position - localPlayer.transform.position).sqrMagnitude > 64f)))
		{
			QuestWindow.Close();
		}
		QuestWindow.Tick();
		TraderDock.Tick();
		QuestLogButton.Ensure();
		QuestLogKeyTick(localPlayer);
		SenealTabs.Ensure();
		if (!(Time.time < nextTick))
		{
			nextTick = Time.time + 0.25f;
			Tick(localPlayer);
		}
	}

	private static bool Typing()
	{
		if ((bool)Chat.instance && Chat.instance.HasFocus())
		{
			return true;
		}
		if (Console.IsVisible() || TextInput.IsVisible() || Menu.IsVisible())
		{
			return true;
		}
		EventSystem current = EventSystem.current;
		GameObject gameObject = (current ? current.currentSelectedGameObject : null);
		if ((bool)gameObject)
		{
			Component[] components = gameObject.GetComponents<Component>();
			foreach (Component component in components)
			{
				if ((bool)component && component.GetType().Name.EndsWith("InputField"))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void QuestLogKeyTick(Player player)
	{
		ConfigEntry<KeyCode> questLogKey = Plugin.Instance.QuestLogKey;
		if (questLogKey == null || questLogKey.Value == KeyCode.None || !player || player.IsDead() || GUIManager.IsHeadless() || !Input.GetKeyDown(questLogKey.Value) || Typing())
		{
			return;
		}
		if (QuestWindow.IsOpen)
		{
			QuestWindow.Close();
			return;
		}
		if ((bool)InventoryGui.instance && InventoryGui.IsVisible())
		{
			InventoryGui.instance.Hide();
		}
		QuestWindow.OpenLog();
	}

	private void Tick(Player player)
	{
		if (!player)
		{
			resumed = false;
		}
		if ((bool)player)
		{
			QuestProgress.MigrateLegacy();
			QuestProgress.MoveSteps();
		}
		if ((bool)player && !resumed)
		{
			resumed = true;
			QuestFind.Resume();
		}
		if ((bool)player)
		{
			QuestFind.Retry();
		}
		if ((bool)player)
		{
			QuestBossTrophies.Mark(player);
		}
		if ((bool)player && !GUIManager.IsHeadless())
		{
			QuestSites.Maintain(player);
			QuestItemPurge.Tick(player);
		}
		if (!player || GUIManager.IsHeadless())
		{
			QuestHud.Hide();
			SetRing(null, -1);
			QuestMap.Set(null, 0f);
			QuestCompass.Point(null, 0f);
			QuestGroundRing.Focus(null, 0f);
			SeaContracts.Tick(null);
			QuestHideout.Tick(null);
			QuestMerchants.Tick(null);
			return;
		}
		try
		{
			SeaContracts.Tick(player);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Sea contracts: " + ex);
		}
		try
		{
			QuestHideout.Tick(player);
		}
		catch (Exception ex2)
		{
			Plugin.Instance.LoggerGarden("Pirate hideout quest: " + ex2);
		}
		try
		{
			QuestMerchants.Tick(player);
		}
		catch (Exception ex3)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Merchant wrecks quest: " + ex3);
		}
		try
		{
			CooldownResets.Tick(player);
		}
		catch (Exception ex4)
		{
			Plugin.Instance.LoggerGarden("Cooldown resets: " + ex4);
		}
		bool flag = false;
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) != QuestState.Active)
			{
				continue;
			}
			int num = QuestProgress.Step(item);
			if (num >= 0 && num < item.Objectives.Count)
			{
				QuestObjectives.Tick(player, item, num);
				if (QuestProgress.Step(item) != num || QuestProgress.GetState(item) != QuestState.Active)
				{
					flag = true;
				}
			}
		}
		if (flag)
		{
			QuestUiSound();
		}
		List<QuestDef> list = (from t in QuestProgress.TrackedList()
			where QuestProgress.Step(t) < t.Objectives.Count
			select t).ToList();
		bool flag2 = !GUIManager.CustomGUIFront || InventoryGui.IsVisible() || Menu.IsVisible() || StoreGui.IsVisible() || TextInput.IsVisible() || QuestWindow.IsOpen || ((bool)Minimap.instance && Minimap.IsOpen());
		if (list.Count == 0)
		{
			SetRing(null, -1);
			QuestMap.Set(null, 0f);
			QuestCompass.Point(null, 0f);
			QuestGroundRing.Focus(null, 0f);
			if (!QuestHud.Anything(player))
			{
				QuestHud.Hide();
			}
			else
			{
				QuestHud.Show(list, player.transform.position);
			}
			return;
		}
		QuestDef questDef = list[list.Count - 1];
		int num2 = QuestProgress.Step(questDef);
		ObjectiveDef objectiveDef = questDef.Objectives[num2];
		float num3 = QuestObjectives.CircleRadius(questDef, num2);
		Vector3? vector = ((QuestObjectives.HasCircle(objectiveDef) && (!player.InInterior() || QuestObjectives.InTargetDungeon(player, questDef))) ? QuestProgress.CircleCenter(questDef, num2) : ((Vector3?)null));
		QuestMap.Set(vector, vector.HasValue ? QuestMap.Widen(num3, vector.Value, player.transform.position) : num3);
		bool flag3 = vector.HasValue && !player.InInterior();
		bool flag4 = flag3 && QuestObjectives.Flat(vector.Value, player.transform.position) > num3;
		Vector3? vector2 = ((!vector.HasValue && QuestObjectives.Guided(objectiveDef) && !player.InInterior()) ? QuestProgress.Zone(questDef, num2) : ((Vector3?)null));
		Vector3? vector3 = ((!vector.HasValue && objectiveDef.Kind == ObjectiveKind.PlaceAtRoots && !player.InInterior()) ? QuestProgress.Zone(questDef, num2) : ((Vector3?)null));
		if (QuestHideout.Way(questDef, num2, out var at, out var edge))
		{
			QuestCompass.Point((!flag2 && !player.InInterior() && QuestObjectives.Flat(at, player.transform.position) > edge) ? new Vector3?(at) : ((Vector3?)null), edge);
		}
		else if (vector2.HasValue)
		{
			QuestCompass.Point((!flag2 && !QuestObjectives.InDomeAt(vector2.Value, player.transform.position)) ? vector2 : ((Vector3?)null), 0f);
		}
		else if (vector3.HasValue)
		{
			QuestCompass.Point((!flag2 && QuestObjectives.Flat(vector3.Value, player.transform.position) > objectiveDef.Radius) ? vector3 : ((Vector3?)null), objectiveDef.Radius);
		}
		else
		{
			QuestCompass.Point((flag4 && !flag2) ? vector : ((Vector3?)null), num3);
		}
		if (questDef.Id == "rudy_03_bait" && objectiveDef.Kind == ObjectiveKind.PlaceBait && !player.InInterior())
		{
			QuestGroundRing.Focus(QuestProgress.CircleCenter(questDef, 0), QuestObjectives.CircleRadius(questDef, 0));
		}
		else
		{
			QuestGroundRing.Focus((flag3 && QuestObjectives.Ringed(questDef, num2)) ? vector : ((Vector3?)null), num3);
		}
		QuestHud.Show(list, player.transform.position);
		SetRing(questDef, num2);
	}

	internal static void QuestUiSound()
	{
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab("sfx_gui_mouse_over") : null);
		if ((bool)gameObject && (bool)Utils.GetMainCamera())
		{
			UnityEngine.Object.Instantiate(gameObject, Utils.GetMainCamera().transform.position, Quaternion.identity);
		}
	}

	private void SetRing(QuestDef q, int step)
	{
		Vector3? vector = ((q == null || q.Objectives[step].Kind != ObjectiveKind.GoToZone) ? ((Vector3?)null) : QuestProgress.Zone(q, step));
		if (!vector.HasValue)
		{
			if ((bool)ring)
			{
				ring.gameObject.SetActive(value: false);
			}
			ringQuest = null;
			return;
		}
		if (!ring)
		{
			Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Hidden/Internal-Colored");
			if (shader == null)
			{
				return;
			}
			GameObject gameObject = new GameObject("IT_QuestRing");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			ring = gameObject.AddComponent<LineRenderer>();
			ring.loop = true;
			ring.useWorldSpace = true;
			ring.positionCount = 64;
			ring.widthMultiplier = 0.5f;
			ring.material = new Material(shader);
			LineRenderer lineRenderer = ring;
			Color startColor = (ring.endColor = new Color(1f, 0.82f, 0.25f, 0.9f));
			lineRenderer.startColor = startColor;
		}
		ring.gameObject.SetActive(value: true);
		if (ringQuest != q || ringStep != step || !(Time.time - ringBuilt < 2f))
		{
			ringQuest = q;
			ringStep = step;
			ringBuilt = Time.time;
			float radius = q.Objectives[step].Radius;
			for (int i = 0; i < 64; i++)
			{
				float f = (float)i * MathF.PI * 2f / 64f;
				Vector3 vector2 = vector.Value + new Vector3(Mathf.Cos(f) * radius, 0f, Mathf.Sin(f) * radius);
				vector2.y = (ZoneSystem.instance ? ZoneSystem.instance.GetGroundHeight(vector2) : vector.Value.y) + 0.6f;
				ring.SetPosition(i, vector2);
			}
		}
	}

	private void OnDestroy()
	{
		if (QuestWindow.IsOpen)
		{
			QuestWindow.Close();
		}
		QuestMap.Remove();
	}
}
