using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderNpc : MonoBehaviour, Hoverable, Interactable
{
	internal const float CampReach = 100f;

	internal const float TalkRange = 2.8f;

	public string TraderId = string.Empty;

	private static readonly List<TraderNpc> Live = new List<TraderNpc>();

	private const float Facing = 30f;

	private static readonly MethodInfo TakeInput = AccessTools.Method(typeof(Player), "TakeInput");

	private float asked = -1f;

	private float answered = -1f;

	private float pressed = -1f;

	private bool seen;

	private TraderDefinition? Definition => TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId);

	internal bool InTalkRange(Component user)
	{
		if (user != null)
		{
			return Vector3.Distance(user.transform.position, transform.position) <= 2.8f;
		}
		return false;
	}

	private void Awake()
	{
		Live.Add(this);
	}

	private void OnDestroy()
	{
		Live.Remove(this);
	}

	internal static TraderNpc[] All()
	{
		return Live.Where((TraderNpc npc) => npc != null && npc.gameObject.activeInHierarchy).ToArray();
	}

	public string GetHoverName()
	{
		return Tr.T(Definition?.Name ?? "Trader");
	}

	public float GetHoverOffset()
	{
		return TraderId switch
		{
			"hrothgar" => 1.65f,
			"ragnar_turnipson" => 1.75f,
			"bjarki_goldtooth" => 1.55f,
			"encek" => 1.65f,
			"mokra_dzika" => 1.75f,
			_ => 1.65f,
		};
	}

	public string GetHoverText()
	{
		if (Definition == null)
		{
			return string.Empty;
		}
		Player localPlayer = Player.m_localPlayer;
		bool flag = InTalkRange(localPlayer);
		if (!ProgressionGate.CanAccessTrader(localPlayer, Definition))
		{
			string text = ((flag && TraderQuestApi.HasListeners && QuestObjectives.HandInWaits(Definition.Id)) ? Tr.T("\n[<color=yellow><b>E</b></color>] Hand over") : "");
			return Tr.F("{0}\nTrading locked: defeat {1}.{2}", Tr.T(Definition.Name), RefusalReason.BossName(Definition.BiomeTier), text);
		}
		string text2 = ((localPlayer == null) ? "" : Tr.F("\nReputation: {0}", TraderReputation.DescribeStanding(localPlayer, TraderId)));
		if (!flag)
		{
			return Tr.T(Definition.Name) + "\n" + Tr.T(Definition.Theme) + text2;
		}
		return Tr.F("{0}\n[<color=yellow><b>E</b></color>] Talk{1}\n{2}{3}", Tr.T(Definition.Name), "", Tr.T(Definition.Theme), text2);
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			return;
		}
		if (!InTalkRange(localPlayer))
		{
			pressed = -1f;
		}
		else
		{
			if (pressed < 0f && !ZInput.GetButtonDown("Use") && !ZInput.GetButtonDown("JoyUse"))
			{
				return;
			}
			if (Definition == null)
			{
				pressed = -1f;
				return;
			}
			bool flag = TalkOpen();
			if (pressed < 0f)
			{
				if (!flag && Meant(localPlayer))
				{
					pressed = Time.time;
					seen = false;
				}
				return;
			}
			seen |= flag;
			if (Time.time - pressed < 0.3f)
			{
				return;
			}
			bool num = !seen && asked < pressed - 0.05f;
			pressed = -1f;
			if (num)
			{
				Plugin.Log.LogWarning("Trader '" + TraderId + "': [E] was pressed beside him and the game never asked him; he is asked by the mod itself.");
				QuestTrouble.KeyTaken(Definition.Name);
				answered = -1f;
				Interact(localPlayer, hold: false, alt: false);
				if (answered < 0f && !TalkOpen() && HasBusiness())
				{
					ItBridge.FinishWithoutTalk(Definition.Id, Definition.Name);
				}
			}
		}
	}

	private bool HasBusiness()
	{
		if (!QuestObjectives.HandInWaits(TraderId))
		{
			return QuestCatalog.All.Any((QuestDef q) => q.TraderId == TraderId && QuestObjectives.CanTurnIn(q));
		}
		return true;
	}

	internal static bool TalkOpen()
	{
		if (!QuestWindow.IsOpen && !QuestReader.IsOpen && !StoreGui.IsVisible())
		{
			if (TextViewer.instance != null)
			{
				return TextViewer.instance.IsVisible();
			}
			return false;
		}
		return true;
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
		Vector3 to = transform.position + Vector3.up - mainCamera.transform.position;
		if (!(to.sqrMagnitude < 0.01f))
		{
			return Vector3.Angle(mainCamera.transform.forward, to) <= 30f;
		}
		return true;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (!InTalkRange(user))
		{
			return false;
		}
		TraderWalk traderWalk = ((!hold && user == Player.m_localPlayer) ? GetComponent<TraderWalk>() : null);
		if (traderWalk != null)
		{
			traderWalk.AskedUp();
		}
		return Talk(user, hold, alt);
	}

	internal bool Talk(Humanoid user, bool hold, bool alt)
	{
		if (hold || !(user is Player player) || Definition == null)
		{
			return false;
		}
		asked = Time.time;
		bool flag = !ProgressionGate.CanAccessTrader(player, Definition);
		bool flag2 = flag && TraderQuestApi.HasListeners && QuestObjectives.HandInWaits(Definition.Id);
		if (flag && !flag2)
		{
			answered = Time.time;
			player.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(Tr.T(Definition.Name), RefusalReason.Progress(player, Definition), Tr.F("{0}: You're not ready to deal with me yet.", Tr.T(Definition.Name))));
			return true;
		}
		TraderInfo trader = new TraderInfo(Definition.Id, Definition.Name, Definition.Biome, Definition.BiomeTier, Definition.Theme);
		if (flag2)
		{
			answered = Time.time;
			if (!TraderQuestApi.Raise(new TraderQuestContext(player, trader, transform)))
			{
				player.Message(MessageHud.MessageType.Center, Tr.F("{0}: I have no quests for you right now.", Tr.T(Definition.Name)));
			}
			return true;
		}
		if (!ProgressionGate.CanAccessTrader(player, Definition))
		{
			player.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(Tr.T(Definition.Name), RefusalReason.Progress(player, Definition), Tr.F("{0}: You're not ready to deal with me yet.", Tr.T(Definition.Name))));
			return true;
		}
		if (QuestDelivery.TryDeliverAny(player, Definition, transform.position))
		{
			answered = Time.time;
			return true;
		}
		if (TraderActivityService.TryTurnInPhysical(player, Definition.Id))
		{
			answered = Time.time;
			return true;
		}
		bool flag3 = TraderQuestApi.HasListeners && TraderQuestApi.Raise(new TraderQuestContext(player, trader, transform));
		if (flag3 && QuestWindow.IsOpen)
		{
			if (NativeTraderWindow.TryOpen(player, Definition, gameObject))
			{
				TraderDock.Dock();
			}
			return true;
		}
		if (flag3 && (QuestReader.IsOpen || (TextViewer.instance != null && TextViewer.instance.IsVisible())))
		{
			return true;
		}
		if (NativeTraderWindow.TryOpen(player, Definition, gameObject))
		{
			return true;
		}
		TraderInteraction.Handle(player, Definition, transform.position);
		return true;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}
}
