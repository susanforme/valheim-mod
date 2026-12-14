// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Protocol = AllInOne.NetworkProtocol;

namespace AllInOne.Display;

internal static class ChatItemLinks
{
	private sealed class ChatItemLinkHover : MonoBehaviour
	{
		private TMP_Text output;

		private UITooltip tooltip;

		private CanvasGroup chatterPanelCanvasGroup;

		private bool chatterLabelNeedsMeshUpdate;

		private int currentLinkId = -1;

		private void Awake()
		{
			output = GetComponent<TMP_Text>();
		}

		internal void ConfigureForChatter()
		{
			chatterPanelCanvasGroup = GetComponentInParent<CanvasGroup>();
			chatterLabelNeedsMeshUpdate = true;
		}

		private void LateUpdate()
		{
			if (DisplayModule.Enabled)
			{
				ConfigEntry<bool> chatItemLinksEnabled = DisplayModule.chatItemLinksEnabled;
				if (chatItemLinksEnabled != null && chatItemLinksEnabled.Value && (bool)output && output.gameObject.activeInHierarchy)
				{
					if ((bool)chatterPanelCanvasGroup && (!chatterPanelCanvasGroup.blocksRaycasts || chatterPanelCanvasGroup.alpha <= 0f))
					{
						HideTooltip();
						return;
					}
					if (chatterLabelNeedsMeshUpdate)
					{
						output.ForceMeshUpdate();
						chatterLabelNeedsMeshUpdate = false;
					}
					int num = TMP_TextUtilities.FindIntersectingLink(output, ZInput.pointerPosition, null);
					if (num < 0 || num >= output.textInfo.linkCount)
					{
						HideTooltip();
						return;
					}
					TMP_LinkInfo tMP_LinkInfo = output.textInfo.linkInfo[num];
					if (!TryParseTmpLink(tMP_LinkInfo.GetLinkID(), out var itemLinkId) || !TryGetLinkedItem(itemLinkId, out var item))
					{
						HideTooltip();
					}
					else if ((currentLinkId != itemLinkId || !tooltip || !(UITooltip.m_current == tooltip)) && EnsureTooltip())
					{
						HideTooltip();
						tooltip.Set(item.m_shared.m_name, item.GetTooltip());
						tooltip.OnHoverStart(output.gameObject);
						currentLinkId = itemLinkId;
					}
					return;
				}
			}
			HideTooltip();
		}

		private bool EnsureTooltip()
		{
			if ((bool)tooltip)
			{
				return true;
			}
			if (!InventoryGui.instance || !InventoryGui.instance.m_playerGrid || !InventoryGui.instance.m_playerGrid.m_elementPrefab)
			{
				return false;
			}
			InventoryElement component = InventoryGui.instance.m_playerGrid.m_elementPrefab.GetComponent<InventoryElement>();
			if (!component || !component.m_tooltip || !component.m_tooltip.m_tooltipPrefab)
			{
				return false;
			}
			GameObject gameObject = new GameObject("MyLittleUI Item Link Tooltip", typeof(RectTransform));
			gameObject.transform.SetParent(output.transform, worldPositionStays: false);
			tooltip = gameObject.AddComponent<UITooltip>();
			tooltip.m_tooltipPrefab = component.m_tooltip.m_tooltipPrefab;
			return true;
		}

		private void HideTooltip()
		{
			if ((bool)tooltip && UITooltip.m_current == tooltip)
			{
				UITooltip.HideTooltip();
			}
			currentLinkId = -1;
		}

		private void OnDisable()
		{
			HideTooltip();
		}

		private void OnDestroy()
		{
			HideTooltip();
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "OnLeftDown")]
	private static class InventoryGrid_OnLeftDown_LinkItem
	{
		private static bool Prefix(InventoryGrid __instance, UIInputHandler clickHandler)
		{
			if (DisplayModule.Enabled)
			{
				ConfigEntry<bool> chatItemLinksEnabled = DisplayModule.chatItemLinksEnabled;
				if (chatItemLinksEnabled != null && chatItemLinksEnabled.Value && IsLinkModifierHeld() && !(clickHandler == null) && __instance.m_inventory != null)
				{
					Vector2i buttonPos = __instance.GetButtonPos(clickHandler.gameObject);
					if (buttonPos.x < 0 || buttonPos.y < 0)
					{
						return true;
					}
					ItemDrop.ItemData itemAt = __instance.m_inventory.GetItemAt(buttonPos.x, buttonPos.y);
					if (itemAt == null)
					{
						return true;
					}
					return !TrySendItemLink(itemAt);
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Talker), "Awake")]
	private static class Talker_Awake_RegisterItemLinkRpc
	{
		private static void Postfix(Talker __instance)
		{
			if ((bool)__instance.m_nview)
			{
				__instance.m_nview.Register(RpcName, delegate(long sender, int chatType, UserInfo userInfo, string fallbackText, ZPackage payload)
				{
					ReceiveItemLink(__instance, sender, chatType, userInfo, fallbackText, payload);
				});
			}
		}
	}

