using System;
using System.Collections.Generic;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace DreadRifts.Runtime;

internal sealed class RiftUI
{
	private sealed class CarriedCell
	{
		public Inventory Inventory;
		public ItemDrop.ItemData Item;
	}

	private int reportPage;
	private int shopCurrency;
	private static readonly Color Emerald = new Color(0.27f, 0.88f, 0.48f);
	private readonly RiftClient client;
	private GameObject panel;
	private GameObject hud;
	private Text hudText;
	private bool dirty;
	private bool inputBlocked;
	private float nextHud;
	private int rosterPage;
	private int selectedStage;
	private static readonly Color Gold = new Color(1f, 0.77f, 0.36f);
	private static readonly Color Pale = new Color(0.88f, 0.87f, 0.96f);
	private static readonly Color Violet = new Color(0.71f, 0.5f, 1f);
	private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
	private int carriedPage;
	private Text itemDetails;
	private Text warehouseStatus;
	private Action selectedTransfer;
	private readonly Dictionary<string, ItemDrop.ItemData> bankItemCache = new Dictionary<string, ItemDrop.ItemData>();
	private string cachePage = "";
	private void BattleReportMenu()
	{
		BattleReport battleReport = client.Run?.Report;
		Text("⟦dr_report⟧", 0f, 156f, 24, Gold, 680f, 40f, TextAnchor.MiddleCenter);
		if (battleReport == null)
		{
			Text("⟦dr_report_empty⟧", 0f, 40f, 18, Pale, 650f, 80f, TextAnchor.MiddleCenter);
			return;
		}
		Text("⟦dr_report_columns⟧", 0f, 110f, 16, Violet, 670f, 40f, TextAnchor.MiddleCenter);
		reportPage = Mathf.Clamp(reportPage, 0, Math.Max(0, (battleReport.Scores.Count - 1) / 4));
		int num = 0;
		foreach (BattleScore item in battleReport.Scores.Skip(reportPage * 4).Take(4))
		{
			string text;
			if (item.Rescues > 0)
			{
				text = "⟦dr_title_rescuer⟧";
			}
			else if (item.Deaths > 1)
			{
				text = "⟦dr_title_floor⟧";
			}
			else if (battleReport.Victory && battleReport.Scores.Count > 1 && Enumerable.Count(battleReport.Scores, (BattleScore s) => s.Deaths == 0) == 1 && item.Deaths == 0)
			{
				text = "⟦dr_title_last⟧";
			}
			else
			{
				text = ((item.Damage > 0f && item.Damage == battleReport.Scores.Max((BattleScore s) => s.Damage)) ? "⟦dr_title_damage⟧" : "⟦dr_title_viking⟧");
			}
			Text(Safe(item.Name) + " · " + Math.Round(item.Damage) + " / " + item.Kills + " / " + item.Rescues + " / " + item.Deaths + "\n<color=#C3A6FF>" + text + "</color>", 0f, 64 - num++ * 48, 16, Pale, 660f, 47f, TextAnchor.MiddleCenter);
		}
		Text("⟦dr_report_loot⟧" + ((client.Run.LootSummaryEncounter == battleReport.Encounter) ? client.Run.LootSummaryUnits : 0), 0f, -133f, 17, Gold, 650f, 30f, TextAnchor.MiddleCenter);
		Button("‹", -310f, -170f, 40f, () =>
		{
			reportPage--;
			Refresh();
		}, reportPage > 0, 30f);
		Button("›", 310f, -170f, 40f, () =>
		{
			reportPage++;
			Refresh();
		}, (reportPage + 1) * 4 < battleReport.Scores.Count, 30f);
		Button("⟦dr_perks⟧", 0f, -170f, 250f, () =>
		{
			client.Tab = "perks";
			Refresh();
		}, client.BetweenLevels, 30f);
	}

	private void PerksMenu()
	{
		Text("⟦dr_perks⟧", 0f, 155f, 24, Gold, 680f, 40f, TextAnchor.MiddleCenter);
		PerkChoice choice = client.Run?.PerkChoices.FirstOrDefault((PerkChoice c) => c.PlayerId == client.PlayerId && c.Selected < 0 && c.Options.Any((int p) => ArenaProgress.Stacks(client.Run, client.PlayerId, p) < 5));
		if (choice == null)
		{
			Text("⟦dr_perks_empty⟧", 0f, 75f, 18, Pale, 660f, 75f, TextAnchor.MiddleCenter);
		}
		else
		{
			for (int num = 0; num < choice.Options.Length; num++)
			{
				int perk = choice.Options[num];
				float x = ((float)num - (float)(choice.Options.Length - 1) * 0.5f) * 235f;
				Text(ArenaProgress.Names[perk], x, 85f, 20, Violet, 220f, 45f, TextAnchor.MiddleCenter);
				Text(ArenaProgress.Descriptions[perk], x, 22f, 16, Pale, 212f, 76f, TextAnchor.MiddleCenter);
				Button("⟦dr_perk_choose⟧", x, -45f, 210f, () =>
				{
					client.ChoosePerk(choice, perk);
				}, client.BetweenLevels && ArenaProgress.Stacks(client.Run, client.PlayerId, perk) < 5);
			}
		}
		Text(string.Join(" · ", from i in Enumerable.Range(0, 4)
			select ArenaProgress.Names[i] + " " + ArenaProgress.Stacks(client.Run, client.PlayerId, i) + "/5"), 0f, -110f, 15, Gold, 700f, 50f, TextAnchor.MiddleCenter);
		Button("⟦dr_report⟧", 0f, -168f, 280f, () =>
		{
			client.Tab = "battle_report";
			Refresh();
		}, enabled: true, 32f);
	}

