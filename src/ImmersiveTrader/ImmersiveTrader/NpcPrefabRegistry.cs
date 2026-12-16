using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class NpcPrefabRegistry
{
	private static bool _registered;

	private static readonly Dictionary<string, (string Prefab, float Scale)> Looks = new Dictionary<string, (string, float)>
	{
		["midka"] = ("Hildir", 1f),
		["troldad"] = ("Troll", 0.42f),
		["grimvald"] = ("Haldor", 1f),
		["rudy_warg"] = ("Dverger", 1f),
		["mokra_dzika"] = ("BogWitch", 1f),
		["encek"] = ("Draugr", 0.95f),
		["hrothgar"] = ("Fenring", 0.82f),
		["ylva_frost"] = ("DvergerMage", 0.95f),
		["bjarki_goldtooth"] = ("Goblin", 1.05f),
		["ragnar_turnipson"] = ("GoblinBrute", 0.78f),
		["cmok"] = ("DvergerMage", 0.9f),
		["grelka"] = ("Dverger", 0.95f),
		["spalony_zenek"] = ("Haldor", 1f),
		["skjold_cinderborn"] = ("Hildir", 1f)
	};

	public const string PlayerStyleVisualSource = "Player";

	public static void Register()
	{
		if (_registered)
		{
			return;
		}
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (trader.IsLegendary)
			{
				continue;
			}
			(string, float) tuple = (Looks.TryGetValue(trader.Id, out (string, float) value) ? value : ("Haldor", 1f));
			string text;
			if (PrefabManager.Instance.GetPrefab(tuple.Item1) != null)
			{
				(text, _) = tuple;
			}
			else
			{
				text = "Haldor";
			}
			string text2 = text;
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("ImmersiveTrader_NPC_" + trader.Id, text2);
			if (!(gameObject == null))
			{
				RegisterNpcShellPrototype(trader.Id, text2, tuple.Item2);
				MakePassive(gameObject);
				gameObject.transform.localScale = Vector3.one * tuple.Item2;
				TraderNpc traderNpc = gameObject.GetComponent<TraderNpc>() ?? gameObject.AddComponent<TraderNpc>();
				traderNpc.TraderId = trader.Id;
				if (gameObject.GetComponent<Character>() != null)
				{
					PrepareCreatureTrader(gameObject, traderNpc);
				}
				PrefabManager.Instance.AddPrefab(gameObject);
			}
		}
		RegisterJackie();
		_registered = true;
	}

	private static void RegisterNpcShellPrototype(string traderId, string visualSource, float visualScale)
	{
		string name = "ImmersiveTrader_NPCLOOK_" + traderId;
		if (PrefabManager.Instance.GetPrefab(name) != null)
		{
			return;
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(name, "Hildir");
		if (gameObject == null)
		{
			return;
		}
		Trader component = gameObject.GetComponent<Trader>();
		if (component != null)
		{
			Object.DestroyImmediate(component);
		}
		NpcTalk component2 = gameObject.GetComponent<NpcTalk>();
		if (component2 != null)
		{
			Object.DestroyImmediate(component2);
		}
		SnapToGround[] componentsInChildren = gameObject.GetComponentsInChildren<SnapToGround>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		MonoBehaviour[] componentsInChildren2 = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren2)
		{
			if (monoBehaviour != null && (monoBehaviour.GetType().Name == "NpcTalk" || monoBehaviour.GetType().Name == "RandomSpeak"))
			{
				Object.DestroyImmediate(monoBehaviour);
			}
		}
		gameObject.AddComponent<TraderBanter>().TraderId = traderId;
		ZNetView component3 = gameObject.GetComponent<ZNetView>();
		if (component3 != null)
		{
			component3.m_persistent = false;
		}
		(gameObject.GetComponent<NpcStayOnLand>() ?? gameObject.AddComponent<NpcStayOnLand>()).HoldAtHome = true;
		(gameObject.GetComponent<TraderNpc>() ?? gameObject.AddComponent<TraderNpc>()).TraderId = traderId;
		if (gameObject.GetComponent<TraderLookAt>() == null)
		{
			gameObject.AddComponent<TraderLookAt>();
		}
		NpcLookPrototype npcLookPrototype = gameObject.AddComponent<NpcLookPrototype>();
		npcLookPrototype.VisualSource = visualSource;
		npcLookPrototype.VisualScale = visualScale;
		if (traderId == "troldad")
		{
			TroldadVisual.ShapeShell(gameObject);
			gameObject.AddComponent<TroldadVisual>();
		}
		else
		{
			(gameObject.GetComponent<PlayerLikeNpcVisual>() ?? gameObject.AddComponent<PlayerLikeNpcVisual>()).TraderId = traderId;
		}
		if (traderId == "hrothgar" || traderId == "ylva_frost")
		{
			TraderWalk.ShapeShell(gameObject);
			gameObject.AddComponent<TraderWalk>().GoesOut = traderId == "ylva_frost";
		}
		if (traderId == "cmok" || traderId == "grelka")
		{
			gameObject.AddComponent<TraderWispLight>();
		}
		string text = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId)?.Biome;
		if (text == Tr.N("Meadows") || text == Tr.N("Black Forest"))
		{
			gameObject.AddComponent<TraderFireflies>();
		}
		if (traderId == "midka" || traderId == "troldad" || traderId == "ylva_frost" || traderId == "ragnar_turnipson")
		{
			gameObject.AddComponent<TraderCampMusic>();
		}
		PrefabManager.Instance.AddPrefab(gameObject);
	}

	internal static void MakePassive(GameObject prefab)
	{
		Trader component = prefab.GetComponent<Trader>();
		if (component != null)
		{
			Object.DestroyImmediate(component);
		}
		NpcTalk component2 = prefab.GetComponent<NpcTalk>();
		if (component2 != null)
		{
			Object.DestroyImmediate(component2);
		}
		MonsterAI component3 = prefab.GetComponent<MonsterAI>();
		if (component3 != null)
		{
			component3.m_viewRange = 0f;
			component3.m_viewAngle = 0f;
			component3.m_hearRange = 0f;
			component3.m_alertRange = 0f;
			component3.m_fleeIfNotAlerted = false;
		}
		AnimalAI component4 = prefab.GetComponent<AnimalAI>();
		if (component4 != null)
		{
			component4.m_viewRange = 0f;
			component4.m_viewAngle = 0f;
			component4.m_hearRange = 0f;
		}
		Character component5 = prefab.GetComponent<Character>();
		if (component5 != null)
		{
			component5.m_faction = Character.Faction.Players;
			component5.m_name = string.Empty;
		}
		Procreation component6 = prefab.GetComponent<Procreation>();
		if (component6 != null)
		{
			Object.DestroyImmediate(component6);
		}
		Tameable component7 = prefab.GetComponent<Tameable>();
		if (component7 != null)
		{
			Object.DestroyImmediate(component7);
		}
	}

	internal static void PrepareCreatureTrader(GameObject prefab, TraderNpc owner)
	{
		TraderInteractionProxy[] componentsInChildren = prefab.GetComponentsInChildren<TraderInteractionProxy>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_NpcInteraction");
		gameObject.transform.SetParent(prefab.transform, worldPositionStays: false);
		float num = Mathf.Max(0.01f, prefab.transform.localScale.x);
		float num2 = ((owner.TraderId == "troldad") ? 1.45f : 1.15f);
		float num3 = ((owner.TraderId == "troldad") ? 1.1f : 0.75f);
		gameObject.transform.localPosition = new Vector3(0f, num2 / num, 0f);
		SphereCollider sphereCollider = gameObject.AddComponent<SphereCollider>();
		sphereCollider.radius = num3 / num;
		sphereCollider.isTrigger = false;
		gameObject.AddComponent<TraderInteractionProxy>().Owner = owner;
		Character component = prefab.GetComponent<Character>();
		if (component != null)
		{
			component.m_name = string.Empty;
		}
	}

	private static void RegisterJackie()
	{
		if (PrefabManager.Instance.GetPrefab("ImmersiveTrader_Jackie") != null)
		{
			return;
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("ImmersiveTrader_Jackie", "Wolf");
		if (!(gameObject == null))
		{
			Character component = gameObject.GetComponent<Character>();
			if (component != null)
			{
				component.m_name = "Jackie";
				component.m_faction = Character.Faction.Players;
			}
			MonsterAI component2 = gameObject.GetComponent<MonsterAI>();
			if (component2 != null)
			{
				component2.m_viewRange = 0f;
				component2.m_viewAngle = 0f;
				component2.m_hearRange = 0f;
				component2.m_alertRange = 0f;
				component2.m_fleeIfNotAlerted = false;
				Traverse traverse = Traverse.Create(component2);
				traverse.Field("m_afraidOfFire").SetValue(false);
				traverse.Field("m_avoidFire").SetValue(false);
				traverse.Field("m_enableHuntPlayer").SetValue(false);
				traverse.Field("m_attackPlayerObjects").SetValue(false);
				traverse.Field("m_fleeIfHurtWhenTargetCantBeReached").SetValue(false);
				traverse.Field("m_fleeIfLowHealth").SetValue(0f);
				traverse.Field("m_aggravatable").SetValue(false);
				traverse.Field("m_consumeRange").SetValue(0f);
				traverse.Field("m_consumeSearchRange").SetValue(0f);
				(traverse.Field("m_consumeItems").GetValue() as IList)?.Clear();
				traverse.Field("m_randomMoveRange").SetValue(4f);
				traverse.Field("m_randomMoveInterval").SetValue(9f);
			}
			if (component != null)
			{
				component.m_runSpeed = component.m_walkSpeed;
			}
			Procreation component3 = gameObject.GetComponent<Procreation>();
			if (component3 != null)
			{
				Object.DestroyImmediate(component3);
			}
			Tameable component4 = gameObject.GetComponent<Tameable>();
			if (component4 != null)
			{
				Object.DestroyImmediate(component4);
			}
			gameObject.transform.localScale = Vector3.one * 0.9f;
			PrefabManager.Instance.AddPrefab(gameObject);
		}
	}
}