	[HarmonyPatch(typeof(Chat), "Awake")]
	private static class Chat_Awake_InitializeItemLinks
	{
		private static void Postfix(Chat __instance)
		{
			ResetLinks();
			chatInspectionWasActive = false;
			if ((bool)__instance.m_output && !__instance.m_output.GetComponent<ChatItemLinkHover>())
			{
				__instance.m_output.gameObject.AddComponent<ChatItemLinkHover>();
			}
		}
	}

	[HarmonyPatch(typeof(Chat), "Update")]
	private static class Chat_Update_InspectItemLinks
	{
		[HarmonyPriority(800)]
		private static void Prefix(Chat __instance)
		{
			if (IsChatInspectionHeld())
			{
				__instance.m_hideTimer = 0f;
			}
		}

		[HarmonyPriority(0)]
		private static void Postfix(Chat __instance)
		{
			bool flag = IsChatInspectionHeld();
			if (flag)
			{
				__instance.m_hideTimer = 0f;
				if ((bool)__instance.m_chatWindow)
				{
					__instance.m_chatWindow.gameObject.SetActive(value: true);
				}
			}
			else if (chatInspectionWasActive && !__instance.HasFocus())
			{
				__instance.Hide();
				if ((bool)__instance.m_chatWindow)
				{
					__instance.m_chatWindow.gameObject.SetActive(value: false);
				}
			}
			chatInspectionWasActive = flag;
		}
	}

	[HarmonyPatch(typeof(GameCamera), "UpdateMouseCapture")]
	private static class GameCamera_UpdateMouseCapture_InspectItemLinks
	{
		[HarmonyPriority(0)]
		private static void Postfix()
		{
			if (IsChatInspectionHeld())
			{
				ZCursor.LockState = CursorLockMode.None;
				ZCursor.Show();
			}
		}
	}

	[HarmonyPatch(typeof(PlayerController), "TakeInput", new Type[] { typeof(bool) })]
	private static class PlayerController_TakeInput_InspectItemLinks
	{
		private static void Postfix(bool look, ref bool __result)
		{
			if (look && IsChatInspectionHeld())
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(Terminal), "AddString", new Type[] { typeof(string) })]
	private static class Terminal_AddString_RenderItemLink
	{
		private static void Prefix(ref string text)
		{
			text = RenderChatLink(text);
		}
	}

	[HarmonyPatch(typeof(Chat), "AddInworldText")]
	private static class Chat_AddInworldText_RenderItemLink
	{
		private static void Prefix(ref string text)
		{
			if (TryGetMessageLink(text, out var _, out var item))
			{
				text = BuildPlainDisplay(item);
			}
		}
	}

	private const string RpcName = Protocol.LittleItemLink;

	private const string LinkIdPrefix = "mlui-item:";

	private const string MessageMarkerPrefix = "\ue000MLUI_ITEM_LINK:";

	private const string MessageMarkerSuffix = "\ue001";

	private const int PayloadVersion = 1;

	private const int MaxPayloadBytes = 262144;

	private const int MaxCachedLinks = 300;

	private static readonly Dictionary<int, ItemDrop.ItemData> linkedItems = new Dictionary<int, ItemDrop.ItemData>();

	private static readonly Queue<int> linkedItemOrder = new Queue<int>();

	private static int nextLinkId;

	private static bool chatInspectionWasActive;