	private void ShopMenu()
	{
		Text("⟦dr_shop⟧", 0f, 155f, 25, Gold, 670f, 40f, TextAnchor.MiddleCenter);
		if (client.ShopOffer != null)
		{
			ShopQuote shopOffer = client.ShopOffer;
			Text("⟦dr_shop_" + shopOffer.Product + "⟧", 0f, 101f, 23, Violet, 660f, 40f, TextAnchor.MiddleCenter);
			Text("⟦dr_shop_pay⟧" + shopOffer.Quantity + " × " + CurrencyName(shopOffer.Currency) + ((shopOffer.Currency == "Coins") ? "⟦dr_shop_from_inventory⟧" : "⟦dr_shop_from_bank⟧") + ((shopOffer.Change > 0) ? ("\n⟦dr_shop_change⟧" + shopOffer.Change) : "") + "\n⟦dr_shop_personal_delivery⟧", 0f, 25f, 18, Pale, 670f, 110f, TextAnchor.MiddleCenter);
			Button("⟦dr_shop_confirm⟧", -170f, -94f, 280f, client.ConfirmShop, !client.TransferBusy);
			Button("⟦dr_shop_back⟧", 170f, -94f, 280f, () =>
			{
				client.ShopOffer = null;
				Refresh();
			}, !client.TransferBusy);
			return;
		}
		string currency = ArenaShop.Currencies[shopCurrency];
		Button("‹", -315f, 107f, 40f, () =>
		{
			shopCurrency = (shopCurrency + ArenaShop.Currencies.Length - 1) % ArenaShop.Currencies.Length;
			Refresh();
		}, enabled: true, 32f);
		Button("›", 315f, 107f, 40f, () =>
		{
			shopCurrency = (shopCurrency + 1) % ArenaShop.Currencies.Length;
			Refresh();
		}, enabled: true, 32f);
		Text(CurrencyName(currency) + " · 1 = " + ArenaShop.Value(currency) + " ⟦dr_shop_coins⟧", 0f, 107f, 18, Pale, 570f, 32f, TextAnchor.MiddleCenter);
		for (int num = 0; num < ArenaShop.Products.Length; num++)
		{
			string product = ArenaShop.Products[num];
			int num2 = ArenaShop.Price(product);
			Button("⟦dr_shop_" + product + "⟧ · " + num2 + " ⟦dr_shop_coins⟧", 0f, 46 - num * 57, 610f, () =>
			{
				client.QuoteShop(product, currency);
			}, !client.TransferBusy, 44f);
		}
		Text("⟦dr_shop_odds⟧", 0f, -142f, 15, Violet, 660f, 45f, TextAnchor.MiddleCenter);
		Button("⟦dr_text_149⟧", 0f, -183f, 300f, () =>
		{
			client.Bank(rewards: true);
		}, !client.TransferBusy, 28f);
	}

