using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace LongshipUpgrades;

public class ShipTrophyStand : MonoBehaviour, Hoverable, Interactable
{
	public string m_name = "$guardianstone_hook_name";

	public Transform m_attachOther;

	public Transform m_dropSpawnPoint;

	public EffectList m_effects = new EffectList();

	public EffectList m_destroyEffects = new EffectList();

	[Header("Guardian power")]
	public float m_powerActivationDelay = 2f;

	public StatusEffect m_guardianPower;

	public EffectList m_activatePowerEffects = new EffectList();

	public EffectList m_activatePowerEffectsPlayer = new EffectList();

	public int m_visualHash;

	public int m_visualQuality;

	public int m_visualVariant;

	public GameObject m_visualItem;

	[NonSerialized]
	public string m_currentItemName = "";

	public ItemDrop.ItemData m_queuedItem;
	private bool autoSelected;
	private float attachDeadline;

	public ZNetView m_nview;

	public Piece m_piece;

	public float m_hoverOffset;

	public static ItemDrop.ItemData.ItemType supportedItemType = ItemDrop.ItemData.ItemType.Trophy;

	private static readonly StringBuilder sb = new StringBuilder(20);

	private static readonly Dictionary<string, SE_Stats> trophyEffects = new Dictionary<string, SE_Stats>();

	public void Awake()
	{
		m_nview = GetComponentInParent<ZNetView>();
		if (m_nview.IsValid())
		{
			m_nview.Register("DropItem", RPC_DropItem);
			m_nview.Register("RequestOwn", RPC_RequestOwn);
			m_nview.Register("DestroyAttachment", RPC_DestroyAttachment);
			m_nview.Register<int, int, int>("SetVisualItem", RPC_SetVisualItem);
			InvokeRepeating("UpdateVisual", 1f, 4f);
		}
		if (trophyEffects.Count == 0)
		{
			FillTrophyEffects();
		}
		m_piece = GetComponentInParent<Piece>();
	}

	public string GetHoverText()
	{
		if (!Player.m_localPlayer)
		{
			return "";
		}
		if (!PrivateArea.CheckAccess(base.transform.position, 0f, flash: false))
		{
			return Localization.instance.Localize(m_name + "\n$piece_noaccess");
		}
		sb.Clear();
		if (HaveAttachment())
		{
			sb.Append(m_currentItemName);
			if (!LongshipUpgrades.onlyCreatorStand.Value || m_piece == null || m_piece.IsCreator())
			{
				sb.Append("\n[<color=yellow><b>$KEY_Use</b></color>] $piece_itemstand_take");
			}
			if (LongshipUpgrades.itemStandForsakenPower.Value && m_guardianPower != null)
			{
				if (IsInvoking("DelayedPowerActivation"))
				{
					return "";
				}
				sb.Append("\n");
				sb.AppendFormat("\n<color=orange>{0}</color>", m_guardianPower.m_name);
				if (IsGuardianPowerActive(Player.m_localPlayer))
				{
					sb.Append("\n$guardianstone_hook_power_activate");
				}
				else if (IsGuardianPowerOnCooldown(Player.m_localPlayer))
				{
					sb.Append("\n$hud_powernotready");
				}
				else
				{
					string arg = ((!ZInput.IsNonClassicFunctionality() || !ZInput.IsGamepadActive()) ? "$KEY_AltPlace" : "$KEY_JoyAltKeys");
					sb.AppendFormat("\n[<color=yellow><b>{0} + $KEY_Use</b></color>] $guardianstone_hook_activate", arg);
				}
				sb.Append("\n\n");
				sb.Append(m_guardianPower.GetTooltipString());
			}
		}
		else
		{
			sb.Append(m_name);
			if (!LongshipUpgrades.onlyCreatorStand.Value || m_piece == null || m_piece.IsCreator())
			{
				sb.Append("\n[<color=yellow><b>$KEY_Use</b></color>][<color=yellow><b>1-8</b></color>] $piece_itemstand_attach");
			}
		}
		return Localization.instance.Localize(sb.ToString());
	}

	public string GetHoverName()
	{
		return m_name;
	}