	internal static bool TrySendItemLink(ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (DisplayModule.Enabled)
		{
			ConfigEntry<bool> chatItemLinksEnabled = DisplayModule.chatItemLinksEnabled;
			if (chatItemLinksEnabled != null && chatItemLinksEnabled.Value && (bool)localPlayer && item != null)
			{
				Talker talker = localPlayer.GetComponent<Talker>();
				if (!talker || talker.m_nview == null || !talker.m_nview.IsValid())
				{
					return false;
				}
				string fallbackText = BuildPlainDisplay(item);
				ZPackage zPackage = SerializeItem(item);
				if (zPackage == null || zPackage.Size() > MaxPayloadBytes)
				{
					DisplayModule.LogWarning("Item link payload for '" + (item.m_shared?.m_name ?? "unknown item") + "' is too large; sending plain chat text instead.");
					talker.Say(Talker.Type.Normal, fallbackText);
					return true;
				}
				byte[] payloadData = zPackage.GetArray();
				Chat.CheckPermissionsAndSendChatMessageRPCsAsync(delegate(long user, bool filterText)
				{
					if (!DisplayModule.Enabled || !DisplayModule.chatItemLinksEnabled.Value || !talker ||
						!talker.m_nview || !talker.m_nview.IsValid() || !talker.m_nview.IsOwner() || localPlayer != Player.m_localPlayer) return;
					Chat.GetChatMessageData(fallbackText, filterText, out var userInfoToSend, out var textToSend);
					if (user != 0)
					{
						SendItemLinkToTarget(talker, user, userInfoToSend, textToSend, payloadData);
					}
					else
					{
						HashSet<long> hashSet = new HashSet<long>();
						if (ZNet.instance != null)
						{
							long userID = ZNet.instance.LocalPlayerCharacterID.UserID;
							if (userID != 0)
							{
								hashSet.Add(userID);
							}
							foreach (ZNet.PlayerInfo player in ZNet.instance.GetPlayerList())
							{
								if (player.m_characterID != ZDOID.None)
								{
									ZDOID characterID = player.m_characterID;
									if (characterID.UserID != 0)
									{
										characterID = player.m_characterID;
										hashSet.Add(characterID.UserID);
									}
								}
							}
						}
						if (hashSet.Count != 0)
						{
							foreach (long item2 in hashSet)
							{
								SendItemLinkToTarget(talker, item2, userInfoToSend, textToSend, payloadData);
							}
							return;
						}
						talker.m_nview.InvokeRPC(0L, "Say", 1, userInfoToSend, textToSend);
					}
				});
				return true;
			}
		}
		return false;
	}

	private static void SendItemLinkToTarget(Talker talker, long target, UserInfo userInfo, string fallbackText, byte[] payloadData)
	{
		if (DisplayModule.Enabled && DisplayModule.chatItemLinksEnabled.Value && talker && talker.m_nview && talker.m_nview.IsValid() && talker.m_nview.IsOwner())
		{
			talker.m_nview.InvokeRPC(target, RpcName, 1, userInfo, fallbackText, new ZPackage(payloadData));
		}
	}

	private static ZPackage SerializeItem(ItemDrop.ItemData item)
	{
		try
		{
			ZPackage pkg = new ZPackage();
			item.Clone().Save(pkg);
			ZPackage zPackage = Protocol.CreatePacket();
			zPackage.Write(PayloadVersion);
			zPackage.Write(pkg);
			return zPackage;
		}
		catch (Exception arg)
		{
			DisplayModule.LogWarning($"Failed to serialize chat item link.{Environment.NewLine}{arg}");
			return null;
		}
	}

	private static bool TryDeserializeItem(ZPackage payload, out ItemDrop.ItemData item)
	{
		item = null;
		if (payload == null)
		{
			return false;
		}
		try
		{
			if (payload.ReadInt() != PayloadVersion)
			{
				return false;
			}
			ZPackage pkg = payload.ReadPackage();
			ItemDrop.ItemData itemData = new ItemDrop.ItemData();
			int hash = ItemDrop.ItemData.Load(pkg, itemData, (Version.Item)110);
			GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(hash) : null);
			if (!gameObject && (bool)ZNetScene.instance)
			{
				gameObject = ZNetScene.instance.GetPrefab(hash);
			}
			ItemDrop itemDrop = (gameObject ? gameObject.GetComponent<ItemDrop>() : null);
			if (!itemDrop)
			{
				return false;
			}
			itemData.m_dropPrefab = gameObject;
			itemData.m_shared = itemDrop.m_itemData.m_shared;
			item = itemData;
			return true;
		}
		catch (Exception arg)
		{
			DisplayModule.LogWarning($"Failed to deserialize chat item link.{Environment.NewLine}{arg}");
			return false;
		}
	}