	private static string CurrencyName(string name)
	{
		GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : null);
		if (!gameObject)
		{
			return name;
		}
		return Localization.instance.Localize(gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_name);
	}

	private void Upgrades()
	{
		RunState run = client.Run;
		if (run == null)
		{
			return;
		}
		Card(-1, 0f, 0f, 760f, 396f, new Color(0.04f, 0.065f, 0.06f, 0.97f), new Color(0.23f, 0.35f, 0.28f));
		Text("⟦dr_upgrades_title⟧", 0f, 172f, 23, Emerald, 680f, 36f, TextAnchor.MiddleCenter);
		Text("⟦dr_upgrades_count⟧" + Enumerable.Range(0, 6).Count((int i) => ArenaUpgrades.Installed(run, i)) + " / 6", -218f, 139f, 16, Pale, 245f, 26f);
		Text("⟦dr_upgrades_coins⟧" + client.Coins, 220f, 139f, 16, Gold, 245f, 26f, TextAnchor.MiddleRight);
		Sprite sprite = ArenaBallista.NativePrefab()?.GetComponent<Piece>()?.m_icon;
		for (int num = 0; num < 6; num++)
		{
			int slot = num;
			float num2 = -234 + num % 3 * 234;
			float num3 = ((num < 3) ? 49 : (-87));
			bool flag = ArenaUpgrades.Installed(run, slot);
			bool flag2 = (run.ReservedBallistaMask & (1 << slot)) != 0;
			Card(num, num2, num3, 218f, 125f, flag ? new Color(0.06f, 0.17f, 0.11f) : new Color(0.1f, 0.12f, 0.13f), flag ? (Emerald * 0.65f) : new Color(0.31f, 0.34f, 0.31f));
			Text("⟦dr_ballista⟧ " + (num + 1), num2, num3 + 43f, 17, flag ? Emerald : Pale, 195f, 24f, TextAnchor.MiddleCenter);
			if ((bool)sprite)
			{
				GameObject gameObject = new GameObject("DreadRifts ballista icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				RectTransform rectTransform = (RectTransform)gameObject.transform;
				rectTransform.SetParent(panel.transform, worldPositionStays: false);
				Vector2 anchorMin = (rectTransform.anchorMax = Center);
				rectTransform.anchorMin = anchorMin;
				rectTransform.anchoredPosition = new Vector2(num2 - 64f, num3 + 2f);
				rectTransform.sizeDelta = new Vector2(54f, 54f);
				Image component = gameObject.GetComponent<Image>();
				component.sprite = sprite;
				component.preserveAspect = true;
				component.raycastTarget = false;
			}
			Text(flag ? "⟦dr_upgrade_installed⟧" : "100 ⟦dr_coins⟧", num2 + 31f, num3 + 3f, 15, flag ? Emerald : Gold, 134f, 34f, TextAnchor.MiddleCenter);
			string value;
			if (flag)
			{
				value = "⟦dr_upgrade_installed⟧";
			}
			else
			{
				value = (flag2 ? "⟦dr_upgrade_reserved⟧" : "⟦dr_upgrade_buy⟧");
			}
			Button(value, num2, num3 - 39f, 184f, () =>
			{
				client.BuyBallista(slot);
			}, !flag && !flag2 && !client.TransferBusy && client.Coins >= 100 && client.AtService("upgrades"), 30f);
			Button button = panel.GetComponentsInChildren<Button>().Last();
			ColorBlock colors = button.colors;
			colors.normalColor = new Color(0.28f, 0.68f, 0.4f);
			colors.highlightedColor = new Color(0.43f, 0.9f, 0.56f);
			button.colors = colors;
		}
		Text("⟦dr_ballista_danger⟧", 0f, -171f, 15, Pale, 700f, 34f, TextAnchor.MiddleCenter);
	}

	private void Card(int id, float x, float y, float width, float height, Color fill, Color edge)
	{
		GameObject gameObject = new GameObject("DreadRifts shop card " + id, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(panel.transform, worldPositionStays: false);
		Vector2 anchorMin = (rectTransform.anchorMax = Center);
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = new Vector2(x, y);
		rectTransform.sizeDelta = new Vector2(width, height);
		Image component = gameObject.GetComponent<Image>();
		component.color = fill;
		component.raycastTarget = false;
		Outline outline = gameObject.AddComponent<Outline>();
		outline.effectColor = edge;
		outline.effectDistance = new Vector2(1f, -1f);
	}

	private void FortressMenu()
	{
		Text("⟦dr_fortress_blueprint⟧", 0f, 148f, 24, Gold, 680f, 60f, TextAnchor.MiddleCenter);
		Text("⟦dr_fortress_menu_description⟧", 0f, 50f, 18, Pale, 660f, 100f, TextAnchor.MiddleCenter);
		Button("⟦dr_fortress_move⟧", -175f, -62f, 310f, client.MoveSelectedFortress, !client.TransferBusy);
		Button("⟦dr_fortress_pack⟧", 175f, -62f, 310f, client.PackSelectedFortress, !client.TransferBusy);
		Text("⟦dr_fortress_empty_required⟧", 0f, -137f, 16, Violet, 670f, 70f, TextAnchor.MiddleCenter);
	}

	public RiftUI(RiftClient client)
	{
		this.client = client;
	}

	public void Refresh()
	{
		dirty = true;
	}

	public void Tick()
	{
		if (!GUIManager.CustomGUIFront)
		{
			client.Close();
			return;
		}
		if (dirty)
		{
			dirty = false;
			Draw();
		}
		if (Time.unscaledTime < nextHud)
		{
			return;
		}
		nextHud = Time.unscaledTime + 0.5f;
		if ((bool)warehouseStatus && client.QuickDepositActive)
		{
			warehouseStatus.text = RiftLocalization.Text(client.QuickDepositProgress);
		}
		if (!client.InTrial)
		{
			if ((bool)hud)
			{
				UnityEngine.Object.Destroy(hud);
			}
			hud = null;
			hudText = null;
			return;
		}
		if (!hud)
		{
			hud = GUIManager.Instance.CreateText("", GUIManager.CustomGUIFront.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), GUIManager.Instance.AveriaSerifBold, 17, Pale, outline: true, Color.black, 580f, 90f, addContentSizeFitter: false);
			hudText = hud.GetComponent<Text>();
			hudText.alignment = TextAnchor.UpperCenter;
			hudText.raycastTarget = false;
		}
		RunState run = client.Run;
		string text;
		if (client.Own.Dead)
		{
			text = "⟦dr_text_096⟧" + TimeSpan.FromMilliseconds(Math.Max(0L, client.Own.RespawnAtMs - client.ServerNow)).ToString("mm\\:ss");
		}
		else
		{
			text = ((run.Phase == RunPhase.Combat) ? ("⟦dr_text_097⟧" + run.CurrentWave + "/" + run.TotalWaves + "⟦dr_text_098⟧" + Enumerable.Count(run.Enemies, (EnemyRecord x) => !x.Dead)) : ("⟦dr_text_099⟧" + Plugin.Instance.MenuKey.Value.ToString() + "⟦dr_text_100⟧"));
		}
		if (!client.Own.Dead && run.Phase == RunPhase.Combat && run.CurrentWave == 0)
		{
			text = "⟦dr_text_101⟧" + Math.Max(0L, (long)Math.Ceiling((double)(run.StartedAtMs - client.ServerNow) / 1000.0)) + "⟦dr_text_102⟧";
		}
		if (!client.Own.Dead && run.Phase == RunPhase.Failed)
		{
			text = "⟦dr_text_103⟧" + run.LockLevel;
		}
		if (!client.Own.Dead && run.Phase == RunPhase.Intermission)
		{
			text = (NextLevelCircle.HasNext(run) ? ("⟦dr_text_104⟧" + Plugin.Instance.MenuKey.Value.ToString() + "⟦dr_text_105⟧") : ("⟦dr_text_106⟧" + Plugin.Instance.MenuKey.Value.ToString() + "⟦dr_text_107⟧"));
		}
		if (!client.Own.Dead && client.BetweenLevels && client.Own.Ready)
		{
			text = "⟦dr_text_108⟧" + Enumerable.Count(run.Members, (Member m) => m.Present && m.Connected && !m.Dead && m.Ready) + "/" + Enumerable.Count(run.Members, (Member m) => m.Present && m.Connected && !m.Dead) + "⟦dr_text_109⟧" + Plugin.Instance.MenuKey.Value.ToString() + "⟦dr_text_100⟧";
		}
		if (!run.HasCheckpoint || !client.ArenaReady)
		{
			text = ((run.ArenaStatus.Length > 0) ? run.ArenaStatus : "⟦dr_text_110⟧");
		}
		if (client.QuickDepositActive)
		{
			text = client.QuickDepositProgress + " · " + Plugin.Instance.MenuKey.Value.ToString() + "⟦dr_text_111⟧";
		}
		if (Expedition.Objective(run.Level) == ObjectiveKind.Defend && run.Phase == RunPhase.Combat)
		{
			text = text + "⟦dr_text_112⟧" + Math.Ceiling(run.AltarHealth) + " / " + Math.Ceiling(run.AltarMaxHealth);
		}
		if (ArenaSpectator.Active)
		{
			text = text + "⟦dr_text_113⟧" + ArenaSpectator.TargetName + "⟦dr_text_114⟧";
		}
		hudText.text = RiftLocalization.Text("<color=#ECC47F>⟦dr_title⟧</color> · " + StageCatalog.Stages[run.Stage].NameRu + " · " + run.Level + "/10\n" + text);
	}

	private void Draw()
	{
		RemovePanel();
		if (!client.MenuOpen)
		{
			Close();
			return;
		}
		if (client.Tab == "bank" || client.Tab == "rewards" || client.Tab == "deposit")
		{
			client.Bank(client.Tab == "rewards");
			return;
		}
		panel = GUIManager.Instance.CreateWoodpanel(GUIManager.CustomGUIFront.transform, Center, Center, Vector2.zero, 780f, 530f);
		RiftBranding.AddIcon(panel.transform, new Vector2(-302f, 216f));
		Text("⟦dr_title⟧", 5f, 216f, 30, Gold, 550f, 42f, TextAnchor.MiddleCenter);
		Button("×", 345f, 220f, 38f, client.Close);
		if (client.Tab == "gate")
		{
			Gate();
		}
		else if (client.Tab == "stages")
		{
			Stages();
		}
		else if (client.Tab == "levels")
		{
			Levels();
		}
		else if (client.Tab == "difficulty")
		{
			DifficultyMenu();
		}
		else if (client.Tab == "upgrades")
		{
			Upgrades();
		}
		else if (client.Tab == "battle_report")
		{
			BattleReportMenu();
		}
		else if (client.Tab == "perks")
		{
			PerksMenu();
		}
		else if (client.Tab == "shop")
		{
			ShopMenu();
		}
		else if (client.Tab == "fortress")
		{
			FortressMenu();
		}
		else if (client.Tab == "complete_level")
		{
			CompleteLevel();
		}
		else if (client.Tab == "recover")
		{
			Recover();
		}
		else if (client.Tab == "bank" || client.Tab == "rewards")
		{
			Bank();
		}
		else if (client.Tab == "deposit")
		{
			Deposit();
		}
		else if (client.Tab == "exit")
		{
			Exit();
		}
		else
		{
			Run();
		}
		if (client.Notice.Length > 0)
		{
			Text(client.Notice, 0f, -207f, 15, Gold, 710f, 46f, TextAnchor.MiddleCenter);
		}
		if (!inputBlocked)
		{
			GUIManager.BlockInput(state: true);
			inputBlocked = true;
		}
	}

	private void Gate()
	{
		Text(client.GateUnlocked ? "⟦dr_text_115⟧" : "⟦dr_text_116⟧", 0f, 160f, 21, Pale, 690f, 40f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_117⟧", 0f, 104f, 17, Pale, 650f, 68f, TextAnchor.MiddleCenter);
		bool gateHasExpedition = client.GateHasExpedition;
		if (gateHasExpedition)
		{
			Button("⟦dr_text_118⟧", 0f, 24f, 340f, () =>
			{
				client.Enter(client.GateDifficulty);
			}, client.GateUnlocked);
		}
		else
		{
			bool flag = client.GateUnlocked && client.WorldBosses.Length != 0 && client.WorldBosses[0];
			Button("⟦dr_text_119⟧", -235f, 24f, 220f, () =>
			{
				client.Enter(0);
			}, flag);
			Button("⟦dr_text_120⟧", 0f, 24f, 220f, () =>
			{
				client.Enter(1);
			}, flag);
			Button("⟦dr_text_121⟧", 235f, 24f, 220f, () =>
			{
				client.Enter(2);
			}, flag);
			if (!flag && client.GateUnlocked)
			{
				Text("⟦dr_text_122⟧", 0f, -36f, 17, Gold, 690f, 44f, TextAnchor.MiddleCenter);
			}
		}
		if (client.Run != null && client.Run.GateId == client.GateId)
		{
			Text("⟦dr_text_123⟧" + StageCatalog.Stages[client.Run.Stage].NameRu + "⟦dr_text_124⟧" + client.Run.Level + " · " + DifficultyName(client.Run.Difficulty), 0f, -36f, 17, Violet, 680f, 44f, TextAnchor.MiddleCenter);
		}
		else if (gateHasExpedition)
		{
			Text("⟦dr_text_125⟧" + DifficultyName((Difficulty)client.GateDifficulty), 0f, -36f, 17, Violet, 680f, 44f, TextAnchor.MiddleCenter);
		}
		Button(client.GuardianAlive ? "⟦dr_text_126⟧" : "⟦dr_text_127⟧", 0f, -110f, 260f, client.Recall, !client.GuardianAlive);
		Button("⟦dr_text_128⟧", -260f, -110f, 150f, () =>
		{
			client.Tab = "stages";
			Refresh();
		});
		if (client.Run != null)
		{
			Button("⟦dr_text_129⟧", 245f, -110f, 175f, () =>
			{
				client.Bank();
			});
		}
		if (client.Recoverable.Count > 0)
		{
			Button("⟦dr_text_130⟧", 0f, -164f, 340f, () =>
			{
				client.Tab = "recover";
				client.Page = 0;
				Refresh();
			}, client.GateUnlocked);
		}
		else
		{
			RunState run = client.Run;
			if (run != null && run.Phase == RunPhase.Complete)
			{
				Button("⟦dr_text_131⟧", 0f, -164f, 300f, client.RestartGate, !client.InTrial);
			}
		}
	}

	private void Stages()
	{
		Text("⟦dr_text_132⟧", 0f, 161f, 22, Pale, 700f, 42f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_133⟧", -239f, 121f, 15, Gold, 190f, 30f);
		Text("⟦dr_text_134⟧", -12f, 121f, 15, Gold, 220f, 30f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_026⟧", 249f, 121f, 15, Gold, 190f, 30f, TextAnchor.MiddleCenter);
		for (int i = 0; i < StageCatalog.Stages.Length; i++)
		{
			bool flag = i < client.WorldBosses.Length && client.WorldBosses[i];
			bool flag2 = client.Run != null && client.Run.HighestCompletedStage >= i;
			bool flag3 = i == 0 || (client.Run != null && client.Run.HighestCompletedStage >= i - 1);
			float y = 86 - i * 31;
			Text(i + 1 + ". " + StageCatalog.Stages[i].NameRu, -228f, y, 17, Pale, 235f, 30f);
			Text(flag ? "⟦dr_text_135⟧" : "⟦dr_text_136⟧", -12f, y, 16, flag ? Gold : Pale, 195f, 30f, TextAnchor.MiddleCenter);
			if (client.InTrial)
			{
				int stage = i;
				Button(flag2 ? "⟦dr_levels_completed⟧" : "⟦dr_levels_select⟧", 249f, y, 185f, () =>
				{
					selectedStage = stage;
					client.Tab = "levels";
					Refresh();
				}, flag && ExpeditionTravel.CanSelect(client.Run, i, 1), 28f);
				continue;
			}
			string text;
			if (flag2)
			{
				text = "⟦dr_text_137⟧";
			}
			else
			{
				text = ((flag & flag3) ? "⟦dr_text_138⟧" : "⟦dr_text_139⟧");
			}
			string value = text;
			Color color;
			if (flag2)
			{
				color = Gold;
			}
			else
			{
				color = ((flag & flag3) ? Violet : Pale);
			}
			Text(value, 249f, y, 16, color, 185f, 30f, TextAnchor.MiddleCenter);
		}
		Button("⟦dr_text_140⟧", 0f, -172f, 250f, () =>
		{
			client.Tab = (client.InTrial ? "run" : "gate");
			Refresh();
		}, enabled: true, 35f);
	}

	private void Levels()
	{
		RunState run = client.Run;
		if (run == null)
		{
			return;
		}
		Text(StageCatalog.Stages[selectedStage].NameRu, 0f, 151f, 24, Gold, 690f, 42f, TextAnchor.MiddleCenter);
		Text("⟦dr_levels_explain⟧", 0f, 94f, 17, Pale, 690f, 58f, TextAnchor.MiddleCenter);
		for (int i = 1; i <= 10; i++)
		{
			int level = i;
			bool flag = ExpeditionTravel.CanSelect(run, selectedStage, level);
			string value = level + ((Expedition.Progress(selectedStage, level) <= run.HighestClearedProgress) ? " ✓" : "");
			Button(value, -256 + (i - 1) % 5 * 128, 20 - (i - 1) / 5 * 61, 112f, () =>
			{
				client.SelectLevel(selectedStage, level);
			}, flag && client.BetweenLevels && !client.TransferBusy && run.LootSettled, 45f);
		}
		Text(client.BetweenLevels ? "⟦dr_travel_party⟧" : "⟦dr_travel_combat⟧", 0f, -100f, 16, Violet, 690f, 42f, TextAnchor.MiddleCenter);
		Button("⟦dr_text_140⟧", 0f, -165f, 250f, () =>
		{
			client.Tab = "stages";
			Refresh();
		});
	}

	private void DifficultyMenu()
	{
		if (client.Run == null)
		{
			return;
		}
		Text("⟦dr_difficulty_title⟧", 0f, 150f, 25, Gold, 690f, 42f, TextAnchor.MiddleCenter);
		Text("⟦dr_difficulty_explain⟧", 0f, 70f, 17, Pale, 680f, 100f, TextAnchor.MiddleCenter);
		for (int i = 0; i < 3; i++)
		{
			Difficulty difficulty = (Difficulty)i;
			Button(DifficultyName(difficulty) + ((client.Run.Difficulty == difficulty) ? " ✓" : ""), -225 + 225 * i, -24f, 210f, () =>
			{
				client.ChangeDifficulty(difficulty);
			}, client.InTrial && client.Own != null && !client.Own.Dead);
		}
		Button("⟦dr_text_140⟧", 0f, -165f, 250f, () =>
		{
			client.Tab = "run";
			Refresh();
		});
	}

	private void Recover()
	{
		Text("⟦dr_text_141⟧", 0f, 163f, 22, Pale, 700f, 42f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_142⟧", 0f, 122f, 17, Violet, 700f, 35f, TextAnchor.MiddleCenter);
		SavedRunRow[] array = client.Recoverable.Skip(client.Page * 6).Take(6).ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			SavedRunRow row = array[i];
			Text(StageCatalog.Stages[row.Stage].NameRu + " · " + row.Level + "/10 · " + DifficultyName(row.Difficulty), -87f, 65 - i * 36, 17, Pale, 465f, 32f);
			Button("⟦dr_text_143⟧", 255f, 65 - i * 36, 170f, () =>
			{
				client.RecoverGate(row.Id);
			}, enabled: true, 31f);
		}
		Button("‹", -235f, -172f, 60f, () =>
		{
			client.Page--;
			Refresh();
		}, client.Page > 0, 34f);
		Button("›", -145f, -172f, 60f, () =>
		{
			client.Page++;
			Refresh();
		}, (client.Page + 1) * 6 < client.Recoverable.Count, 34f);
		Button("⟦dr_text_140⟧", 195f, -172f, 240f, () =>
		{
			client.Tab = "gate";
			Refresh();
		}, enabled: true, 34f);
	}

	private void CompleteLevel()
	{
		RunState run = client.Run;
		if (run != null)
		{
			Text("⟦dr_text_144⟧" + run.Level + "⟦dr_text_145⟧", 0f, 151f, 26, Gold, 690f, 45f, TextAnchor.MiddleCenter);
			Text(StageCatalog.Stages[run.Stage].NameRu + " · " + DifficultyName(run.Difficulty), 0f, 101f, 19, Violet, 650f, 38f, TextAnchor.MiddleCenter);
			Button("⟦dr_report⟧", -170f, 30f, 300f, () =>
			{
				client.Tab = "battle_report";
				Refresh();
			});
			Button("⟦dr_perks⟧", 170f, 30f, 300f, () =>
			{
				client.Tab = "perks";
				Refresh();
			});
			Button(client.QuickDepositActive ? "⟦dr_text_147⟧" : "⟦dr_text_148⟧", -179f, -65f, 300f, client.DepositLoot, !client.TransferBusy);
			Button((run.Level == 10) ? "⟦dr_text_149⟧" : "⟦dr_text_150⟧", 179f, -65f, 300f, () =>
			{
				client.Bank(run.Level == 10);
			});
			Button("⟦dr_text_151⟧", -260f, -131f, 150f, () =>
			{
				client.Station("repair");
			}, client.AtService("repair"));
			Button("⟦dr_text_152⟧", 0f, -131f, 240f, client.Close);
			Button("⟦dr_text_153⟧", 260f, -131f, 150f, () =>
			{
				client.Station("exit");
			});
			Button("⟦dr_levels_select⟧", -170f, -172f, 290f, () =>
			{
				client.Tab = "stages";
				Refresh();
			}, enabled: true, 30f);
			Button("⟦dr_difficulty_title⟧", 170f, -172f, 290f, () =>
			{
				client.Tab = "difficulty";
				Refresh();
			}, enabled: true, 30f);
		}
	}

	private void Run()
	{
		RunState run = client.Run;
		if (run == null)
		{
			Text("⟦dr_text_154⟧", 0f, 70f, 20, Pale, 660f, 80f, TextAnchor.MiddleCenter);
			return;
		}
		Text(StageCatalog.Stages[run.Stage].NameRu + "⟦dr_text_124⟧" + run.Level + "⟦dr_text_155⟧", 0f, 160f, 22, Pale, 680f, 42f, TextAnchor.MiddleCenter);
		string text;
		if (Expedition.Objective(run.Level) == ObjectiveKind.Defend)
		{
			text = "⟦dr_text_156⟧";
		}
		else
		{
			text = ((run.Level == 10) ? "⟦dr_text_157⟧" : "⟦dr_text_158⟧");
		}
		Text(text + " · " + DifficultyName(run.Difficulty), 0f, 113f, 18, Violet, 680f, 40f, TextAnchor.MiddleCenter);
		rosterPage = Math.Max(0, Math.Min(rosterPage, Math.Max(0, (run.Members.Count - 1) / 6)));
		string value = string.Join("\n", from m in run.Members.Skip(rosterPage * 6).Take(6)
			select Safe(m.Name) + "  ·  " + ((!m.Connected) ? "⟦dr_text_159⟧" : ((!m.Present) ? "⟦dr_text_160⟧" : (m.Dead ? "⟦dr_text_161⟧" : (m.Ready ? "⟦dr_text_162⟧" : "⟦dr_text_163⟧")))));
		Text(value, -97f, 22f, 16, Pale, 460f, 126f, TextAnchor.UpperLeft);
		if (run.Members.Count > 6)
		{
			Button("‹", -315f, -73f, 32f, () =>
			{
				rosterPage--;
				Refresh();
			}, rosterPage > 0, 28f);
			Button("›", -205f, -73f, 32f, () =>
			{
				rosterPage++;
				Refresh();
			}, (rosterPage + 1) * 6 < run.Members.Count, 28f);
			Text((rosterPage + 1).ToString(), -260f, -73f, 15, Pale, 60f, 28f, TextAnchor.MiddleCenter);
		}
		Button("⟦dr_text_128⟧", 265f, 53f, 150f, () =>
		{
			client.Tab = "stages";
			Refresh();
		}, enabled: true, 32f);
		Button("⟦dr_report⟧", 265f, 93f, 170f, () =>
		{
			client.Tab = "battle_report";
			Refresh();
		}, run.Report != null, 30f);
		Button("⟦dr_perks⟧", 265f, -88f, 170f, () =>
		{
			client.Tab = "perks";
			Refresh();
		}, client.BetweenLevels, 30f);
		Button("⟦dr_difficulty_title⟧", 265f, -48f, 170f, () =>
		{
			client.Tab = "difficulty";
			Refresh();
		}, client.InTrial, 30f);
		Text(run.WarehouseLocked ? ("⟦dr_text_164⟧" + run.LockLevel) : "⟦dr_text_165⟧", 253f, 0f, 15, run.WarehouseLocked ? Gold : Violet, 195f, 65f, TextAnchor.MiddleCenter);
		bool flag = client.BetweenLevels && client.Own != null && !client.Own.Dead;
		if (!run.HasCheckpoint || !client.ArenaReady)
		{
			Text((run.ArenaStatus.Length > 0) ? run.ArenaStatus : "⟦dr_text_110⟧", 0f, -73f, 17, Pale, 660f, 65f, TextAnchor.MiddleCenter);
			if (run.ArenaStatus == "⟦dr_text_078⟧" && !run.HasCheckpoint)
			{
				Button("⟦dr_arena_search_retry⟧", -160f, -139f, 300f, () =>
				{
					client.Send("retry_arena");
				}, flag);
				Button("⟦dr_text_166⟧", 160f, -139f, 300f, () =>
				{
					client.Send("leave");
				}, flag);
			}
			else
			{
				Button("⟦dr_text_166⟧", 0f, -139f, 300f, () =>
				{
					client.Send("leave");
				}, flag && !run.HasCheckpoint);
			}
			return;
		}
		if (run.Phase == RunPhase.Ready || run.Phase == RunPhase.Failed)
		{
			Text("⟦dr_text_167⟧", 0f, -85f, 17, Gold, 660f, 35f, TextAnchor.MiddleCenter);
		}
		else if (run.Phase == RunPhase.Intermission)
		{
			Text("⟦dr_text_168⟧", 0f, -85f, 17, Gold, 660f, 35f, TextAnchor.MiddleCenter);
		}
		else if (run.Phase == RunPhase.Complete)
		{
			Text("⟦dr_text_169⟧", 0f, -73f, 22, Gold, 660f, 44f, TextAnchor.MiddleCenter);
		}
		Button("⟦dr_text_170⟧", -260f, -139f, 150f, () =>
		{
			client.Bank();
		}, flag);
		Button("⟦dr_text_171⟧", -90f, -139f, 165f, () =>
		{
			client.Bank(rewards: true);
		}, flag);
		Button("⟦dr_text_151⟧", 90f, -139f, 150f, () =>
		{
			client.Station("repair");
		}, flag && client.AtService("repair"));
		Button("⟦dr_text_172⟧", 260f, -139f, 150f, () =>
		{
			client.Station("exit");
		}, flag && client.AtService("repair"));
	}

	private void Bank()
	{
		bool rewards = client.Tab == "rewards";
		Text(rewards ? "⟦dr_text_173⟧" : "⟦dr_text_174⟧", 0f, 163f, 22, Pale, 700f, 42f, TextAnchor.MiddleCenter);
		bool flag = !rewards && client.Run != null && client.Run.WarehouseLocked;
		if (!rewards)
		{
			QuickDepositAction();
		}
		for (int i = 0; i < client.Rows.Count; i++)
		{
			BankRow row = client.Rows[i];
			float y = 85 - i * 29;
			Text(Localization.instance.Localize(row.Name) + " ×" + row.Quantity, -76f, y, 17, Pale, 500f, 28f);
			Button(row.Reserved ? "⟦dr_text_175⟧" : "⟦dr_text_176⟧", 262f, y, 140f, () =>
			{
				client.Withdraw(row);
			}, !row.Reserved && !flag && !client.TransferBusy, 27f);
		}
		if (client.Rows.Count == 0)
		{
			Text("⟦dr_text_177⟧", 0f, 20f, 18, Pale, 650f, 50f, TextAnchor.MiddleCenter);
		}
		if (!rewards)
		{
			Text(flag ? ("⟦dr_text_027⟧" + (client.Run.LockStage + 1) + "⟦dr_text_028⟧" + client.Run.LockLevel + "⟦dr_text_178⟧") : "⟦dr_text_179⟧", 0f, -139f, 13, flag ? Gold : Pale, 710f, 22f, TextAnchor.MiddleCenter);
		}
		Button("‹", -310f, -165f, 45f, () =>
		{
			client.Bank(rewards, client.Page - 1);
		}, client.Page > 0, 32f);
		Text(client.Page + 1 + " / " + Math.Max(1, (client.TotalRows + 7) / 8), -244f, -165f, 15, Pale, 75f, 30f, TextAnchor.MiddleCenter);
		Button("›", -175f, -165f, 45f, () =>
		{
			client.Bank(rewards, client.Page + 1);
		}, (client.Page + 1) * 8 < client.TotalRows, 32f);
		if (!rewards)
		{
			Button("⟦dr_text_180⟧", 18f, -165f, 255f, () =>
			{
				client.Tab = "deposit";
				client.Page = 0;
				Refresh();
			}, enabled: true, 34f);
		}
		Button("⟦dr_text_026⟧", 263f, -165f, 185f, () =>
		{
			client.Tab = "run";
			Refresh();
		}, enabled: true, 34f);
	}

	private void Deposit()
	{
		Text("⟦dr_text_181⟧", 0f, 163f, 22, Pale, 700f, 42f, TextAnchor.MiddleCenter);
		if (!Player.m_localPlayer)
		{
			return;
		}
		var array = InventoryCompatibility.GetInventories(Player.m_localPlayer).SelectMany((Inventory inventory) => from item in inventory.GetAllItems()
			where !item.m_equipped && !RiftAssets.IsGateKey(item)
			select new
			{
				Inventory = inventory,
				Item = item
			}).ToArray();
		client.Page = Math.Max(0, Math.Min(client.Page, Math.Max(0, (array.Length - 1) / 8)));
		QuickDepositAction();
		var array2 = array.Skip(client.Page * 8).Take(8).ToArray();
		for (int num = 0; num < array2.Length; num++)
		{
			var entry = array2[num];
			float y = 85 - num * 29;
			Text(Localization.instance.Localize(entry.Item.m_shared.m_name) + " ×" + entry.Item.m_stack, -75f, y, 17, Pale, 490f, 29f);
			Button("⟦dr_text_182⟧", 265f, y, 140f, () =>
			{
				client.Deposit(entry.Inventory, entry.Item);
			}, !client.TransferBusy, 27f);
		}
		if (array.Length == 0)
		{
			Text("⟦dr_text_183⟧", 0f, 20f, 18, Pale, 650f, 50f, TextAnchor.MiddleCenter);
		}
		Text("⟦dr_text_184⟧", 0f, -139f, 13, Pale, 710f, 22f, TextAnchor.MiddleCenter);
		Button("‹", -300f, -165f, 45f, () =>
		{
			client.Page--;
			Refresh();
		}, client.Page > 0, 34f);
		Text(client.Page + 1 + " / " + Math.Max(1, (array.Length + 7) / 8), -210f, -165f, 16, Pale, 90f, 30f, TextAnchor.MiddleCenter);
		Button("›", -120f, -165f, 45f, () =>
		{
			client.Page++;
			Refresh();
		}, (client.Page + 1) * 8 < array.Length, 34f);
		Button("⟦dr_text_185⟧", 150f, -165f, 300f, () =>
		{
			client.Bank();
		}, enabled: true, 34f);
	}

	private void QuickDepositAction()
	{
		int num = ((!client.QuickDepositActive) ? QuickLoot.Candidates(Player.m_localPlayer).Length : 0);
		Button(client.QuickDepositActive ? client.QuickDepositProgress : ("⟦dr_text_186⟧" + num + ")"), -151f, 123f, 380f, client.DepositLoot, !client.TransferBusy && client.BetweenLevels && client.Own != null && !client.Own.Dead && num > 0, 32f);
		if (client.QuickDepositActive)
		{
			Button("⟦dr_text_187⟧", 225f, 123f, 225f, client.StopQuickDeposit, enabled: true, 32f);
		}
		else
		{
			Text("⟦dr_text_188⟧", 218f, 123f, 15, Violet, 255f, 32f, TextAnchor.MiddleCenter);
		}
	}

	private void Exit()
	{
		Text("⟦dr_text_189⟧", 0f, 135f, 24, Pale, 650f, 50f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_190⟧", 0f, 45f, 19, Pale, 620f, 125f, TextAnchor.MiddleCenter);
		Button("⟦dr_text_191⟧", -190f, -90f, 280f, () =>
		{
			client.Bank();
		});
		Button("⟦dr_text_192⟧", 190f, -90f, 280f, () =>
		{
			client.Send("leave");
		});
	}

	private void Text(string value, float x, float y, int size, Color color, float width, float height, TextAnchor align = TextAnchor.MiddleLeft)
	{
		Text component = GUIManager.Instance.CreateText(RiftLocalization.Text(value), panel.transform, Center, Center, new Vector2(x, y), GUIManager.Instance.AveriaSerifBold, size, color, outline: false, Color.black, width, height, addContentSizeFitter: false).GetComponent<Text>();
		component.alignment = align;
		component.raycastTarget = false;
	}

	private void Button(string value, float x, float y, float width, Action action, bool enabled = true, float height = 40f)
	{
		Button component = GUIManager.Instance.CreateButton(RiftLocalization.Text(value), panel.transform, Center, Center, new Vector2(x, y), width, height).GetComponent<Button>();
		component.interactable = enabled;
		component.onClick.AddListener(() =>
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				client.Notice = ex.Message;
				Refresh();
				Plugin.Instance.Fail(ex);
			}
		});
	}

	private void RemovePanel()
	{
		if ((bool)panel)
		{
			panel.SetActive(value: false);
			UnityEngine.Object.Destroy(panel);
		}
		panel = null;
	}

	public void Close()
	{
		RemovePanel();
		if (inputBlocked)
		{
			GUIManager.BlockInput(state: false);
			inputBlocked = false;
		}
		dirty = false;
	}

	public void Destroy()
	{
		Close();
		if ((bool)hud)
		{
			UnityEngine.Object.Destroy(hud);
		}
		hud = null;
		hudText = null;
	}

	private static string Safe(string value)
	{
		return value.Replace("<", "").Replace(">", "");
	}

	private static string DifficultyName(Difficulty difficulty)
	{
		return difficulty switch
		{
			Difficulty.Infernal => "⟦dr_text_121⟧",
			Difficulty.Easy => "⟦dr_text_119⟧",
			_ => "⟦dr_text_120⟧",
		};
	}

	private void DrawWarehouse()
	{
		bool rewards = client.Tab == "rewards";
		panel = GUIManager.Instance.CreateWoodpanel(GUIManager.CustomGUIFront.transform, Center, Center, Vector2.zero, 960f, 650f);
		selectedTransfer = null;
		Text(rewards ? "⟦dr_text_015⟧" : "⟦dr_text_016⟧", 0f, 281f, 28, Gold, 820f, 42f, TextAnchor.MiddleCenter);
		Button("×", 430f, 281f, 40f, client.Close);
		Text("⟦dr_text_017⟧", -243f, 230f, 20, Pale, 410f, 30f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_018⟧", 243f, 230f, 20, Pale, 410f, 30f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_019⟧" + client.TotalRows + (rewards ? "" : "⟦dr_text_020⟧"), -243f, 203f, 14, Gold, 410f, 25f, TextAnchor.MiddleCenter);
		Text("⟦dr_text_021⟧", 243f, 203f, 14, Pale, 410f, 25f, TextAnchor.MiddleCenter);
		RectTransform rectTransform = WarehouseArea("warehouse", -245f);
		RectTransform rectTransform2 = WarehouseArea("carried", 245f);
		bool locked = !rewards && client.Run.WarehouseLocked;
		string text = client.Run.Id + ":" + rewards + ":" + client.Page;
		if (cachePage != text)
		{
			bankItemCache.Clear();
			cachePage = text;
		}
		HashSet<string> visibleIds = new HashSet<string>(client.Rows.Select((BankRow x) => x.Id));
		string[] array = bankItemCache.Keys.Where((string x) => !visibleIds.Contains(x)).ToArray();
		foreach (string key in array)
		{
			bankItemCache.Remove(key);
		}
		for (int num2 = 0; num2 < 48; num2++)
		{
			BankRow bankRow = ((num2 < client.Rows.Count) ? client.Rows[num2] : null);
			ItemDrop.ItemData value = null;
			if (bankRow != null)
			{
				if (!bankItemCache.TryGetValue(bankRow.Id, out value))
				{
					try
					{
						value = ((bankRow.Item == null) ? null : NativeItems.Decode(bankRow.Item));
					}
					catch (Exception error)
					{
						Plugin.Instance.Fail(error);
					}
					if (value != null)
					{
						bankItemCache[bankRow.Id] = value;
					}
				}
				if (value == null)
				{
					GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(bankRow.Prefab);
					value = ((!itemPrefab) ? null : itemPrefab.GetComponent<ItemDrop>()?.m_itemData);
				}
			}
			BankRow captured = bankRow;
			MakeWarehouseCell(rectTransform, num2, value, bankRow?.Quantity ?? 0, (bankRow == null) ? null : ((Action)(() =>
			{
				client.Withdraw(captured);
			})), () => captured != null && !captured.Reserved && !locked && !client.TransferBusy, rectTransform2, bankRow?.Reserved ?? false, bankRow?.Name);
		}
		List<CarriedCell> list = new List<CarriedCell>();
		if ((bool)Player.m_localPlayer)
		{
			Inventory[] inventories = InventoryCompatibility.GetInventories(Player.m_localPlayer);
			foreach (Inventory inventory in inventories)
			{
				Dictionary<Vector2i, ItemDrop.ItemData> dictionary = (from x in inventory.GetAllItems()
					group x by x.m_gridPos).ToDictionary((IGrouping<Vector2i, ItemDrop.ItemData> g) => g.Key, (IGrouping<Vector2i, ItemDrop.ItemData> g) => g.First());
				for (int num3 = 0; num3 < inventory.GetHeight(); num3++)
				{
					for (int num4 = 0; num4 < inventory.GetWidth(); num4++)
					{
						dictionary.TryGetValue(new Vector2i(num4, num3), out var value2);
						list.Add(new CarriedCell
						{
							Inventory = inventory,
							Item = value2
						});
					}
				}
			}
		}
		carriedPage = Mathf.Clamp(carriedPage, 0, Math.Max(0, (list.Count - 1) / 48));
		for (int num5 = 0; num5 < 48; num5++)
		{
			CarriedCell entry = list.Skip(carriedPage * 48 + num5).FirstOrDefault();
			ItemDrop.ItemData item = entry?.Item;
			MakeWarehouseCell(rectTransform2, num5, item, item?.m_stack ?? 0, ((item == null) | rewards) ? null : ((Action)(() =>
			{
				client.Deposit(entry.Inventory, entry.Item);
			})), () => !rewards && item != null && !item.m_equipped && !RiftAssets.IsGateKey(item) && !client.TransferBusy, rectTransform, reserved: false, null);
		}
		AddWarehouseScroll(rectTransform, client.Page, client.TotalRows, (int page) =>
		{
			client.Bank(rewards, page, open: false);
		});
		AddWarehouseScroll(rectTransform2, carriedPage, list.Count, (int page) =>
		{
			carriedPage = page;
			Refresh();
		});
		itemDetails = GUIManager.Instance.CreateText(RiftLocalization.Text("⟦dr_text_022⟧"), panel.transform, Center, Center, new Vector2(0f, -163f), GUIManager.Instance.AveriaSerifBold, 15, Pale, outline: false, Color.black, 870f, 78f, addContentSizeFitter: false).GetComponent<Text>();
		itemDetails.alignment = TextAnchor.MiddleCenter;
		itemDetails.raycastTarget = false;
		Button("⟦dr_text_023⟧", 0f, -228f, 280f, () =>
		{
			selectedTransfer?.Invoke();
		});
		if (!rewards)
		{
			Button(client.QuickDepositActive ? "⟦dr_text_024⟧" : "⟦dr_text_025⟧", -305f, -228f, 270f, () =>
			{
				if (client.QuickDepositActive)
				{
					client.StopQuickDeposit();
				}
				else
				{
					client.DepositLoot();
				}
			}, client.QuickDepositActive || !client.TransferBusy);
		}
		Button("⟦dr_text_026⟧", 305f, -228f, 270f, () =>
		{
			client.Tab = "run";
			Refresh();
		});
		string text2 = (client.QuickDepositActive ? client.QuickDepositProgress : client.Notice);
		if (locked)
		{
			text2 = "⟦dr_text_027⟧" + (client.Run.LockStage + 1) + "⟦dr_text_028⟧" + client.Run.LockLevel + "⟦dr_text_029⟧" + text2;
		}
		warehouseStatus = GUIManager.Instance.CreateText(RiftLocalization.Text(text2), panel.transform, Center, Center, new Vector2(0f, -284f), GUIManager.Instance.AveriaSerifBold, 14, Gold, outline: false, Color.black, 880f, 65f, addContentSizeFitter: false).GetComponent<Text>();
		warehouseStatus.alignment = TextAnchor.MiddleCenter;
		warehouseStatus.raycastTarget = false;
	}

	private RectTransform WarehouseArea(string name, float x)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(panel.transform, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = Center);
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = new Vector2(x, 30f);
		rectTransform.sizeDelta = new Vector2(400f, 300f);
		gameObject.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.03f, 0.75f);
		return rectTransform;
	}

	private void MakeWarehouseCell(RectTransform parent, int index, ItemDrop.ItemData item, int count, Action transfer, Func<bool> allowed, RectTransform destination, bool reserved, string fallbackName)
	{
		GameObject gameObject = new GameObject("slot", typeof(RectTransform), typeof(Image), typeof(WarehouseCell));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = Center);
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = new Vector2(-175 + index % 8 * 50, 125 - index / 8 * 50);
		rectTransform.sizeDelta = new Vector2(46f, 46f);
		gameObject.GetComponent<Image>().color = new Color(0.28f, 0.24f, 0.18f, 0.9f);
		if (item == null && count == 0)
		{
			return;
		}
		Sprite sprite = item?.GetIcon();
		if ((bool)sprite)
		{
			GameObject gameObject2 = new GameObject("icon", typeof(RectTransform), typeof(Image));
			gameObject2.transform.SetParent(rectTransform, worldPositionStays: false);
			((RectTransform)gameObject2.transform).sizeDelta = new Vector2(40f, 40f);
			Image component = gameObject2.GetComponent<Image>();
			component.sprite = sprite;
			component.preserveAspect = true;
			component.raycastTarget = false;
			component.color = (reserved ? new Color(1f, 1f, 1f, 0.4f) : Color.white);
		}
		Text component2 = GUIManager.Instance.CreateText(reserved ? "…" : count.ToString(), rectTransform, Center, Center, new Vector2(0f, -13f), GUIManager.Instance.AveriaSerifBold, 14, Color.white, outline: true, Color.black, 42f, 18f, addContentSizeFitter: false).GetComponent<Text>();
		component2.alignment = TextAnchor.MiddleRight;
		component2.raycastTarget = false;
		string text = Localization.instance.Localize(item?.m_shared.m_name ?? fallbackName ?? "⟦dr_text_030⟧");
		string description = text + " ×" + count + ((item == null) ? "" : ("⟦dr_text_031⟧" + item.m_quality));
		if (item != null)
		{
			description = description + "\n" + Localization.instance.Localize(item.m_shared.m_description);
		}
		WarehouseCell handler = gameObject.GetComponent<WarehouseCell>();
		handler.Icon = sprite;
		handler.Destination = destination;
		handler.Allowed = allowed;
		handler.Transfer = () =>
		{
			try
			{
				transfer?.Invoke();
				Refresh();
			}
			catch (Exception ex)
			{
				client.Notice = ex.Message;
				Refresh();
			}
		};
		handler.Hover = () =>
		{
			if ((bool)itemDetails)
			{
				itemDetails.text = RiftLocalization.Text(description);
			}
		};
		handler.Select = () =>
		{
			selectedTransfer = () =>
			{
				if (allowed())
				{
					handler.Transfer();
				}
			};
			handler.Hover();
		};
	}

	private void AddWarehouseScroll(RectTransform area, int page, int count, Action<int> changed)
	{
		int pages = Math.Max(1, (count + 48 - 1) / 48);
		area.gameObject.AddComponent<WarehouseScroll>().Change = (int delta) =>
		{
			changed(Mathf.Clamp(page + delta, 0, pages - 1));
		};
		if (pages > 1)
		{
			GameObject gameObject = new GameObject("scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
			gameObject.transform.SetParent(area, worldPositionStays: false);
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.anchoredPosition = new Vector2(210f, 0f);
			rectTransform.sizeDelta = new Vector2(12f, 300f);
			gameObject.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.04f, 0.9f);
			GameObject gameObject2 = new GameObject("thumb", typeof(RectTransform), typeof(Image));
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			((RectTransform)gameObject2.transform).sizeDelta = Vector2.zero;
			Image component = gameObject2.GetComponent<Image>();
			component.color = Gold;
			Scrollbar component2 = gameObject.GetComponent<Scrollbar>();
			component2.handleRect = (RectTransform)gameObject2.transform;
			component2.targetGraphic = component;
			component2.direction = Scrollbar.Direction.TopToBottom;
			component2.size = 1f / (float)pages;
			component2.numberOfSteps = pages;
			component2.value = (float)page / (float)(pages - 1);
			component2.onValueChanged.AddListener((float value) =>
			{
				changed(Mathf.RoundToInt(value * (float)(pages - 1)));
			});
		}
	}
}
