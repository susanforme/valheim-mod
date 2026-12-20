using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn;
using PlanBuild.Blueprints;
using PlanBuild.Utils;
using Splatform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Plans;

public class PlanPiece : MonoBehaviour, Interactable, Hoverable
{
	public interface IInventory
	{
		int CountItems(string resourceName);

		void RemoveItem(string resourceName, int amount);

		bool HaveItem(string resourceName);
	}

	internal class StandardInventory : IInventory
	{
		private Inventory inventory;

		public StandardInventory(Inventory inventory)
		{
			this.inventory = inventory;
		}

		public int CountItems(string resourceName)
		{
			return Kept(resourceName) ? 0 : inventory.CountItems(resourceName);
		}

		public bool HaveItem(string resourceName)
		{
			return !Kept(resourceName) && inventory.HaveItem(resourceName);
		}

		public void RemoveItem(string resourceName, int amount)
		{
			if (!Kept(resourceName)) inventory.RemoveItem(resourceName, amount);
		}

		private bool Kept(string name) => AllInOne.Storage.KeptItems.Contains(name) && AllInOne.Storage.KeptItems.IsBag(inventory);
	}

	public const string zdoPlanResource = AllInOne.SaveKeys.PlanResource;
	private bool completed;
	internal bool Owned => PlanAuthority.Ready && !completed && m_nView && m_nView.IsValid() && m_nView.IsOwner();
	internal ZNetView View => m_nView;

	internal static readonly List<PlanPiece> m_planPieces = new List<PlanPiece>();

	private Piece m_piece;

	private ZNetView m_nView;

	internal WearNTear m_wearNTear;

	public Piece originalPiece;

	private bool hasSupport;
	private AllInOne.StationFooting stationFooting;
	private float nextGroundCheck;

	private static readonly List<Type> typesToDestroyInChildren = new List<Type>
	{
		typeof(Joint),
		typeof(Rigidbody),
		typeof(TerrainModifier),
		typeof(GuidePoint),
		typeof(Light),
		typeof(LightLod),
		typeof(LightFlicker),
		typeof(ParticleSystemForceField),
		typeof(Demister),
		typeof(WispSpawner),
		typeof(Interactable),
		typeof(Hoverable)
	};

	public static int m_planLayer = LayerMask.NameToLayer("piece_nonsolid");