	private static void ReceiveItemLink(Talker talker, long sender, int chatType, UserInfo userInfo, string fallbackText, ZPackage payload)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !talker || !Chat.instance || !talker.m_nview || !talker.m_nview.IsValid() ||
			!DisplayModule.Enabled || !DisplayModule.chatItemLinksEnabled.Value || chatType != 1 ||
			talker.m_nview.GetZDO().GetOwner() != sender || payload == null || payload.Size() > MaxPayloadBytes || !Protocol.TryReadHeader(payload))
		{
			return;
		}
		float num = chatType switch
		{
			2 => talker.m_shoutDistance,
			1 => talker.m_normalDistance,
			0 => talker.m_visperDistance,
			_ => 0f,
		};
		if (num <= 0f || Vector3.Distance(talker.transform.position, localPlayer.transform.position) >= num)
		{
			return;
		}
		string text = fallbackText;
		if (DisplayModule.Enabled)
		{
			ConfigEntry<bool> chatItemLinksEnabled = DisplayModule.chatItemLinksEnabled;
			if (chatItemLinksEnabled != null && chatItemLinksEnabled.Value && TryDeserializeItem(payload, out var item))
			{
				int linkId = StoreLinkedItem(item);
				text = BuildMessageMarker(linkId);
			}
		}
		Vector3 pos = (talker.m_character ? talker.m_character.GetHeadPoint() : talker.transform.position);
		Chat.instance.OnNewChatMessage(talker.gameObject, sender, pos, (Talker.Type)chatType, userInfo, text);
	}

	private static int StoreLinkedItem(ItemDrop.ItemData item)
	{
		int num = ++nextLinkId;
		if (num <= 0)
		{
			linkedItems.Clear();
			linkedItemOrder.Clear();
			nextLinkId = 1;
			num = 1;
		}
		linkedItems[num] = item;
		linkedItemOrder.Enqueue(num);
		while (linkedItemOrder.Count > MaxCachedLinks)
		{
			linkedItems.Remove(linkedItemOrder.Dequeue());
		}
		return num;
	}

	private static bool TryGetLinkedItem(int linkId, out ItemDrop.ItemData item)
	{
		return linkedItems.TryGetValue(linkId, out item);
	}

	internal static void ResetLinks()
	{
		linkedItems.Clear();
		linkedItemOrder.Clear();
		nextLinkId = 0;
	}

	private static string BuildMessageMarker(int linkId)
	{
		return "\ue000MLUI_ITEM_LINK:" + linkId + "\ue001";
	}

	private static bool TryGetMessageLink(string text, out int linkId, out ItemDrop.ItemData item)
	{
		linkId = 0;
		item = null;
		if (string.IsNullOrEmpty(text) || !text.StartsWith("\ue000MLUI_ITEM_LINK:", StringComparison.Ordinal) || !text.EndsWith("\ue001", StringComparison.Ordinal))
		{
			return false;
		}
		int length = "\ue000MLUI_ITEM_LINK:".Length;
		int num = text.Length - "\ue000MLUI_ITEM_LINK:".Length - "\ue001".Length;
		if (num <= 0 || !int.TryParse(text.Substring(length, num), out linkId))
		{
			return false;
		}
		return TryGetLinkedItem(linkId, out item);
	}

	private static string RenderChatLink(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		int num = text.IndexOf("\ue000MLUI_ITEM_LINK:", StringComparison.Ordinal);
		if (num < 0)
		{
			return text;
		}
		int num2 = num + "\ue000MLUI_ITEM_LINK:".Length;
		int num3 = text.IndexOf("\ue001", num2, StringComparison.Ordinal);
		if (num3 < 0)
		{
			return text;
		}
		int num4 = num3 - num2;
		if (num4 <= 0 || !int.TryParse(text.Substring(num2, num4), out var result) || !TryGetLinkedItem(result, out var item))
		{
			return text;
		}
		int count = num3 + "\ue001".Length - num;
		return text.Remove(num, count).Insert(num, BuildChatLink(result, item));
	}

	internal static void TryRenderLinkLabel(TMP_Text label)
	{
		if (!label || !DisplayModule.Enabled)
		{
			return;
		}
		ConfigEntry<bool> chatItemLinksEnabled = DisplayModule.chatItemLinksEnabled;
		if (chatItemLinksEnabled == null || !chatItemLinksEnabled.Value)
		{
			return;
		}
		string text = RenderChatLink(label.text);
		if (!(text == label.text))
		{
			label.text = text;
			ChatItemLinkHover chatItemLinkHover = label.GetComponent<ChatItemLinkHover>();
			if (!chatItemLinkHover)
			{
				chatItemLinkHover = label.gameObject.AddComponent<ChatItemLinkHover>();
			}
			chatItemLinkHover.ConfigureForChatter();
		}
	}

	private static string BuildChatLink(int linkId, ItemDrop.ItemData item)
	{
		string text = EscapeRichText(Localization.instance.Localize(item.m_shared.m_name));
		string text2 = ((item.m_stack > 1) ? $" x{item.m_stack}" : string.Empty);
		Color color = DisplayModule.chatItemLinkColor?.Value ?? new Color(1f, 0.75f, 0f, 1f);
		Color color2 = DisplayModule.chatItemLinkBracketsColor?.Value ?? color;
		string text3 = ColorUtility.ToHtmlStringRGBA(color);
		string text4 = ColorUtility.ToHtmlStringRGBA(color2);
		string text5 = "<color=#" + text4 + ">[</color><color=#" + text3 + ">" + text + "</color><color=#" + text4 + ">]</color>";
		return string.Format("<link=\"{0}{1}\">{2}</link>{3}", new object[4]
		{
			"mlui-item:",
			linkId,
			ApplyLinkStyle(text5),
			text2
		});
	}

	private static string ApplyLinkStyle(string text)
	{
		DisplayModule.ChatItemLinkStyle chatItemLinkStyle = DisplayModule.chatItemLinkStyle?.Value ?? DisplayModule.ChatItemLinkStyle.Underline;
		string text2 = string.Empty;
		string text3 = string.Empty;
		if ((chatItemLinkStyle & DisplayModule.ChatItemLinkStyle.Bold) != DisplayModule.ChatItemLinkStyle.None)
		{
			text2 += "<b>";
			text3 = "</b>" + text3;
		}
		if ((chatItemLinkStyle & DisplayModule.ChatItemLinkStyle.Italic) != DisplayModule.ChatItemLinkStyle.None)
		{
			text2 += "<i>";
			text3 = "</i>" + text3;
		}
		if ((chatItemLinkStyle & DisplayModule.ChatItemLinkStyle.Underline) != DisplayModule.ChatItemLinkStyle.None)
		{
			text2 += "<u>";
			text3 = "</u>" + text3;
		}
		return text2 + text + text3;
	}

	private static string BuildPlainDisplay(ItemDrop.ItemData item)
	{
		string text = Localization.instance.Localize(item.m_shared.m_name);
		string text2 = ((item.m_stack > 1) ? $" x{item.m_stack}" : string.Empty);
		return "[" + text + "]" + text2;
	}

	private static string EscapeRichText(string text)
	{
		return (text ?? string.Empty).Replace("<", "‹").Replace(">", "›");
	}

	private static bool IsLinkModifierHeld()
	{
		if (DisplayModule.chatItemLinkModifier == null)
		{
			return false;
		}
		KeyboardShortcut value = DisplayModule.chatItemLinkModifier.Value;
		return value.MainKey != KeyCode.None && value.IsPressed();
	}

	private static bool IsChatInspectionHeld()
	{
		if (DisplayModule.Enabled)
		{
			ConfigEntry<bool> chatItemLinksEnabled = DisplayModule.chatItemLinksEnabled;
			if (chatItemLinksEnabled != null && chatItemLinksEnabled.Value && DisplayModule.chatItemLinkInspectModifier != null)
			{
				KeyboardShortcut value = DisplayModule.chatItemLinkInspectModifier.Value;
				if (value.MainKey == KeyCode.None || !ZInput.GetKey(value.MainKey))
				{
					return false;
				}
				foreach (KeyCode modifier in value.Modifiers)
				{
					if (!ZInput.GetKey(modifier))
					{
						return false;
					}
				}
				return true;
			}
		}
		return false;
	}

	private static bool TryParseTmpLink(string linkId, out int itemLinkId)
	{
		itemLinkId = 0;
		return !string.IsNullOrEmpty(linkId) && linkId.StartsWith("mlui-item:", StringComparison.Ordinal) && int.TryParse(linkId.Substring("mlui-item:".Length), out itemLinkId);
	}
}
