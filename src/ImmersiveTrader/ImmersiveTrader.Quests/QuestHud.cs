using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using ImmersiveTrader.Models;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class QuestHud
{
	private sealed class Part
	{
		public RectTransform Box;

		public readonly List<Text> Entries = new List<Text>();

		public readonly List<Giver> Givers = new List<Giver>();
	}

	private sealed class Giver
	{
		public RectTransform Box;

		public Image Emblem;

		public Text Name;
	}

	private static GameObject root;

	private static RectTransform rect;

	private const float GiverH = 28f;

	private const float GiverSide = 26f;

	private static readonly Dictionary<string, Sprite> emblems = new Dictionary<string, Sprite>();

	private static Part questPart;

	private static Part taskPart;

	private static Part contractPart;

	private const float HudWidth = 340f;

	private const float IconSide = 38f;

	private const float HeadH = 34f;

	private const float LineW = 260f;

	private const float LineThick = 3f;

	private const float BodyTop = 45f;

	private const float EntryGap = 6f;

	private const float PartGap = 10f;

	private const string HiddenKey = "it.hud.hidden.";

	private static ConfigEntry<float> offsetX;

	private static ConfigEntry<float> offsetY;

	private const int HudOrder = 401;

	internal static void Bind(ConfigFile cfg)
	{
		offsetX = cfg.Bind("Visual", "HUD Position - HudOffsetX", -30f, new ConfigDescription("Horizontal adjustment of the quest objective tracker. The tracker sits under the minimap wherever the minimap is (other interface mods move and resize it); the default -30 means no adjustment, other values move it sideways from there.", null, ConfigLayout.Attr(50)));
		offsetY = cfg.Bind("Visual", "HUD Position - HudOffsetY", -290f, new ConfigDescription("Vertical adjustment of the quest objective tracker (negative is down). The tracker sits under the minimap wherever the minimap is; the default -290 means no adjustment, other values move it up or down from there. Without a minimap on screen these two values are the distance from the top-right corner.", null, ConfigLayout.Attr(49)));
	}

	private static bool builtChinese;

	private static void Ensure()
	{
		if (root && builtChinese != Tr.Chinese)
		{
			UnityEngine.Object.Destroy(root);
			root = null;
		}
		if (!root)
		{
			GameObject gameObject = ((GUIManager.CustomGUIFront != null) ? GUIManager.CustomGUIFront : GUIManager.CustomGUIBack);
			if (!(gameObject == null))
			{
				Vector2 vector = new Vector2(1f, 1f);
				RectTransform rectTransform = QuestUi.Rect("IT_QuestHud", gameObject.transform, vector, vector, new Vector2(offsetX.Value, offsetY.Value), new Vector2(340f, 260f));
				builtChinese = Tr.Chinese;
				root = rectTransform.gameObject;
				rect = rectTransform;
				SortUnderWindows();
				ImmersiveTrader.Plugin.Log.Check("Quest tracker: made on the " + ((gameObject == GUIManager.CustomGUIFront) ? "front" : "back") + " layer with its own canvas, order " + 401 + ".");
				questPart = NewPart("Quest", Tr.T("Quest"), QuestWindow.QuestTabIcon());
				taskPart = NewPart("Tasks", Tr.T("Tasks"), QuestWindow.TabIcon("TabHunting"));
				contractPart = NewPart("Contracts", Tr.T("Contracts"), QuestWindow.TabIcon("TabContracts"));
			}
		}
	}

	private static Part NewPart(string name, string heading, Sprite picture)
	{
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect(name, rect, vector, vector, Vector2.zero, new Vector2(340f, 45f));
		float num = 0f;
		if ((bool)picture)
		{
			Image image = QuestUi.Box("Icon", rectTransform, vector, vector, new Vector2(-5f, 2f), new Vector2(38f, 38f), QuestUi.Orange);
			image.sprite = picture;
			image.preserveAspect = true;
			image.raycastTarget = false;
			Outline outline = image.gameObject.AddComponent<Outline>();
			outline.effectColor = Color.black;
			outline.effectDistance = new Vector2(1f, -1f);
			num = 36f;
		}
		Text text = QuestUi.Label("Heading", rectTransform, vector, vector, new Vector2(num, 0f), new Vector2(340f - num, 34f), 23, QuestUi.Orange, TextAnchor.MiddleLeft, outline: true);
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.text = heading;
		QuestUi.Box("Line", rectTransform, vector, vector, new Vector2(0f, -37f), new Vector2(260f, 3f), QuestUi.Orange).raycastTarget = false;
		rectTransform.gameObject.SetActive(value: false);
		return new Part
		{
			Box = rectTransform
		};
	}

	private static float Fill(Part part, List<(string trader, string text)> entries, float y)
	{
		part.Box.gameObject.SetActive(entries.Count > 0);
		if (entries.Count == 0)
		{
			return y;
		}
		part.Box.anchoredPosition = new Vector2(0f, 0f - y);
		Vector2 vector = new Vector2(0f, 1f);
		float num = 45f;
		List<(string, string)> list = entries.OrderBy(((string trader, string text) e) => TraderOrder(e.trader)).ToList();
		string text = null;
		int num2 = 0;
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			if (list[num3].Item1 != null && list[num3].Item1 != text)
			{
				if (num3 > 0)
				{
					num += 4f;
				}
				text = list[num3].Item1;
				if (num2 == part.Givers.Count)
				{
					part.Givers.Add(NewGiver(part.Box));
				}
				ShowGiver(part.Givers[num2++], text, num);
				num += 28f;
			}
			if (num3 == part.Entries.Count)
			{
				Text text2 = QuestUi.Label("Entry", part.Box, vector, vector, Vector2.zero, new Vector2(340f, 20f), 17, QuestUi.HudBeige, TextAnchor.UpperLeft, outline: true);
				text2.verticalOverflow = VerticalWrapMode.Overflow;
				part.Entries.Add(text2);
			}
			Text text3 = part.Entries[num3];
			text3.gameObject.SetActive(value: true);
			text3.text = list[num3].Item2.TrimEnd('\n');
			float preferredHeight = text3.preferredHeight;
			text3.rectTransform.sizeDelta = new Vector2(340f, preferredHeight);
			text3.rectTransform.anchoredPosition = new Vector2(0f, 0f - num);
			num += preferredHeight + ((num3 + 1 < list.Count) ? 6f : 0f);
		}
		for (int num4 = list.Count; num4 < part.Entries.Count; num4++)
		{
			part.Entries[num4].gameObject.SetActive(value: false);
		}
		for (int num5 = num2; num5 < part.Givers.Count; num5++)
		{
			part.Givers[num5].Box.gameObject.SetActive(value: false);
		}
		part.Box.sizeDelta = new Vector2(340f, num);
		return y + num + 10f;
	}

	private static int TraderOrder(string id)
	{
		if (id == null)
		{
			return 0;
		}
		int num = 0;
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (trader.Id == id)
			{
				return num;
			}
			num++;
		}
		return num;
	}

	private static Giver NewGiver(RectTransform box)
	{
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Giver", box, vector, vector, Vector2.zero, new Vector2(340f, 28f));
		Image image = QuestUi.Box("Emblem", rectTransform, vector, vector, new Vector2(0f, -1f), new Vector2(26f, 26f), Color.white);
		image.preserveAspect = true;
		image.raycastTarget = false;
		Outline outline = image.gameObject.AddComponent<Outline>();
		outline.effectColor = Color.black;
		outline.effectDistance = new Vector2(1f, -1f);
		Text text = QuestUi.Label("Name", rectTransform, vector, vector, new Vector2(30f, 0f), new Vector2(310f, 28f), 18, QuestUi.Orange, TextAnchor.MiddleLeft, outline: true);
		text.verticalOverflow = VerticalWrapMode.Overflow;
		return new Giver
		{
			Box = rectTransform,
			Emblem = image,
			Name = text
		};
	}

	private static void ShowGiver(Giver g, string id, float at)
	{
		g.Box.gameObject.SetActive(value: true);
		g.Box.anchoredPosition = new Vector2(0f, 0f - at);
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id);
		g.Name.text = ((traderDefinition != null) ? Tr.T(traderDefinition.Name) : id);
		Sprite sprite = Emblem((traderDefinition != null) ? traderDefinition.BiomeTier : (-1));
		g.Emblem.sprite = sprite;
		g.Emblem.enabled = sprite != null;
		g.Name.rectTransform.anchoredPosition = new Vector2((sprite != null) ? 30f : 0f, 0f);
	}

	private static Sprite Emblem(int tier)
	{
		if (tier < 0 || tier >= ShipUpgrades.Biomes.Length)
		{
			return null;
		}
		string text = ShipUpgrades.Biomes[tier];
		if (!emblems.TryGetValue(text, out Sprite value) || !value)
		{
			value = (emblems[text] = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.ShipEmblems." + text + ".png", "IT_HudEmblem_" + text, TextureWrapMode.Clamp));
		}
		return value;
	}

	internal static bool Hidden(Player player, string key)
	{
		if ((bool)player)
		{
			return player.m_customData.ContainsKey("it.hud.hidden." + key);
		}
		return false;
	}

	internal static void ToggleHidden(Player player, string key)
	{
		if ((bool)player && !player.m_customData.Remove("it.hud.hidden." + key))
		{
			player.m_customData["it.hud.hidden." + key] = "1";
		}
	}

	internal static string TaskKey(ItemDrop.ItemData scroll)
	{
		string authorityToken = ContractMetadata.GetAuthorityToken(scroll);
		if (!string.IsNullOrEmpty(authorityToken))
		{
			return authorityToken;
		}
		ContractMetadata.TryRead(scroll, out string contractId, out string traderId, out int _);
		ContractMetadata.TryGetIssuedAt(scroll, out var seconds);
		return contractId + "|" + traderId + "|" + seconds.ToString("R", CultureInfo.InvariantCulture);
	}

	internal static ItemDrop.ItemData TaskScroll(Player player, TraderActivityDefinition task)
	{
		return (from x in HeldTasks(player)
			where x.task.Id == task.Id && x.task.TraderId == task.TraderId
			select x.scroll).FirstOrDefault();
	}

	private static IEnumerable<(TraderActivityDefinition task, ItemDrop.ItemData scroll, int progress)> HeldTasks(Player player)
	{
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (ContractMetadata.TryRead(allItem, out string id, out string trader, out int progress) && ItemOwnership.IsContractOwner(allItem, player))
			{
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == id && x.TraderId == trader);
				if (traderActivityDefinition != null)
				{
					yield return (task: traderActivityDefinition, scroll: allItem, progress: progress);
				}
			}
		}
	}

	internal static bool Anything(Player player)
	{
		if ((bool)player)
		{
			if (!SeaContracts.Held(player).Any((SeaOrder o) => !Hidden(player, o.Key(player))))
			{
				return HeldTasks(player).Any(((TraderActivityDefinition task, ItemDrop.ItemData scroll, int progress) x) => !Hidden(player, TaskKey(x.scroll)));
			}
			return true;
		}
		return false;
	}

	private static List<(string trader, string text)> TaskEntries(Player player)
	{
		List<(string, string)> list = new List<(string, string)>();
		if (!player)
		{
			return list;
		}
		string green = "<color=#" + QuestUi.Hex(QuestUi.HudGreen) + ">";
		foreach (var (traderActivityDefinition, itemData, done) in HeldTasks(player))
		{
			if (Hidden(player, TaskKey(itemData)))
			{
				continue;
			}
			StringBuilder sb = new StringBuilder();
			sb.Append("<size=19><b><color=#").Append(QuestUi.Hex(QuestUi.HudGold)).Append('>')
				.Append(traderActivityDefinition.Title)
				.Append("</color></b></size>\n");
			if (ContractTargets.IsComposite(traderActivityDefinition.TargetPrefab))
			{
				IReadOnlyList<ContractTargets.Part> readOnlyList = ContractTargets.Parts(traderActivityDefinition.TargetPrefab);
				int[] array = ContractTargets.ReadPartProgress(ContractMetadata.GetContext(itemData), readOnlyList.Count);
				for (int i = 0; i < readOnlyList.Count; i++)
				{
					Count(ContractTargetNames.DisplayName(readOnlyList[i].Prefabs[0]), array[i], readOnlyList[i].Count);
				}
			}
			else
			{
				Count(ContractTargetNames.DisplayName(traderActivityDefinition.TargetPrefab), done, ContractMetadata.GetRequiredAmount(itemData, traderActivityDefinition.RequiredAmount));
			}
			list.Add((traderActivityDefinition.TraderId, sb.ToString()));
			void Count(string what, int num, int need)
			{
				num = Mathf.Min(num, need);
				sb.Append((num >= need) ? green : "").Append("- ").Append(what)
					.Append(' ')
					.Append(num)
					.Append('/')
					.Append(need)
					.Append((num >= need) ? "</color>" : "")
					.Append('\n');
			}
		}
		return list;
	}

	internal static void Hide()
	{
		if ((bool)root)
		{
			root.SetActive(value: false);
		}
	}

	private static void Place()
	{
		if (!rect)
		{
			return;
		}
		float num = QuestUi.Scale();
		if (float.IsNaN(num) || float.IsInfinity(num) || num <= 0f)
		{
			num = 1f;
		}
		rect.localScale = Vector3.one * num;
		RectTransform parent = rect.parent as RectTransform;
		RawImage rawImage = ((Minimap.instance != null) ? Minimap.instance.m_mapImageSmall : null);
		if ((bool)parent && (bool)rawImage && rawImage.gameObject.activeInHierarchy && parent.rect.height > 1f)
		{
			try
			{
				Vector3[] array = new Vector3[4];
				rawImage.rectTransform.GetWorldCorners(array);
				Canvas componentInParent = rawImage.GetComponentInParent<Canvas>();
				Camera cam = (((bool)componentInParent && componentInParent.renderMode != RenderMode.ScreenSpaceOverlay) ? componentInParent.worldCamera : null);
				Canvas componentInParent2 = parent.GetComponentInParent<Canvas>();
				Camera cam2 = (((bool)componentInParent2 && componentInParent2.renderMode != RenderMode.ScreenSpaceOverlay) ? componentInParent2.worldCamera : null);
				Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, array[3]);
				if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, cam2, out var localPoint))
				{
					float num2 = localPoint.x - parent.rect.xMax;
					float num3 = localPoint.y - parent.rect.yMax - 16f;
					float num4 = num2 + (offsetX.Value + 30f);
					float num5 = num3 + (offsetY.Value + 290f);
					if (Inside(num4, num5))
					{
						rect.anchoredPosition = new Vector2(num4, num5);
						return;
					}
					if (Inside(num2, num3))
					{
						rect.anchoredPosition = new Vector2(num2, num3);
						return;
					}
				}
			}
			catch (Exception)
			{
			}
		}
		Vector2 anchoredPosition = new Vector2(offsetX.Value, offsetY.Value);
		if ((bool)parent && parent.rect.width > 1f && parent.rect.height > 1f)
		{
			anchoredPosition = new Vector2(Mathf.Clamp(anchoredPosition.x, (0f - parent.rect.width) * 0.7f, 0f), Mathf.Clamp(anchoredPosition.y, (0f - parent.rect.height) * 0.7f, 0f));
		}
		rect.anchoredPosition = anchoredPosition;
		bool Inside(float px, float py)
		{
			if (px <= 0f && px > (0f - parent.rect.width) * 0.7f && py < 0f)
			{
				return py > (0f - parent.rect.height) * 0.7f;
			}
			return false;
		}
	}

	private static void Keep()
	{
		GameObject customGUIFront = GUIManager.CustomGUIFront;
		GameObject customGUIBack = GUIManager.CustomGUIBack;
		GameObject gameObject = ((customGUIFront != null) ? customGUIFront : customGUIBack);
		if (gameObject != null && rect.parent != gameObject.transform)
		{
			rect.SetParent(gameObject.transform, worldPositionStays: false);
		}
		root.SetActive(value: true);
		SortUnderWindows();
		Canvas canvas = (rect.parent ? rect.parent.GetComponentInParent<Canvas>() : null);
		GameObject gameObject2 = ((gameObject == customGUIFront) ? customGUIBack : customGUIFront);
		if ((!root.activeInHierarchy || ((bool)canvas && !canvas.enabled)) && gameObject2 != null)
		{
			rect.SetParent(gameObject2.transform, worldPositionStays: false);
		}
		CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
		if (!canvasGroup)
		{
			canvasGroup = root.AddComponent<CanvasGroup>();
		}
		canvasGroup.ignoreParentGroups = true;
		canvasGroup.alpha = 1f;
	}

	private static void SortUnderWindows()
	{
		Canvas canvas = root.GetComponent<Canvas>();
		if (!canvas)
		{
			canvas = root.AddComponent<Canvas>();
			Canvas canvas2 = (rect.parent ? rect.parent.GetComponentInParent<Canvas>() : null);
			if ((bool)canvas2)
			{
				canvas.additionalShaderChannels = canvas2.additionalShaderChannels;
			}
		}
		canvas.overrideSorting = true;
		canvas.sortingOrder = 401;
		canvas.enabled = true;
	}

	internal static void Show(IList<QuestDef> quests, Vector3? playerPos)
	{
		Ensure();
		if (!root)
		{
			return;
		}
		Keep();
		Place();
		List<(string, string)> list = new List<(string, string)>();
		foreach (QuestDef quest in quests)
		{
			StringBuilder stringBuilder = new StringBuilder();
			AppendQuest(stringBuilder, quest, playerPos);
			list.Add((null, stringBuilder.ToString()));
		}
		float y = Fill(questPart, list, 0f);
		y = Fill(taskPart, TaskEntries(Player.m_localPlayer), y);
		Fill(contractPart, SeaContracts.HudEntries(Player.m_localPlayer, playerPos), y);
	}

	internal static string Line(QuestDef q, int i, Vector3? playerPos, bool inline = true)
	{
		ObjectiveDef objectiveDef = q.Objectives[i];
		StringBuilder stringBuilder = new StringBuilder(QuestObjectives.TextOf(q, i)).Append(QuestObjectives.Suffix(q, i, playerPos));
		Vector3? vector = QuestProgress.Target(q, i);
		if (objectiveDef.InDungeon && (bool)Player.m_localPlayer && Player.m_localPlayer.InInterior())
		{
			vector = ((objectiveDef.Count > 1) ? ((Vector3?)null) : QuestSites.InteriorSite(Player.m_localPlayer, q, create: false));
		}
		if (q.Id == "encek_01_man_who_came_back" && objectiveDef.InDungeon && objectiveDef.Kind == ObjectiveKind.Inspect && (bool)Player.m_localPlayer && Player.m_localPlayer.InInterior())
		{
			vector = null;
		}
		if (objectiveDef.Kind == ObjectiveKind.EnterDungeon)
		{
			Vector2? vector2 = QuestProgress.Vec(q, "d") ?? QuestProgress.Vec(q, "t");
			vector = ((((bool)Player.m_localPlayer && Player.m_localPlayer.InInterior()) || !vector2.HasValue || ZoneSystem.instance == null) ? ((Vector3?)null) : new Vector3?(new Vector3(vector2.Value.x, ZoneSystem.instance.GetGroundHeight(new Vector3(vector2.Value.x, 0f, vector2.Value.y)), vector2.Value.y)));
		}
		if (objectiveDef.Kind == ObjectiveKind.Pickup && (bool)Player.m_localPlayer && Player.m_localPlayer.InInterior())
		{
			vector = null;
		}
		if (objectiveDef.Kind == ObjectiveKind.Pickup && q.Id == "midka_q2_miki" && (bool)Player.m_localPlayer && !Player.m_localPlayer.InInterior() && ZoneSystem.instance != null)
		{
			Vector2? vector3 = QuestProgress.Vec(q, "d");
			if (vector3.HasValue)
			{
				vector = new Vector3(vector3.Value.x, ZoneSystem.instance.GetGroundHeight(new Vector3(vector3.Value.x, 0f, vector3.Value.y)), vector3.Value.y);
			}
		}
		if (QuestObjectives.Guided(objectiveDef) && vector.HasValue && playerPos.HasValue && (QuestObjectives.InDomeAt(vector.Value, playerPos.Value) || ((bool)Player.m_localPlayer && Player.m_localPlayer.InInterior())))
		{
			vector = null;
		}
		float num = -1f;
		if (objectiveDef.Kind == ObjectiveKind.PlaceAtRoots && vector.HasValue)
		{
			num = objectiveDef.Radius;
		}
		if ((objectiveDef.Kind == ObjectiveKind.Marker || objectiveDef.Kind == ObjectiveKind.ReachNear || objectiveDef.Kind == ObjectiveKind.Near || objectiveDef.Kind == ObjectiveKind.Pickup || objectiveDef.Kind == ObjectiveKind.EnterByBoat || objectiveDef.Kind == ObjectiveKind.ReachAtNight || (objectiveDef.Kind == ObjectiveKind.Trail && objectiveDef.Investigate) || (objectiveDef.Kind == ObjectiveKind.Inspect && objectiveDef.Search)) && vector.HasValue && !objectiveDef.InDungeon && QuestObjectives.HasCircle(objectiveDef) && (objectiveDef.Kind != ObjectiveKind.Pickup || !(q.Id == "midka_q2_miki")) && (!Player.m_localPlayer || !Player.m_localPlayer.InInterior()))
		{
			Vector3? vector4 = (((objectiveDef.Kind == ObjectiveKind.Inspect && objectiveDef.Search) || QuestProgress.SearchCircleKept(q, i, out var _)) ? QuestProgress.CircleCenter(q, i) : QuestProgress.Zone(q, i));
			if (vector4.HasValue)
			{
				vector = vector4;
				num = QuestObjectives.CircleRadius(q, i);
			}
		}
		if (q.Id == "ylva_05_what_the_mountain_answered" && (objectiveDef.Kind == ObjectiveKind.NearSite || objectiveDef.Kind == ObjectiveKind.Rite))
		{
			vector = QuestProgress.CircleCenter(q, i);
			num = QuestObjectives.CircleRadius(q, i);
		}
		bool flag = QuestHideout.Way(q, i, out var at, out var edge) && (!Player.m_localPlayer || !Player.m_localPlayer.InInterior());
		if (flag)
		{
			vector = at;
			num = edge;
		}
		if (vector.HasValue && playerPos.HasValue && objectiveDef.Kind != ObjectiveKind.Encounter && objectiveDef.Kind != ObjectiveKind.EncounterWait && objectiveDef.Kind != ObjectiveKind.EncounterKill)
		{
			Vector3 to = vector.Value - playerPos.Value;
			to.y = 0f;
			float num2 = ((num >= 0f) ? (to.magnitude - num) : to.magnitude);
			if (num < 0f || num2 > 0f)
			{
				stringBuilder.Append("  <color=#").Append(QuestUi.Hex(QuestUi.HudGrey)).Append(">(")
					.Append(Mathf.RoundToInt((num >= 0f) ? Mathf.Max(num2, 1f) : num2))
					.Append(" m");
				if (flag || QuestObjectives.HasCircle(objectiveDef) || QuestObjectives.Guided(objectiveDef) || objectiveDef.Kind == ObjectiveKind.PlaceAtRoots)
				{
					stringBuilder.Append(' ').Append(QuestUi.Bearing(to));
				}
				stringBuilder.Append(")</color>");
			}
		}
		if (inline)
		{
			List<string> list = (from l in QuestObjectives.SubLines(q, i)
				select (!l.full) ? l.text : ("<color=#" + QuestUi.Hex(QuestUi.HudGreen) + ">" + l.text + "</color>")).ToList();
			if (list.Count > 0)
			{
				stringBuilder.Append("  -  ").Append(string.Join(", ", list));
			}
		}
		return stringBuilder.ToString();
	}

	private static void AppendQuest(StringBuilder sb, QuestDef q, Vector3? playerPos)
	{
		int num = QuestProgress.Step(q);
		sb.Append("<size=21><b><color=#").Append(QuestUi.Hex(QuestUi.HudGold)).Append('>')
			.Append(q.Title)
			.Append("</color></b></size>\n");
		for (int i = 0; i <= num && i < q.Objectives.Count; i++)
		{
			ObjectiveDef objectiveDef = q.Objectives[i];
			if (!QuestObjectives.Revealed(q, i))
			{
				continue;
			}
			if (i < num)
			{
				sb.Append("<size=14><color=#").Append(QuestUi.Hex(QuestUi.HudGreen)).Append(">- ")
					.Append(QuestObjectives.TextOf(q, i))
					.Append("</color></size>\n");
				continue;
			}
			string text = Line(q, i, playerPos, inline: false);
			if (!string.IsNullOrEmpty(objectiveDef.SneakWord) && (bool)Player.m_localPlayer && !Player.m_localPlayer.IsCrouching())
			{
				int num2 = text.IndexOf(objectiveDef.SneakWord, StringComparison.Ordinal);
				if (num2 >= 0)
				{
					text = text.Substring(0, num2) + "<color=#FF4A3D>" + objectiveDef.SneakWord + "</color>" + text.Substring(num2 + objectiveDef.SneakWord.Length);
				}
			}
			sb.Append("- ").Append(text);
			sb.Append('\n');
			foreach (var (value, flag) in QuestObjectives.SubLines(q, i))
			{
				sb.Append(flag ? ("<color=#" + QuestUi.Hex(QuestUi.HudGreen) + ">") : "").Append("    - ").Append(value)
					.Append(flag ? "</color>" : "")
					.Append('\n');
			}
		}
		if (num < q.Objectives.Count && q.Objectives[num].Kind == ObjectiveKind.BirdKill)
		{
			for (int j = num + 1; j < q.Objectives.Count && q.Objectives[j].Kind == ObjectiveKind.BirdKill; j++)
			{
				bool flag2 = QuestSites.BirdsDone(q, j);
				sb.Append(flag2 ? ("<color=#" + QuestUi.Hex(QuestUi.HudGreen) + ">") : "").Append("- ").Append(Line(q, j, playerPos, inline: false))
					.Append(flag2 ? "</color>" : "")
					.Append('\n');
			}
		}
		foreach (string item in QuestObjectives.MissingCarried(q))
		{
			sb.Append("<color=#FF4A3D>- ").Append(Tr.F("You do not have {0}. You cannot finish this quest without it.", QuestObjectives.DisplayName(item))).Append("</color>\n");
		}
		if (q.Id == "hrothgar_04_firewood" && num == 4 && !QuestObjectives.NeedsMet(q.Objectives[num]))
		{
			sb.Append("<color=#FF4A3D>- ").Append(Tr.T("Missing something!")).Append("</color>\n");
		}
	}
}