	public static int m_placeRayMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "vehicle");

	private float m_lastLookedTime = -9999f;

	private float m_lastUseTime = -9999f;

	private readonly float m_holdRepeatInterval = 1f;

	private bool m_noSupportWear = true;

	private float m_minSupport;

	internal float m_maxSupport;

	internal static bool NoWorkbenchRequired
	{
		get
		{
			if ((bool)ZoneSystem.instance)
			{
				return ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench);
			}
			return false;
		}
	}

	internal bool FreeBuild
	{
		get
		{
			if ((bool)ZoneSystem.instance)
			{
				return ZoneSystem.instance.GetGlobalKey(originalPiece.FreeBuildKey());
			}
			return false;
		}
	}

	public void Awake()
	{
		if (ZNetView.m_forceDisableInit)
		{
			UnityEngine.Object.Destroy(this);
			return;
		}
		if (!originalPiece)
		{
			InvalidPlanPiece();
			return;
		}
		if (originalPiece.TryGetComponent<WearNTear>(out var component))
		{
			m_noSupportWear = component.m_noSupportWear;
			m_minSupport = component.GetMinSupport();
			m_maxSupport = component.GetMaxSupport();
		}
		m_planPieces.Add(this);
		m_wearNTear = GetComponent<WearNTear>();
		m_nView = GetComponent<ZNetView>();
		m_piece = GetComponent<Piece>();
		DisablePiece(base.gameObject);
		WearNTear wearNTear = m_wearNTear;
		wearNTear.m_onDestroyed = (Action)Delegate.Combine(wearNTear.m_onDestroyed, new Action(OnDestroyed));
		if (m_nView.IsOwner())
		{
			m_nView.GetZDO().Set(ZDOVars.s_support, 0f);
		}
	}

	private void OnDestroyed()
	{
		if (Owned)
		{
			completed = true;
			Refund(all: true);
		}
	}

	public void OnDestroy()
	{
		m_planPieces.Remove(this);
	}

	internal bool CalculateSupported(bool confirm = false)
	{
		if (AllInOne.StationGround.Enabled && AllInOne.StationGround.For(originalPiece) != null)
		{
			// Plan ghosts strip the production scripts. Use the original for classification
			// and dimensions but test the real world pose of the unbuilt piece.
			if (!confirm && Time.time < nextGroundCheck) return hasSupport;
			nextGroundCheck = Time.time + .5f;
			stationFooting ??= new AllInOne.StationFooting(m_piece, originalPiece);
			return stationFooting.CanPlace(m_piece);
		}
		if (!m_noSupportWear)
		{
			return true;
		}
		return m_nView.GetZDO().GetFloat(ZDOVars.s_support, m_maxSupport) >= m_minSupport;
	}

	public void Update()
	{
		if (m_nView.IsValid())
		{
			bool flag = CalculateSupported();
			if (flag != hasSupport)
			{
				hasSupport = flag;
				UpdateTextures();
			}
		}
	}

	internal void Highlight()
	{
		m_wearNTear.Highlight(Config.UnsupportedColorConfig.Value, 0.6f);
	}

	public void DisablePiece(GameObject gameObject)
	{
		foreach (Type typesToDestroyInChild in typesToDestroyInChildren)
		{
			Component[] componentsInChildren = gameObject.GetComponentsInChildren(typesToDestroyInChild);
			foreach (Component component in componentsInChildren)
			{
				if (!(component.GetType() == typeof(PlanPiece)))
				{
					UnityEngine.Object.Destroy(component);
				}
			}
		}
		Collider[] componentsInChildren2 = gameObject.GetComponentsInChildren<Collider>();
		Collider[] array = componentsInChildren2;
		foreach (Collider collider in array)
		{
			if (((1 << collider.gameObject.layer) & m_placeRayMask) == 0)
			{
				collider.gameObject.layer = m_planLayer;
			}
		}
		Transform[] componentsInChildren3 = gameObject.GetComponentsInChildren<Transform>();
		int planLayer = m_planLayer;
		Transform[] array2 = componentsInChildren3;
		for (int k = 0; k < array2.Length; k++)
		{
			array2[k].gameObject.layer = planLayer;
		}
		AudioSource[] componentsInChildren4 = gameObject.GetComponentsInChildren<AudioSource>();
		for (int l = 0; l < componentsInChildren4.Length; l++)
		{
			componentsInChildren4[l].enabled = false;
		}
		ZSFX[] componentsInChildren5 = gameObject.GetComponentsInChildren<ZSFX>();
		for (int m = 0; m < componentsInChildren5.Length; m++)
		{
			componentsInChildren5[m].enabled = false;
		}
		Windmill componentInChildren = gameObject.GetComponentInChildren<Windmill>();
		if ((bool)componentInChildren)
		{
			componentInChildren.enabled = false;
		}
		ParticleSystem[] componentsInChildren6 = gameObject.GetComponentsInChildren<ParticleSystem>();
		for (int n = 0; n < componentsInChildren6.Length; n++)
		{
			componentsInChildren6[n].gameObject.SetActive(value: false);
		}
		UpdateTextures();
	}

	internal bool HasRequiredCraftingStationInRange()
	{
		if ((bool)originalPiece.m_craftingStation)
		{
			if (!NoWorkbenchRequired)
			{
				return CraftingStation.HaveBuildStationInRange(originalPiece.m_craftingStation.m_name, base.transform.position);
			}
			return true;
		}
		return true;
	}

	private void InvalidPlanPiece()
	{
		AllInOne.AllInOnePlugin.Log.LogWarning("Invalid PlanPiece , destroying self: " + base.name + " @ " + base.gameObject.transform.position.ToString());
		ZNetScene.instance.Destroy(base.gameObject);
	}

	internal void UpdateTextures()
	{
		if (AllInOne.Settings.Dedicated) return;
		bool flag = Selection.Instance.IsHighlighted(m_piece);
		if (flag)
		{
			Selection.Instance.Unhighlight(m_piece.GetZDOID().Value, base.gameObject);
		}
		ShaderHelper.UpdateTextures(base.gameObject, GetShaderState());
		if (flag)
		{
			Selection.Instance.Highlight(m_piece.GetZDOID().Value, base.gameObject);
		}
	}

	private ShaderHelper.ShaderState GetShaderState()
	{
		if (PlanCrystalPrefab.ShowRealTextures)
		{
			return ShaderHelper.ShaderState.Skuld;
		}
		if (HasSupport())
		{
			return ShaderHelper.ShaderState.Supported;
		}
		return ShaderHelper.ShaderState.Floating;
	}

	public string GetHoverName()
	{
		return Localization.instance.Localize("$item_plan_piece_name", Localization.instance.Localize(originalPiece.m_name));
	}

	public string GetHoverText()
	{
		if (Time.time - m_lastLookedTime > 0.2f)
		{
			m_lastLookedTime = Time.time;
			SetupPieceInfo(originalPiece);
		}
		Hud.instance.m_buildHud.SetActive(value: true);
		if (!HasAllResources())
		{
			return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] [<color=yellow>1-8</color>] $plan_piece_hover_add_material\n[<color=yellow><b>$plan_piece_hover_hold + $KEY_Use</b></color>] $plan_piece_hover_add_all_materials");
		}
		return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $plan_piece_hover_build");
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	private void SetupPieceInfo(Piece piece)
	{
		Player localPlayer = Player.m_localPlayer;
		Hud.instance.m_buildSelection.text = Localization.instance.Localize(piece.m_name);
		Hud.instance.m_pieceDescription.text = Localization.instance.Localize(piece.m_description);
		Hud.instance.m_buildIcon.enabled = true;
		Hud.instance.m_buildIcon.sprite = piece.m_icon;
		Sprite snappingIconForPiece = Hud.instance.GetSnappingIconForPiece(piece);
		Hud.instance.m_snappingIcon.sprite = snappingIconForPiece;
		Hud.instance.m_snappingIcon.enabled = snappingIconForPiece != null && (piece.m_category == Piece.PieceCategory.BuildingWorkbench || piece.m_groundPiece || piece.m_waterPiece);
		GameObject[] requirementItems = Hud.instance.m_requirementItems;
		for (int i = 0; i < requirementItems.Length; i++)
		{
			if (i < piece.m_resources.Length)
			{
				Piece.Requirement req = piece.m_resources[i];
				requirementItems[i].SetActive(value: true);
				SetupRequirement(requirementItems[i].transform, req, GetResourceCount(GetResourceName(req)));
			}
			else
			{
				requirementItems[i].SetActive(value: false);
			}
		}
		if (!piece.m_craftingStation)
		{
			return;
		}
		CraftingStation craftingStation = CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name, localPlayer.transform.position);
		GameObject gameObject = requirementItems[piece.m_resources.Length];
		gameObject.SetActive(value: true);
		Image component = gameObject.transform.Find("res_icon").GetComponent<Image>();
		TMP_Text component2 = gameObject.transform.Find("res_name").GetComponent<TMP_Text>();
		TMP_Text component3 = gameObject.transform.Find("res_amount").GetComponent<TMP_Text>();
		UITooltip component4 = gameObject.GetComponent<UITooltip>();
		component.sprite = piece.m_craftingStation.m_icon;
		component2.text = Localization.instance.Localize(piece.m_craftingStation.m_name);
		component4.m_text = piece.m_craftingStation.m_name;
		if (craftingStation != null || NoWorkbenchRequired)
		{
			if (craftingStation != null)
			{
				craftingStation.ShowAreaMarker();
			}
			component.color = Color.white;
			component3.text = "";
			component3.color = Color.white;
		}
		else
		{
			component.color = Color.gray;
			component3.text = Localization.instance.Localize("$menu_none");
			component3.color = ((Mathf.Sin(Time.time * 10f) > 0f) ? Color.red : Color.white);
		}
	}

	public bool SetupRequirement(Transform elementRoot, Piece.Requirement req, int currentAmount)
	{
		Image component = elementRoot.transform.Find("res_icon").GetComponent<Image>();
		TMP_Text component2 = elementRoot.transform.Find("res_name").GetComponent<TMP_Text>();
		TMP_Text component3 = elementRoot.transform.Find("res_amount").GetComponent<TMP_Text>();
		UITooltip component4 = elementRoot.GetComponent<UITooltip>();
		if (req.m_resItem != null)
		{
			component.gameObject.SetActive(value: true);
			component2.gameObject.SetActive(value: true);
			component3.gameObject.SetActive(value: true);
			component.sprite = req.m_resItem.m_itemData.GetIcon();
			component.color = Color.white;
			component4.m_text = Localization.instance.Localize(req.m_resItem.m_itemData.m_shared.m_name);
			component2.text = Localization.instance.Localize(req.m_resItem.m_itemData.m_shared.m_name);
			int amount = req.GetAmount(0);
			if (amount <= 0)
			{
				InventoryGui.HideRequirement(elementRoot);
				return false;
			}
			string resourceName = GetResourceName(req);
			bool flag = GetInventories(Player.m_localPlayer).Exists((IInventory inv) => inv.HaveItem(resourceName));
			int num = amount - currentAmount;
			component3.text = currentAmount + "/" + amount;
			if (num > 0 && !flag && !FreeBuild)
			{
				component.color = Color.gray;
				component3.color = ((Mathf.Sin(Time.time * 10f) > 0f) ? Color.red : Color.white);
			}
			else
			{
				component.color = Color.white;
				component3.color = Color.white;
			}
		}
		return true;
	}

	public List<IInventory> GetInventories(Humanoid player)
	{
		return new List<IInventory>
		{
			new StandardInventory(player.GetInventory())
		};
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (user != Player.m_localPlayer || !PlanAuthority.Ready) return false;
		if (hold && Time.time - m_lastUseTime < m_holdRepeatInterval) return false;
		bool free = Player.m_localPlayer.m_noPlacementCost;
		PlanAuthority.Interact(free ? PlanAction.Plan | PlanAction.Free : PlanAction.Plan, m_nView, () =>
		{
			if (Owned && Player.m_localPlayer.m_noPlacementCost == free) InteractOwned(user, hold);
		});
		return true;
	}

	private bool InteractOwned(Humanoid user, bool hold)
	{
		if (!(user is Player player))
		{
			return false;
		}
		if (player.m_noPlacementCost)
		{
			Build(player.GetPlayerID(), true);
			return false;
		}
		if (hold)
		{
			if (Time.time - m_lastUseTime < m_holdRepeatInterval)
			{
				return false;
			}
			m_lastUseTime = Time.time;
			bool flag = false;
			{
				foreach (IInventory inventory in GetInventories(user))
				{
					flag |= AddAllMaterials(inventory);
				}
				return flag;
			}
		}
		List<IInventory> inventories = GetInventories(user);
		Piece.Requirement[] resources = originalPiece.m_resources;
		foreach (Piece.Requirement req in resources)
		{
			if (GetRemaining(req) <= 0)
			{
				continue;
			}
			string resourceName = GetResourceName(req);
			foreach (IInventory item in inventories)
			{
				if (item.HaveItem(resourceName))
				{
					return Deposit(item, resourceName, 1);
				}
			}
		}
		if (!HasAllResources())
		{
			user.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return false;
		}
		if (user.GetInventory().GetItem("$item_plan_hammer") == null)
		{
			user.Message(MessageHud.MessageType.Center, "$message_plan_piece_need_hammer");
			return false;
		}
		if ((bool)originalPiece.m_craftingStation)
		{
			CraftingStation craftingStation = CraftingStation.HaveBuildStationInRange(originalPiece.m_craftingStation.m_name, user.transform.position);
			if (!craftingStation && !NoWorkbenchRequired)
			{
				user.Message(MessageHud.MessageType.Center, "$msg_missingstation");
				return false;
			}
		}
		if (!HasSupport())
		{
			user.Message(MessageHud.MessageType.Center, "$message_plan_piece_not_enough_support");
			return false;
		}
		Build(player.GetPlayerID());
		return false;
	}

	public bool HasSupport()
	{
		return hasSupport;
	}

	internal void Build(long playerID, bool free = false)
	{
		if (!Owned || (!free && (!HasAllResources() || !CalculateSupported(confirm: true)))) return;
		completed = true;
		SpawnPiece(gameObject, playerID, transform.position, transform.rotation, originalPiece.gameObject,
			m_nView.GetZDO().GetString(AllInOne.SaveKeys.PlanText));
		Refund(all: free);
		ZNetScene.instance.Destroy(gameObject);
	}

	private bool Deposit(IInventory inventory, string resourceName, int amount)
	{
		if (!Owned || amount <= 0) return false;
		if (inventory is AllInOne.PlanBuildBridge.Chest chest)
			return chest.Request(new Dictionary<string, int> { [resourceName] = amount });
		int before = inventory.CountItems(resourceName);
		if (before < amount) return false;
		inventory.RemoveItem(resourceName, amount);
		int removed = Math.Min(amount, before - inventory.CountItems(resourceName));
		if (removed <= 0) return false;
		AddResource(resourceName, removed);
		return true;
	}

	public bool AddAllMaterials(IInventory inventory)
	{
		if (inventory is AllInOne.PlanBuildBridge.Chest chest) return chest.Request(GetRemaining());
		bool result = false;
		Piece.Requirement[] resources = originalPiece.m_resources;
		foreach (Piece.Requirement req in resources)
		{
			string resourceName = GetResourceName(req);
			int remaining = GetRemaining(req);
			if (remaining > 0 && inventory.HaveItem(resourceName))
			{
				int num = Math.Min(remaining, inventory.CountItems(resourceName));
				if (num > 0)
				{
					result |= Deposit(inventory, resourceName, num);
				}
			}
		}
		return result;
	}

	public Dictionary<string, int> GetRemaining()
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		if (FreeBuild)
		{
			return dictionary;
		}
		Piece.Requirement[] resources = originalPiece.m_resources;
		foreach (Piece.Requirement req in resources)
		{
			dictionary.Add(GetResourceName(req), GetRemaining(req));
		}
		return dictionary;
	}

	private int GetRemaining(Piece.Requirement req)
	{
		if (FreeBuild)
		{
			return 0;
		}
		int resourceCount = GetResourceCount(req);
		return req.m_amount - resourceCount;
	}

	private int GetResourceCount(Piece.Requirement req)
	{
		return GetResourceCount(GetResourceName(req));
	}

	private static string GetResourceName(Piece.Requirement req)
	{
		return req.m_resItem.m_itemData.m_shared.m_name;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		Piece.Requirement[] resources = originalPiece.m_resources;
		foreach (Piece.Requirement req in resources)
		{
			string resourceName = GetResourceName(req);
			if (!(resourceName != item.m_shared.m_name) && GetRemaining(req) > 0)
			{
				PlanAuthority.Interact(PlanAction.Plan, m_nView, () =>
				{
					if (!Owned || GetRemaining(req) <= 0 || !user.GetInventory().ContainsItem(item) || item.m_stack < 1) return;
					user.GetInventory().RemoveOneItem(item);
					AddResource(resourceName, 1);
				});
				return true;
			}
		}
		return false;
	}

	private void Refund(bool all)
	{
		Vector3 position = base.transform.position + Vector3.up * originalPiece.m_returnResourceHeightOffset;
		Container container = null;
		Piece.Requirement[] resources = originalPiece.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			string resourceName = GetResourceName(requirement);
			int num = GetResourceCount(resourceName);
			if (!all)
			{
				num -= requirement.m_amount;
			}
			while (num > 0)
			{
				if ((bool)originalPiece.m_destroyedLootPrefab)
				{
					ItemDrop.ItemData itemData = requirement.m_resItem.m_itemData.Clone();
					itemData.m_dropPrefab = requirement.m_resItem.gameObject;
					itemData.m_stack = Mathf.Min(num, itemData.m_shared.m_maxStackSize);
					num -= itemData.m_stack;
					if (container == null || !container.GetInventory().HaveEmptySlot())
					{
						container = UnityEngine.Object.Instantiate(originalPiece.m_destroyedLootPrefab, position, Quaternion.identity).GetComponent<Container>();
					}
					container.GetInventory().AddItem(itemData);
				}
				else
				{
					ItemDrop component = UnityEngine.Object.Instantiate(requirement.m_resItem.gameObject, position, Quaternion.identity).GetComponent<ItemDrop>();
					component.SetStack(Mathf.Min(num, component.m_itemData.m_shared.m_maxStackSize));
					ItemDrop.OnCreateNew(component);
					num -= component.m_itemData.m_stack;
				}
			}
		}
	}

	internal void Remove()
	{
		m_wearNTear.Remove();
	}

	public bool HasAllResources()
	{
		if (FreeBuild)
		{
			return true;
		}
		Piece.Requirement[] resources = originalPiece.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			string resourceName = GetResourceName(requirement);
			int resourceCount = GetResourceCount(resourceName);
			if (resourceCount < requirement.m_amount)
			{
				return false;
			}
		}
		return true;
	}

	internal void AddResource(string resource, int amount)
	{
		int resourceCount = GetResourceCount(resource);
		SetResourceCount(resource, resourceCount + amount);
	}

	private void SetResourceCount(string resource, int count)
	{
		m_nView.GetZDO().Set(zdoPlanResource + "_" + resource, count);
	}

	private int GetResourceCount(string resource)
	{
		if (!m_nView.IsValid())
		{
			return 0;
		}
		return m_nView.GetZDO().GetInt(zdoPlanResource + "_" + resource);
	}

	internal static GameObject SpawnPiece(GameObject originatingObject, long creatorID, Vector3 position, Quaternion rotation, GameObject prefab, string additionalInfo)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
		OnPieceReplaced(originatingObject, gameObject);
		if (creatorID == Player.m_localPlayer?.GetPlayerID())
		{
			CraftingStation componentInChildren = gameObject.GetComponentInChildren<CraftingStation>();
			if ((bool)componentInChildren)
			{
				Player.m_localPlayer.AddKnownStation(componentInChildren);
			}
			PrivateArea component = gameObject.GetComponent<PrivateArea>();
			if ((bool)component)
			{
				component.Setup(Game.instance.GetPlayerProfile().GetName());
			}
			if (gameObject.TryGetComponent<Piece>(out var component2))
			{
				component2.m_placeEffect.Create(gameObject.transform.position, gameObject.transform.rotation, gameObject.transform);
			}
			Game.instance.GetPlayerProfile().IncrementStat(PlayerStatType.Builds);
		}
		WearNTear component3 = gameObject.GetComponent<WearNTear>();
		if ((bool)component3)
		{
			component3.OnPlaced();
		}
		TextReceiver component4 = gameObject.GetComponent<TextReceiver>();
		if (component4 != null && !string.IsNullOrEmpty(additionalInfo))
		{
			component4.SetText(additionalInfo);
		}
		ItemDrop component5 = gameObject.GetComponent<ItemDrop>();
		if (component5 != null)
		{
			component5.MakePiece(sendRPC: true);
		}
		gameObject.GetComponent<Piece>().SetCreator(creatorID, PlatformUserID.None);
		return gameObject;
	}

	internal static void OnPieceReplaced(GameObject originatingPiece, GameObject placedPiece)
	{
	}

	[HarmonyPatch(typeof(WearNTear), "Damage")]
	[HarmonyPrefix]
	private static bool WearNTear_Damage_Prefix(WearNTear __instance)
	{
		if ((bool)__instance.GetComponent<PlanPiece>())
		{
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(WearNTear), "GetSupport")]
	[HarmonyPrefix]
	private static bool WearNTear_GetSupport_Prefix(WearNTear __instance, ref float __result)
	{
		if ((bool)__instance.GetComponent<PlanPiece>())
		{
			__result = 0f;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(WearNTear), "HaveSupport")]
	[HarmonyPrefix]
	private static bool WearNTear_HaveSupport_Prefix(WearNTear __instance, ref bool __result)
	{
		if ((bool)__instance.GetComponent<PlanPiece>())
		{
			__result = true;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(WearNTear), "UpdateSupport")]
	[HarmonyPostfix]
	private static void WearNTear_UpdateSupport_Postfix(WearNTear __instance)
	{
		if (__instance.m_nview && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && __instance.GetComponent<PlanPiece>())
		{
			__instance.m_nview.GetZDO().Set(ZDOVars.s_support, __instance.m_support);
		}
	}

	[HarmonyPatch(typeof(WearNTear), "ResetHighlight")]
	[HarmonyPrefix]
	private static bool WearNTear_ResetHighlight_Prefix(WearNTear __instance)
	{
		if (__instance.m_oldMaterials == null)
		{
			return true;
		}
		IEnumerable<WearNTear.OldMeshData> enumerable = __instance.m_oldMaterials.Where((WearNTear.OldMeshData mat) => mat.m_renderer);
		foreach (WearNTear.OldMeshData oldMaterial in enumerable)
		{
			Material[] materials = oldMaterial.m_renderer.materials;
			var enumerable2 = materials.Select((Material mat, int idx) => new
			{
				Material = mat,
				OriginalColor = oldMaterial.m_color[idx],
				OriginalEmissionColor = oldMaterial.m_emissiveColor[idx]
			});
			foreach (var item in enumerable2)
			{
				item.Material.SetColor("_EmissionColor", item.OriginalEmissionColor);
				item.Material.color = item.OriginalColor;
			}
		}
		__instance.m_oldMaterials = null;
		return true;
	}

	[HarmonyPatch(typeof(WearNTear), "Highlight")]
	[HarmonyPrefix]
	private static bool WearNTear_Highlight_Prefix(WearNTear __instance)
	{
		if (!PlanCrystalPrefab.ShowRealTextures && __instance.TryGetComponent<PlanPiece>(out var component))
		{
			component.Highlight();
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(WearNTear), "Destroy")]
	[HarmonyPrefix]
	private static bool WearNTear_Destroy_Prefix(WearNTear __instance, HitData hitData)
	{
		if ((bool)__instance.m_nview && __instance.m_nview.IsOwner() && (hitData != null || __instance.m_support <= 0f) && PlanDB.Instance.FindPlanByPrefabName(__instance.name, out var planPiecePrefab))
		{
			foreach (PlanTotem allPlanTotem in PlanTotem.m_allPlanTotems)
			{
				if (allPlanTotem.GetEnabled() && PlanAuthority.Ready && PlanAuthority.Allows(planPiecePrefab.OriginalPiece.gameObject, false))
				{
					GameObject go = __instance.gameObject;
					if (allPlanTotem.InRange(go))
					{
						allPlanTotem.Replace(go, planPiecePrefab);
						break;
					}
				}
			}
		}
		return true;
	}
}
