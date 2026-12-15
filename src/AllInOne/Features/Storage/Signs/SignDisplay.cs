using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Signs;

[HarmonyPatch(typeof(Sign))]
internal static class SignDisplay
{
	// Never replace native sign text. Permission checks may refresh it asynchronously.
	private sealed class Label
	{
		internal Sign Sign;
		internal TextMeshProUGUI Original;
		internal TextMeshProUGUI Count;
		internal Image Icon;
		internal bool RichText;
		private long lastAmount = -1;
		private string lastName;
		internal Color Color;

		internal void Restore()
		{
			if (Count) Count.gameObject.SetActive(false);
			if (!Original) return;
			Original.enabled = true;
			Original.richText = RichText;
			Original.color = Color;
		}

		internal void Paint(ItemDrop item, long quantity)
		{
			if (!Count)
			{
				lastAmount = -1;
				Count = Object.Instantiate(Original, Original.transform.parent, false);
				Count.name = "AllInOne.SignCount";
				Count.enabled = true;
				Count.raycastTarget = false;
				Count.alignment = TextAlignmentOptions.Center;
				Count.enableAutoSizing = true;
				Count.fontSizeMin = 1;
				Count.richText = false;
				Icon = new GameObject("Item", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
				Icon.transform.SetParent(Count.transform, false);
				Icon.preserveAspect = true;
				Icon.raycastTarget = false;
				Icon.rectTransform.anchorMin = new Vector2(.02f, .08f);
				Icon.rectTransform.anchorMax = new Vector2(.31f, .92f);
				Icon.rectTransform.offsetMin = Icon.rectTransform.offsetMax = Vector2.zero;
			}
			Original.enabled = false;
			Count.gameObject.SetActive(true);
			Count.color = SignModule.TextColor.Value;
			bool showIcon = SignModule.Icons.Value && item.m_itemData.m_shared.m_icons?.Length > 0;
			Icon.enabled = showIcon;
			if (showIcon) Icon.sprite = item.m_itemData.GetIcon();
			Count.margin = showIcon ? new Vector4(Count.rectTransform.rect.width * .32f, 0, 0, 0) : Vector4.zero;
			string name = showIcon ? null : Localize(item);
			if (lastAmount == quantity && lastName == name) return;
			lastAmount = quantity;
			lastName = name;
			Count.text = showIcon ? quantity.ToString() : $"{name}  {quantity}";
		}
	}

	private static readonly Dictionary<Sign, Label> Labels = new();
	private static readonly Dictionary<string, List<(Component Location, int Amount)>> Index = new();
	private static readonly Stack<List<(Component Location, int Amount)>> Lists = new();
	private static readonly List<Sign> Dead = new();

	private static void RecycleIndex()
	{
		foreach (var entries in Index.Values)
		{
			entries.Clear();
			if (Lists.Count < 256 && entries.Capacity <= 512) Lists.Push(entries);
		}
		Index.Clear();
	}

	private static readonly List<Piece> Pieces = new();
	private static readonly HashSet<WearNTear> Highlights = new();
	private static float refresh, until, blink, prune;
	private static bool wasActive;

	internal static void Refresh() => refresh = 0;
	internal static void RulesChanged()
	{
		Highlights.Clear();
		Refresh();
	}

	internal static void Clear()
	{
		foreach (var label in Labels.Values)
		{
			label.Restore();
			if (label.Count) Object.Destroy(label.Count.gameObject);
		}
		Labels.Clear();
		RecycleIndex();
		Lists.Clear();
		Dead.Clear();
		Pieces.Clear();
		Highlights.Clear();
		refresh = until = blink = prune = 0;
		wasActive = false;
	}

	private static string Localize(ItemDrop item) =>
		global::Localization.instance.Localize(item.m_itemData.m_shared.m_name);

	[HarmonyPostfix, HarmonyPatch("Awake")]
	private static void Awake(Sign __instance) => Register(__instance);

	[HarmonyPostfix, HarmonyPatch("UpdateText")]
	private static void Register(Sign __instance)
	{
		if (!__instance || !__instance.m_textWidget || Labels.ContainsKey(__instance)) return;
		var view = __instance.GetComponent<ZNetView>();
		if (!view || !view.IsValid()) return;
		var text = __instance.m_textWidget;
		Labels.Add(__instance, new Label { Sign = __instance, Original = text, Color = text.color, RichText = text.richText });
	}

