using System;
using System.Collections.Generic;
using System.Globalization;
using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestMerchants
{
	internal const string Quest = "hrothgar_05_a_thief_dresses_warm";

	internal const int ReadStep = 0;

	internal const int SailStep = 1;

	internal const int FindStep = 2;

	private const float Arrive = 150f;

	private const float Ask = 300f;

	private const float Circle = 150f;

	private const float Field = 220f;

	private const int Tier = 4;

	private const int Crates = 4;

	private static Minimap.PinData pin;

	private static Minimap pinOwner;

	private static float nextAsk;

	private static float nextThings;

	private static float nextPlace;

	private static float empty;

	private static string asked;

	private static GameObject banner;

	internal static void Tick(Player player)
	{
		QuestDef questDef = QuestCatalog.Get("hrothgar_05_a_thief_dresses_warm");
		if (player == null || questDef == null || QuestProgress.GetState(questDef) != QuestState.Active)
		{
			if (player != null && asked != null)
			{
				SeaEventNet.ContractEnd(asked);
			}
			asked = null;
			Unpin();
			Clear();
			if (player != null && questDef != null && QuestProgress.GetState(questDef) == QuestState.Done)
			{
				QuestHideout.DropAll(player, "IT_CultistRoutes");
			}
			return;
		}
		if (QuestProgress.Var(questDef, "v3") != "1")
		{
			int num = QuestProgress.Step(questDef);
			QuestProgress.SetStep(questDef, 0);
			QuestProgress.SetVar(questDef, "v3", "1");
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("IT_CultistRoutes") : null);
			if (gameObject != null && QuestObjectives.ItemCount("IT_CultistRoutes") == 0)
			{
				player.GetInventory().AddItem(gameObject, 1);
			}
			if (num > 0)
			{
				ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_05_a_thief_dresses_warm: the run of the old quest begins again with the second map.");
			}
		}
		int num2 = QuestProgress.Step(questDef);
		if (num2 == 0)
		{
			Unpin();
			Clear();
			return;
		}
		Vector2? vector = QuestProgress.Vec(questDef, "wrecks");
		if (!vector.HasValue)
		{
			if (Time.time < nextPlace)
			{
				return;
			}
			nextPlace = Time.time + 10f;
			if (!ItBridge.TryTraderPosition("hrothgar", out var position))
			{
				position = player.transform.position;
			}
			if (!QuestHideout.Place(position, "hrothgar_05_a_thief_dresses_warm", out var at))
			{
				ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_05_a_thief_dresses_warm: no open sea found for the wrecks yet.");
				return;
			}
			QuestProgress.SetVec(questDef, "wrecks", new Vector2(at.x, at.z));
			vector = QuestProgress.Vec(questDef, "wrecks");
			ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_05_a_thief_dresses_warm: the meeting place is marked at " + at.x.ToString("F0") + ", " + at.z.ToString("F0") + ", " + Flat(at, position).ToString("F0") + " m from Hrothgar's camp.");
		}
		Vector3 vector2 = new Vector3(vector.Value.x, SeaWater.Level, vector.Value.y);
		float num3 = ((player.transform.position.y > 3000f) ? float.MaxValue : Flat(vector2, player.transform.position));
		if (num2 <= 2)
		{
			QuestHideout.Pin(vector2, 150f, ref pin, ref pinOwner);
		}
		else
		{
			Unpin();
		}
		if (num2 <= 2 && num3 <= 300f)
		{
			AskForField(player, questDef, vector2);
		}
		if (num2 == 1 && num3 <= 150f)
		{
			QuestObjectives.Done(questDef);
		}
		else if (num2 == 2)
		{
			Lay(player, questDef, vector2, num3);
		}
		else
		{
			Clear();
		}
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	internal static bool Way(int step, out Vector3 at, out float edge)
	{
		at = Vector3.zero;
		edge = 0f;
		QuestDef questDef = QuestCatalog.Get("hrothgar_05_a_thief_dresses_warm");
		if (questDef == null || step < 1 || step > 2)
		{
			return false;
		}
		Vector2? vector = QuestProgress.Vec(questDef, "wrecks");
		if (!vector.HasValue)
		{
			return false;
		}
		at = new Vector3(vector.Value.x, SeaWater.Level, vector.Value.y);
		edge = 150f;
		return true;
	}

	private static string Key(Player player)
	{
		return "itq:" + player.GetPlayerID().ToString(CultureInfo.InvariantCulture) + ":hrothgar5";
	}

	private static void AskForField(Player player, QuestDef q, Vector3 target)
	{
		if (!(Time.time < nextAsk))
		{
			nextAsk = Time.time + 5f;
			asked = Key(player);
			bool storms = SeaSettings.Storms;
			SeaEventNet.Contract(new SeaContractWish
			{
				Key = asked,
				Owner = player.GetPlayerID(),
				Target = target,
				From = player.transform.position,
				Kind = SeaKind.Wrecks,
				Tier = 4,
				Storm = storms,
				Discharges = false,
				Fog = false,
				Drowned = storms,
				Fader = (storms && UnityEngine.Random.value < 0.5f),
				Barrel = false,
				Ships = new int[0],
				AsDrawn = true,
				Wave = (QuestProgress.Var(q, "wave") != "1"),
				Crates = ((QuestProgress.Var(q, "crates") != "1") ? 4 : 0)
			});
		}
	}

	internal static bool Heard(string key)
	{
		if (key == null || !key.EndsWith("#wave", StringComparison.Ordinal))
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		QuestDef questDef = QuestCatalog.Get("hrothgar_05_a_thief_dresses_warm");
		if (localPlayer != null && questDef != null && QuestProgress.GetState(questDef) == QuestState.Active && key == Key(localPlayer) + "#wave")
		{
			QuestProgress.SetVar(questDef, "wave", "1");
			ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_05_a_thief_dresses_warm: the monsters of the wreckfield have come.");
		}
		return true;
	}

	private static void Lay(Player player, QuestDef q, Vector3 target, float far)
	{
		if (Time.time < nextThings)
		{
			return;
		}
		nextThings = Time.time + 1f;
		if (far > 300f)
		{
			Clear();
			return;
		}
		List<WreckBob> list = Wrecks(target);
		if (far <= 150f && list.Count > 0 && QuestProgress.Var(q, "crates") != "1")
		{
			QuestProgress.SetVar(q, "crates", "1");
		}
		if (banner != null || QuestObjectives.ItemCount("IT_MerchantBanner") > 0 || QuestHideout.Lying(player).Contains("IT_MerchantBanner"))
		{
			return;
		}
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("IT_MerchantBanner") : null);
		if (gameObject == null)
		{
			return;
		}
		Vector3 here = player.transform.position;
		WreckBob wreckBob = null;
		Vector2? vector = QuestProgress.Vec(q, "bannerwreck");
		if (vector.HasValue)
		{
			Vector3 vector2 = new Vector3(vector.Value.x, SeaWater.Level, vector.Value.y);
			if (!ZNetScene.InActiveArea(vector2, here))
			{
				empty = 0f;
				return;
			}
			foreach (WreckBob item in list)
			{
				if (Flat(item.transform.position, vector2) <= 2f)
				{
					wreckBob = item;
				}
			}
			if (wreckBob == null)
			{
				if (empty <= 0f)
				{
					empty = Time.time;
				}
				if (Time.time - empty >= 15f)
				{
					QuestProgress.SetVar(q, "bannerwreck", null);
					empty = 0f;
				}
				return;
			}
		}
		else
		{
			List<WreckBob> list2 = list.FindAll((WreckBob w) => ZNetScene.InActiveArea(w.transform.position, here));
			if (list2.Count > 0)
			{
				wreckBob = list2[UnityEngine.Random.Range(0, list2.Count)];
				QuestProgress.SetVec(q, "bannerwreck", new Vector2(wreckBob.transform.position.x, wreckBob.transform.position.z));
			}
			else
			{
				if (list.Count > 0 || !ZNetScene.InActiveArea(target, here))
				{
					empty = 0f;
					return;
				}
				if (empty <= 0f)
				{
					empty = Time.time;
				}
				if (Time.time - empty < 15f)
				{
					return;
				}
			}
		}
		empty = 0f;
		Vector3 at = ((wreckBob != null) ? Stand(wreckBob) : target);
		banner = QuestHideout.Dropped(player, gameObject, at, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
		if (!(banner == null))
		{
			banner.AddComponent<QuestBannerAfloat>().Set(wreckBob);
			ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_05_a_thief_dresses_warm: the banner stands at " + at.x.ToString("F0") + ", " + at.z.ToString("F0") + ((list.Count > 0) ? (" in a wreck (" + list.Count + " in the field).") : " (no wreck found)."));
		}
	}

	private static Vector3 Stand(WreckBob wreck)
	{
		Bounds bounds = new Bounds(wreck.transform.position, Vector3.zero);
		Renderer[] componentsInChildren = wreck.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer is ParticleSystemRenderer) && !(renderer is LineRenderer) && !(renderer is TrailRenderer))
			{
				bounds.Encapsulate(renderer.bounds);
			}
		}
		Vector3 vector = new Vector3(bounds.center.x, SeaWater.Level, bounds.center.z);
		float num = QuestBannerAfloat.Water(vector);
		int mask = LayerMask.GetMask("Default", "static_solid", "piece", "Default_small");
		Vector3? vector2 = null;
		for (int j = 0; j <= 4; j++)
		{
			for (int k = 0; k < ((j == 0) ? 1 : 8); k++)
			{
				float f = (float)k * MathF.PI / 4f;
				Vector3 vector3 = vector + new Vector3(Mathf.Cos(f) * (float)j, 0f, Mathf.Sin(f) * (float)j);
				float num2 = float.MinValue;
				RaycastHit[] array = Physics.RaycastAll(new Vector3(vector3.x, bounds.max.y + 1f, vector3.z), Vector3.down, bounds.size.y + 8f, mask, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < array.Length; i++)
				{
					RaycastHit raycastHit = array[i];
					if (raycastHit.collider.transform.IsChildOf(wreck.transform) && raycastHit.point.y > num2)
					{
						num2 = raycastHit.point.y;
					}
				}
				if (num2 >= num - 0.3f && num2 <= num + 1f)
				{
					return new Vector3(vector3.x, Mathf.Max(num2, num), vector3.z);
				}
				if (!vector2.HasValue && num2 < num - 0.3f)
				{
					vector2 = new Vector3(vector3.x, num, vector3.z);
				}
			}
		}
		if (vector2.HasValue)
		{
			return vector2.Value;
		}
		return vector + new Vector3(Mathf.Min(bounds.extents.x, bounds.extents.z) + 1f, 0f, 0f);
	}

	private static List<WreckBob> Wrecks(Vector3 target)
	{
		List<WreckBob> list = new List<WreckBob>();
		foreach (WreckBob item in Alive<WreckBob>.All())
		{
			ZNetView component = item.GetComponent<ZNetView>();
			if (component != null && component.IsValid() && component.GetZDO().GetInt(SeaKeys.Event) != 0 && Flat(item.transform.position, target) <= 220f)
			{
				list.Add(item);
			}
		}
		return list;
	}

	private static void Unpin()
	{
		QuestHideout.Unpin(ref pin, ref pinOwner);
	}

	private static void Clear()
	{
		if (banner != null)
		{
			QuestHideout.Remove(banner);
		}
		banner = null;
	}
}