	public float GetHoverOffset()
	{
		return m_hoverOffset;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold)
		{
			return false;
		}
		if (!PrivateArea.CheckAccess(base.transform.position))
		{
			return true;
		}
		if (HaveAttachment())
		{
			if (!alt)
			{
				if (!LongshipUpgrades.onlyCreatorStand.Value || m_piece == null || m_piece.IsCreator())
				{
					m_nview.InvokeRPC("DropItem");
				}
				return true;
			}
			if (LongshipUpgrades.itemStandForsakenPower.Value && m_guardianPower != null)
			{
				if (IsInvoking("DelayedPowerActivation"))
				{
					return false;
				}
				if (IsGuardianPowerActive(user))
				{
					return false;
				}
				if (IsGuardianPowerOnCooldown(user as Player))
				{
					return false;
				}
				user.Message(MessageHud.MessageType.Center, "$guardianstone_hook_power_activate");
				m_activatePowerEffects.Create(base.transform.position, base.transform.rotation);
				m_activatePowerEffectsPlayer.Create(user.transform.position, Quaternion.identity, user.transform);
				Invoke("DelayedPowerActivation", m_powerActivationDelay);
				return true;
			}
		}
		else
		{
			if (!LongshipUpgrades.onlyCreatorStand.Value || m_piece == null || m_piece.IsCreator())
			{
				var inventory = user.GetInventory();
				foreach (var item in inventory.GetAllItems())
				{
					if (item.m_shared.m_itemType == supportedItemType && !AllInOne.Storage.KeptItems.Protects(inventory, item))
						return QueueItem(user, item, true);
				}
			}
			user.Message(MessageHud.MessageType.Center, "$piece_itemstand_missingitem");
		}
		return false;
	}

	public bool IsGuardianPowerActive(Humanoid user)
	{
		return user.GetSEMan().HaveStatusEffect(m_guardianPower.m_nameHash);
	}

	public bool IsGuardianPowerOnCooldown(Player player)
	{
		return player != null && player.GetGuardianPowerName() != "" && player.m_guardianPowerCooldown > 0f;
	}

	public void DelayedPowerActivation()
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && m_guardianPower != null)
		{
			if (localPlayer.GetGuardianPowerName() == "")
			{
				localPlayer.SetGuardianPower(m_guardianPower.name);
			}
			localPlayer.GetSEMan().AddStatusEffect(m_guardianPower, resetTime: false, 0, 0f, -1);
			localPlayer.m_guardianPowerCooldown = m_guardianPower.m_cooldown;
		}
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item) => QueueItem(user, item, false);

	private bool QueueItem(Humanoid user, ItemDrop.ItemData item, bool automatic)
	{
		if (!m_nview || !m_nview.IsValid() || user != Player.m_localPlayer || !CanChange(ZNet.GetUID()) || HaveAttachment())
		{
			return false;
		}
		if (!CanAttach(item))
		{
			user.Message(MessageHud.MessageType.Center, "$piece_itemstand_cantattach");
			return true;
		}
		if (!m_nview.IsOwner())
		{
			m_nview.InvokeRPC("RequestOwn");
		}
		autoSelected = automatic;
		m_queuedItem = item;
		attachDeadline = Time.unscaledTime + 4f;
		CancelInvoke(nameof(UpdateAttach));
		InvokeRepeating(nameof(UpdateAttach), 0f, 0.1f);
		return true;
	}

	// The ship owner can be another client. Check the actual sender against
	// the stand's position, not the hull centre or the owner's permissions.
	private bool CanChange(long sender)
	{
		if (!AllInOne.Settings.Ready || !LongshipUpgrades.itemStandEnabled.Value || !ZNet.instance || sender == 0)
			return false;
		var point = transform.position;
		bool Allowed(long id, Vector3 origin, float range) => id != 0 &&
			(!LongshipUpgrades.onlyCreatorStand.Value || !m_piece || m_piece.GetCreator() == id) &&
			AllInOne.WorldAccess.Within(origin, point, range + Mathf.Max(0f, m_hoverOffset));
		if (ZNet.instance.IsServer())
			return AllInOne.WorldAccess.PlayerFor(sender, out var id, out var origin) &&
				Allowed(id, origin, 6f) && AllInOne.WorldAccess.CanChange(point, id);
		foreach (var player in Player.GetAllPlayers())
		{
			if (!player || !player.m_nview || !player.m_nview.IsValid() ||
				player.m_nview.GetZDO().GetOwner() != sender || player.IsDead()) continue;
			long actor = player.GetPlayerID();
			return Allowed(actor, player.transform.position, player.m_maxInteractDistance + 1f) &&
				AllInOne.WardAccess.Allows(point, actor);
		}
		return false;
	}

	public void RPC_DropItem(long sender)
	{
		if (m_nview.IsOwner() && CanChange(sender))
		{
			DropItem();
		}
	}

	public void DestroyAttachment()
	{
		m_nview.InvokeRPC("DestroyAttachment");
	}

	public void RPC_DestroyAttachment(long sender)
	{
		if (m_nview.IsOwner() && HaveAttachment() && CanChange(sender))
		{
			SetAttachedItem(0);
			m_nview.InvokeRPC(ZNetView.Everybody, "SetVisualItem", 0, 0, 0);
			m_destroyEffects.Create(m_dropSpawnPoint.position, Quaternion.identity);
		}
	}

	public void DropItem()
	{
		if (!HaveAttachment())
		{
			return;
		}
		int attachedItem = GetAttachedItem();
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(attachedItem);
		if (!itemPrefab)
		{
			LongshipUpgrades.LogWarning("Cannot drop trophy because its item prefab is missing: " + attachedItem);
			return;
		}
		if ((bool)itemPrefab)
		{
			Vector3 vector = Vector3.zero;
			Quaternion quaternion = Quaternion.identity;
			Transform transform = itemPrefab.transform.Find("attach");
			if ((bool)itemPrefab.transform.Find("attachobj") && (bool)transform)
			{
				quaternion = transform.transform.localRotation;
				vector = transform.transform.localPosition;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab, m_dropSpawnPoint.position + vector, m_dropSpawnPoint.rotation * quaternion);
			gameObject.GetComponent<ItemDrop>().LoadFromExternalZDO(m_nview.GetZDO());
			gameObject.GetComponent<Rigidbody>().linearVelocity = Vector3.up * 4f;
			m_effects.Create(m_dropSpawnPoint.position, Quaternion.identity);
		}
		SetAttachedItem(0);
		m_nview.InvokeRPC(ZNetView.Everybody, "SetVisualItem", 0, 0, 0);
	}

	public Transform GetAttach(ItemDrop.ItemData item)
	{
		return m_attachOther;
	}

	public void UpdateAttach()
	{
		if (!m_nview || !m_nview.IsValid() || Time.unscaledTime >= attachDeadline)
		{
			CancelInvoke(nameof(UpdateAttach));
			m_queuedItem = null;
			return;
		}
		if (m_nview.IsOwner())
		{
			CancelInvoke(nameof(UpdateAttach));
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer && CanChange(ZNet.GetUID()) && CanAttach(m_queuedItem) && localPlayer.GetInventory().ContainsItem(m_queuedItem) &&
				(!autoSelected || !AllInOne.Storage.KeptItems.Protects(localPlayer.GetInventory(), m_queuedItem)) && !HaveAttachment())
			{
				ItemDrop.ItemData itemData = m_queuedItem.Clone();
				itemData.m_stack = 1;
				int stableHashCode = m_queuedItem.m_dropPrefab.name.GetStableHashCode();
				SetAttachedItem(stableHashCode);
				ItemDrop.SaveToZDO(itemData, m_nview.GetZDO());
				m_nview.GetZDO().Set(ZDOVars.s_variant, itemData.m_variant);
				m_nview.GetZDO().Set(ZDOVars.s_quality, itemData.m_quality);
				localPlayer.UnequipItem(m_queuedItem);
				localPlayer.GetInventory().RemoveOneItem(m_queuedItem);
				m_nview.InvokeRPC(ZNetView.Everybody, "SetVisualItem", stableHashCode, itemData.m_variant, itemData.m_quality);
				Transform attach = GetAttach(m_queuedItem);
				m_effects.Create(attach.transform.position, Quaternion.identity);
				Game.instance.IncrementPlayerStat(PlayerStatType.ItemStandUses);
			}
			m_queuedItem = null;
		}
	}

	public void RPC_RequestOwn(long sender)
	{
		if (m_nview.IsOwner() && !HaveAttachment() && CanChange(sender))
		{
			m_nview.GetZDO().SetOwner(sender);
		}
	}

	public void UpdateVisual()
	{
		if (!(m_nview == null) && m_nview.IsValid())
		{
			int attachedItem = GetAttachedItem();
			int variant = m_nview.GetZDO().GetInt(ZDOVars.s_variant);
			int quality = m_nview.GetZDO().GetInt(ZDOVars.s_quality, 1);
			SetVisualItem(attachedItem, variant, quality);
		}
	}

	public void RPC_SetVisualItem(long sender, int itemHash, int variant, int quality)
	{
		SetVisualItem(itemHash, variant, quality);
	}

	public void SetVisualItem(int itemHash, int variant, int quality)
	{
		if (m_visualHash == itemHash && m_visualVariant == variant && m_visualQuality == quality)
		{
			return;
		}
		UnityEngine.Object.Destroy(m_visualItem);
		m_visualItem = null;
		m_visualHash = itemHash;
		m_visualQuality = quality;
		m_visualVariant = variant;
		m_currentItemName = "";
		m_guardianPower = null;
		if (m_visualHash == 0)
		{
			UnityEngine.Object.Destroy(m_visualItem);
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemHash);
		if (itemPrefab == null)
		{
			LongshipUpgrades.LogWarning("Missing item prefab " + itemHash);
			return;
		}
		string text = itemPrefab.name;
		m_guardianPower = (trophyEffects.TryGetValue(text, out var value) ? value : null);
		GameObject attachPrefab = GetAttachPrefab(itemPrefab);
		if (attachPrefab == null)
		{
			LongshipUpgrades.LogWarning("Failed to get attach prefab for item " + text);
			return;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		m_currentItemName = component.m_itemData.m_shared.m_name;
		Transform attach = GetAttach(component.m_itemData);
		GameObject attachGameObject = GetAttachGameObject(attachPrefab);
		m_visualItem = UnityEngine.Object.Instantiate(attachGameObject, attach.position, attach.rotation, attach);
		m_visualItem.transform.localPosition = attachPrefab.transform.localPosition;
		m_visualItem.transform.localRotation = attachPrefab.transform.localRotation;
		m_visualItem.transform.localScale = Vector3.Scale(attachPrefab.transform.localScale, component.m_itemData.GetScale(quality));
		if (TryFindScaleOverride(text, out var scale))
		{
			m_visualItem.transform.localScale = Vector3.one * scale;
		}
		m_visualItem.GetComponentInChildren<IEquipmentVisual>()?.Setup(m_visualVariant);
		m_visualItem.GetComponentsInChildren<Collider>().DoIf((Collider collider) => collider.enabled && !collider.isTrigger, UnityEngine.Object.Destroy);
	}

	public bool CanAttach(ItemDrop.ItemData item)
	{
		if (LongshipUpgrades.onlyCreatorStand.Value && m_piece != null && !m_piece.IsCreator())
		{
			return false;
		}
		return item != null && item.m_dropPrefab != null && GetAttachPrefab(item.m_dropPrefab) != null && item.m_shared.m_itemType == supportedItemType;
	}

	public bool HaveAttachment()
	{
		return GetAttachedItem() != 0;
	}

	public int GetAttachedItem()
	{
		if (m_nview == null || !m_nview.IsValid())
		{
			return 0;
		}
		ZDO zDO = m_nview.GetZDO();
		int num = zDO.GetInt(ZDOVars.s_item);
		if (num != 0)
		{
			return num;
		}
		string text = zDO.GetString(ZDOVars.s_item);
		return (!string.IsNullOrEmpty(text)) ? text.GetStableHashCode() : 0;
	}

	private void SetAttachedItem(int itemHash)
	{
		ZDO zDO = m_nview.GetZDO();
		zDO.RemoveString(ZDOVars.s_item);
		zDO.Set(ZDOVars.s_item, itemHash);
	}

	internal static bool TryFindScaleOverride(string itemName, out float scale)
	{
		string[] array = LongshipUpgrades.itemStandTrophyRescale.Value.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			string[] array2 = text.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries);
			if (array2.Length == 2 && array2[0] == itemName && float.TryParse(array2[1], out scale))
			{
				return true;
			}
		}
		scale = 0f;
		return false;
	}

	public static GameObject GetAttachPrefab(GameObject item)
	{
		return item.transform.Find("attach")?.gameObject;
	}

	public static GameObject GetAttachGameObject(GameObject prefab)
	{
		return prefab.transform.Find("attachobj")?.gameObject ?? prefab;
	}

	internal static void FillTrophyEffects()
	{
		trophyEffects.Clear();
		foreach (ItemStand item in from itemstand in Resources.FindObjectsOfTypeAll<ItemStand>()
			where itemstand.m_guardianPower is SE_Stats && itemstand.m_supportedItems.Count == 1 && itemstand.m_supportedItems[0] != null
			select itemstand)
		{
			trophyEffects[item.m_supportedItems[0].name] = item.m_guardianPower as SE_Stats;
		}
	}
}