	[HarmonyPrefix, HarmonyPatch("SetText")]
	private static void SetText(ref string text)
	{
		if (SignModule.Active && SignModule.NoTags.Value && text != null) text = text.RemoveRichTextTags();
	}

	private static ItemDrop Assigned(Sign sign)
	{
		if (!SignModule.Active || !ObjectDB.instance || !sign) return null;
		var view = sign.GetComponent<ZNetView>();
		if (!view || !view.IsValid()) return null;
		int hash = view.GetZDO().GetInt(ZDOVars.s_itemPrefab);
		return hash == 0 ? null : ObjectDB.instance.GetItemPrefab(hash)?.GetComponent<ItemDrop>();
	}

	[HarmonyPrefix, HarmonyPatch("UseItem")]
	private static bool Assign(Sign __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
	{
		if (!SignModule.Active || user != Player.m_localPlayer || item == null) return true;
		__result = true;
		SignAuthority.Submit(__instance, item, false);
		return false;
	}

	[HarmonyPrefix, HarmonyPatch("Interact")]
	private static bool Find(Sign __instance, Humanoid character, bool hold, ref bool __result)
	{
		var item = Assigned(__instance);
		if (character != Player.m_localPlayer || !item) return true;
		__result = false;
		if (!hold && SignModule.Allowed(item) && PrivateArea.CheckAccess(__instance.transform.position))
			Search(item, __instance.transform.position, SignModule.Radius.Value);
		return false;
	}

	[HarmonyPostfix, HarmonyPatch("GetHoverText")]
	private static void Hint(Sign __instance, ref string __result)
	{
		if (!SignModule.Active || !Player.m_localPlayer || !PrivateArea.CheckAccess(__instance.transform.position, 0f, false)) return;
		var item = Assigned(__instance);
		if (!item) __result += Loc.T("SignDisplay.Use_an_item_on_the_sign_to");
		else __result = Localize(item) + "\n" + global::Localization.instance.Localize(Loc.T("SignDisplay.KEY_Use_Find")) + Loc.T("SignDisplay.Assign_the_same_item_again_to_restore");
	}

	internal static void Tick()
	{
		float now = Time.unscaledTime;
		if (now >= prune)
		{
			prune = now + 5;
			foreach (var sign in Labels.Keys) if (!sign) Dead.Add(sign);
			foreach (var dead in Dead) Labels.Remove(dead);
			Dead.Clear();
		}
		var player = Player.m_localPlayer;
		if (!SignModule.Active || !player || player.IsDead() || !ObjectDB.instance)
		{
			if (wasActive)
			{
				foreach (var label in Labels.Values) label.Restore();
				RecycleIndex();
				Highlights.Clear();
				wasActive = false;
			}
			return;
		}
		wasActive = true;
		if (Highlights.Count != 0)
		{
			if (SignModule.Duration.Value <= 0 || now > until) Highlights.Clear();
			else if (now >= blink)
			{
				blink = now + .12f;
				foreach (var wear in Highlights)
					if (wear && PrivateArea.CheckAccess(wear.transform.position, 0f, false)) wear.Highlight();
			}
		}
		if (now < refresh) return;
		refresh = now + .75f;
		bool built = false;
		foreach (var label in Labels.Values)
		{
			var sign = label.Sign;
			if (!sign || !label.Original || !sign.isActiveAndEnabled) continue;
			var point = sign.transform.position;
			var item = Assigned(sign);
			if (!item || !SignModule.Allowed(item) || (point - player.transform.position).sqrMagnitude > 3600 ||
				!PrivateArea.CheckAccess(point, 0f, false))
			{
				label.Restore();
				label.Original.richText = label.RichText && !SignModule.NoTags.Value;
				label.Original.color = SignModule.TextColor.Value;
				continue;
			}
			// All visible signs share one read-only inventory snapshot. Never claim or save a chest.
			if (!built) { BuildIndex(player.transform.position, 60f + SignModule.Radius.Value); built = true; }
			long amount = Count(item, point, SignModule.Radius.Value, false, out _);
			label.Paint(item, amount);
		}
		RecycleIndex();
	}

	private static void Add(Component location, string name, int amount)
	{
		if (amount <= 0 || string.IsNullOrEmpty(name)) return;
		if (!Index.TryGetValue(name, out var entries)) Index.Add(name, entries = Lists.Count > 0 ? Lists.Pop() : new());
		entries.Add((location, amount));
	}

	private static void BuildIndex(Vector3 centre, float radius)
	{
		RecycleIndex();
		foreach (var box in ContainerScanner.GetNearbyWithOpen(centre, radius))
		{
			if (!box || box.m_privacy != Container.PrivacySetting.Public || box.GetComponentInParent<Ship>() ||
				box.GetComponentInParent<Vagon>() || box.GetComponentInParent<Character>() ||
				SignModule.Excluded.Contains(Utils.GetPrefabName(box.gameObject)) ||
				!PrivateArea.CheckAccess(box.transform.position, 0f, false)) continue;
			foreach (var item in box.GetInventory().GetAllItems()) Add(box, item.m_shared.m_name, item.m_stack);
		}
		Pieces.Clear();
		Piece.GetAllPiecesInRadius(centre, radius, Pieces);
		foreach (var piece in Pieces)
		{
			if (!piece || !piece.IsPlacedByPlayer()) continue;
			string name = Utils.GetPrefabName(piece.gameObject);
			bool pile = SignModule.Piles.TryGetValue(name, out var filter) || name.EndsWith("_stack") || name.EndsWith("_pile");
			bool stand = name is "itemstand" or "itemstandh" or "Placeable_HardRock";
			if (!pile && !stand && name != "piece_beehive") continue;
			if (SignModule.Excluded.Contains(name) || piece.GetComponent<Container>() || !piece.m_nview || !piece.m_nview.IsValid() ||
				!PrivateArea.CheckAccess(piece.transform.position, 0f, false)) continue;
			if (stand && piece.TryGetComponent(out ItemStand holder))
			{
				int hash = holder.GetAttachedItem();
				var shown = hash == 0 ? null : ObjectDB.instance.GetItemPrefab(hash)?.GetComponent<ItemDrop>();
				if (shown) Add(piece, shown.m_itemData.m_shared.m_name, 1);
				continue;
			}
			if (name == "piece_beehive" && piece.TryGetComponent(out Beehive hive) && hive.m_honeyItem)
			{
				Add(piece, hive.m_honeyItem.m_itemData.m_shared.m_name, hive.GetHoneyLevel());
				continue;
			}
			if (!pile || piece.m_resources == null) continue;
			foreach (var req in piece.m_resources)
			{
				if (req?.m_resItem == null || filter?.Count > 0 && !filter.Contains(req.m_resItem.name)) continue;
				Add(piece, req.m_resItem.m_itemData.m_shared.m_name, req.m_amount);
			}
		}
		Pieces.Clear();
	}

	private static long Count(ItemDrop item, Vector3 origin, float range, bool highlight, out Component nearest)
	{
		nearest = null;
		if (!Index.TryGetValue(item.m_itemData.m_shared.m_name, out var entries)) return 0;
		long count = 0;
		float minimum = float.PositiveInfinity;
		foreach (var (location, amount) in entries)
		{
			if (!location || (location.transform.position - origin).sqrMagnitude > range * range) continue;
			count += amount;
			if (!highlight) continue;
			var distance = (location.transform.position - Player.m_localPlayer.transform.position).sqrMagnitude;
			if (distance < minimum) { minimum = distance; nearest = location; }
			var wear = location.GetComponentInParent<WearNTear>();
			if (wear && SignModule.Duration.Value > 0) Highlights.Add(wear);
		}
		return count;
	}

	internal static void Search(ItemDrop item, Vector3 origin, float range)
	{
		if (!SignModule.Active || !Player.m_localPlayer || !item || range <= 0) return;
		Highlights.Clear();
		until = Time.unscaledTime + SignModule.Duration.Value;
		blink = 0;
		BuildIndex(origin, range);
		long amount = Count(item, origin, range, true, out var nearest);
		RecycleIndex();
		SignAuthority.Notify(nearest ? Loc.T("SignDisplay.Found_nearby", amount, Localize(item)) : Loc.T("SignDisplay.No_nearby", Localize(item)));
		bool invert = ZInput.IsGamepadActive() ? ZInput.GetButton("JoyAltKeys") :
			SignModule.Invert.Value != KeyCode.None && ZInput.GetKey(SignModule.Invert.Value);
		if (nearest && SignModule.Focus.Value != invert)
		{
			var player = Player.m_localPlayer;
			player.SetLookDir(nearest.transform.position - player.GetEyePoint(), .5f);
		}
	}
}
