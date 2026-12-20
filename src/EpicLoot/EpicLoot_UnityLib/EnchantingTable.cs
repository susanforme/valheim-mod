using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.CraftingV2;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class EnchantingTable : MonoBehaviour, Hoverable, Interactable
{
	private class PendingUpgrade
	{
		public EnchantingFeatureUpgradeRequest Request;

		public Player Requester;

		public float SentTime;
	}

	public const string PrefabName = "piece_enchantingtable";

	public const float UseDistance = 2.7f;

	public const string DisplayNameLocID = "mod_epicloot_assets_enchantingtable";

	public const int FeatureUnavailableSentinel = -2;

	public const int FeatureLockedSentinel = -1;

	public const int FeatureLevelOne = 1;

	public GameObject EnchantingUIPrefab;

	private const float UpgradeResponseTimeout = 20f;

	private static readonly List<PendingUpgrade> _upgradeRequests = new List<PendingUpgrade>();

	private static readonly EnchantingFeature[] Features = (EnchantingFeature[])Enum.GetValues(typeof(EnchantingFeature));

	private ZNetView _nview;

	private Player _interactingPlayer;

	private readonly int[] _knownLevels = new int[Features.Length];

	private uint _knownDataRevision;

	public EnchantingTableStash Stash { get; private set; }

	public event Action<EnchantingFeature, int> OnFeatureLevelChanged;

	public event Action OnAnyFeatureLevelChanged;

	public bool Interact(Humanoid user, bool repeat, bool alt)
	{
		if (repeat || user != Player.m_localPlayer || !InUseDistance(user))
		{
			return false;
		}
		EnchantingTableUI.Show(this);
		_interactingPlayer = Player.m_localPlayer;
		return false;
	}

	public void Start()
	{
		_nview = GetComponent<ZNetView>();
		if (!(_nview == null) && _nview.IsValid())
		{
			_nview.Register<ZDOID, int, int>("el.TableUpgradeRequest", RPC_TableUpgradeRequest);
			_nview.Register<ZDOID, int, int, bool>("el.TableUpgradeResponse", RPC_TableUpgradeResponse);
			Stash = new EnchantingTableStash(this, _nview);
			InitFeatureLevels();
			SyncFeatureLevels(raiseEvents: false);
			Refresh();
		}
	}

	public void RequestTableUpgrade(EnchantingFeature feature, int toLevel, Action<bool> responseCallback)
	{
		ZDOID uid = _nview.GetZDO().m_uid;
		_upgradeRequests.Add(new PendingUpgrade
		{
			Request = new EnchantingFeatureUpgradeRequest
			{
				TableZDO = uid,
				Feature = feature,
				ToLevel = toLevel,
				ResponseCallback = responseCallback
			},
			Requester = Player.m_localPlayer,
			SentTime = Time.time
		});
		_nview.InvokeRPC("el.TableUpgradeRequest", uid, (int)feature, toLevel);
	}

	private void RPC_TableUpgradeRequest(long sender, ZDOID tableZDO, int featureI, int toLevel)
	{
		if (_nview.IsOwner())
		{
			if (IsFeatureAvailable((EnchantingFeature)featureI) && toLevel == GetFeatureLevel((EnchantingFeature)featureI) + 1)
			{
				SetFeatureLevel((EnchantingFeature)featureI, toLevel);
				_nview.InvokeRPC(sender, "el.TableUpgradeResponse", tableZDO, featureI, toLevel, true);
			}
			else
			{
				_nview.InvokeRPC(sender, "el.TableUpgradeResponse", tableZDO, featureI, toLevel, false);
			}
		}
	}

	private void RPC_TableUpgradeResponse(long sender, ZDOID tableZDO, int featureI, int toLevel, bool success)
	{
		foreach (PendingUpgrade item in _upgradeRequests.ToList())
		{
			EnchantingFeatureUpgradeRequest request = item.Request;
			if (request.TableZDO == tableZDO && request.Feature == (EnchantingFeature)featureI && request.ToLevel == toLevel)
			{
				_upgradeRequests.Remove(item);
				SettleUpgradeRequest(request, success);
			}
		}
	}

	private static void SettleUpgradeRequest(EnchantingFeatureUpgradeRequest request, bool success)
	{
		request.ResponseCallback?.Invoke(success);
		if (!(Player.m_localPlayer == null))
		{
			EnchantingFeature feature = request.Feature;
			if (!success)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_upgradefailedmessage", EnchantingTableUpgrades.GetFeatureName(feature)));
			}
			else if (request.ToLevel == 0)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_unlockmessage", EnchantingTableUpgrades.GetFeatureName(feature)));
			}
			else
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_upgrademessage", EnchantingTableUpgrades.GetFeatureName(feature), request.ToLevel.ToString()));
			}
		}
	}

	private static void ExpireUpgradeRequests()
	{
		if (_upgradeRequests.Count == 0)
		{
			return;
		}
		float time = Time.time;
		for (int num = _upgradeRequests.Count - 1; num >= 0; num--)
		{
			PendingUpgrade pendingUpgrade = _upgradeRequests[num];
			if (!(time - pendingUpgrade.SentTime < 20f))
			{
				_upgradeRequests.RemoveAt(num);
				if (!(pendingUpgrade.Requester == null) && !(pendingUpgrade.Requester != Player.m_localPlayer))
				{
					EnchantingFeatureUpgradeRequest request = pendingUpgrade.Request;
					SettleUpgradeRequest(request, ReadFeatureLevel(request.TableZDO, request.Feature) >= request.ToLevel);
				}
			}
		}
	}

	private static int ReadFeatureLevel(ZDOID tableZDO, EnchantingFeature feature)
	{
		ZDO zDO = ZDOMan.instance?.GetZDO(tableZDO);
		if (zDO == null)
		{
			return -2;
		}
		int num = zDO.GetInt(FormatFeatureName(feature.ToString()), -2);
		if (num != -2)
		{
			return num - 1;
		}
		return -2;
	}

	public void Update()
	{
		ExpireUpgradeRequests();
		if (_nview != null && _nview.IsValid() && _nview.GetZDO().DataRevision != _knownDataRevision)
		{
			SyncFeatureLevels(raiseEvents: true);
		}
		Stash?.Update();
		if (_interactingPlayer != null && EnchantingTableUI.instance != null && EnchantingTableUI.instance.isActiveAndEnabled && !InUseDistance(_interactingPlayer))
		{
			EnchantingTableUI.Hide();
			_interactingPlayer = null;
		}
	}

	private void SyncFeatureLevels(bool raiseEvents)
	{
		_knownDataRevision = _nview.GetZDO().DataRevision;
		bool flag = false;
		EnchantingFeature[] features = Features;
		foreach (EnchantingFeature enchantingFeature in features)
		{
			int featureLevel = GetFeatureLevel(enchantingFeature);
			if (_knownLevels[(int)enchantingFeature] != featureLevel)
			{
				_knownLevels[(int)enchantingFeature] = featureLevel;
				flag = true;
				if (raiseEvents)
				{
					OnFeatureLevelChanged?.Invoke(enchantingFeature, featureLevel);
				}
			}
		}
		if (flag & raiseEvents)
		{
			OnAnyFeatureLevelChanged?.Invoke();
		}
	}

	public void Refresh()
	{
		OnAnyFeatureLevelChanged?.Invoke();
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public bool InUseDistance(Humanoid human)
	{
		return Vector3.Distance(human.transform.position, transform.position) < 2.7f;
	}

	public string GetHoverText()
	{
		if (InUseDistance(Player.m_localPlayer))
		{
			return Localization.instance.Localize("$mod_epicloot_assets_enchantingtable\n[<color=yellow><b>$KEY_Use</b></color>] $piece_use");
		}
		return Localization.instance.Localize("<color=#808080ff>$piece_toofar</color>");
	}

	public string GetHoverName()
	{
		return "mod_epicloot_assets_enchantingtable";
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	private static string FormatFeatureName(string featureName)
	{
		return string.Format("el.et.v1." + featureName);
	}

	private void InitFeatureLevels()
	{
		if (_nview == null || !_nview.IsValid() || !_nview.IsOwner())
		{
			return;
		}
		foreach (EnchantingFeature value in Enum.GetValues(typeof(EnchantingFeature)))
		{
			string featureName = value.ToString();
			if (_nview.GetZDO().GetInt(FormatFeatureName(featureName), -888) < 0)
			{
				_nview.GetZDO().Set(FormatFeatureName(featureName), GetDefaultFeatureLevel(value) + 1);
			}
		}
	}

	public static int GetDefaultFeatureLevel(EnchantingFeature feature)
	{
		if (!EnchantingUIController.UpgradesActive(feature, out var featureActive))
		{
			if (!featureActive)
			{
				return -2;
			}
			return 1;
		}
		if (!featureActive)
		{
			return -2;
		}
		if (EnchantingTableUpgrades.Config.DefaultFeatureLevels.TryGetValue(feature, out var value))
		{
			return value;
		}
		if (feature != EnchantingFeature.Storage)
		{
			return -2;
		}
		return -1;
	}

	public int GetFeatureLevel(EnchantingFeature feature)
	{
		if (_nview == null || _nview.GetZDO() == null)
		{
			return -2;
		}
		if (!EnchantingUIController.UpgradesActive(feature, out var featureActive))
		{
			if (!featureActive)
			{
				return -2;
			}
			return 1;
		}
		if (!featureActive)
		{
			return -2;
		}
		string featureName = feature.ToString();
		int num = _nview.GetZDO().GetInt(FormatFeatureName(featureName), -2);
		if (num != -2)
		{
			return num - 1;
		}
		return -2;
	}

	public void SetFeatureLevel(EnchantingFeature feature, int level)
	{
		if (!(_nview == null))
		{
			int value;
			if (!EnchantingUIController.UpgradesActive(feature, out var featureActive))
			{
				level = (featureActive ? 1 : (-2));
			}
			else if (level > ((!EnchantingTableUpgrades.Config.MaximumFeatureLevels.TryGetValue(feature, out value)) ? 1 : value))
			{
				return;
			}
			string featureName = feature.ToString();
			_nview.GetZDO().Set(FormatFeatureName(featureName), level + 1);
			_knownLevels[(int)feature] = level;
			OnFeatureLevelChanged?.Invoke(feature, level);
			OnAnyFeatureLevelChanged?.Invoke();
		}
	}

	public bool IsFeatureAvailable(EnchantingFeature feature)
	{
		return GetFeatureLevel(feature) > -2;
	}

	public bool IsFeatureLocked(EnchantingFeature feature)
	{
		return GetFeatureLevel(feature) == -1;
	}

	public bool IsFeatureUnlocked(EnchantingFeature feature)
	{
		return GetFeatureLevel(feature) > -1;
	}

	public bool IsFeatureMaxLevel(EnchantingFeature feature)
	{
		return GetFeatureLevel(feature) == EnchantingTableUpgrades.GetFeatureMaxLevel(feature);
	}

	public List<InventoryItemListElement> GetFeatureUnlockCost(EnchantingFeature feature)
	{
		if (IsFeatureUnlocked(feature))
		{
			Debug.LogWarning("[EpicLoot] Warning: " + $"tried to get unlock cost for a feature that is already unlocked! ({feature})");
		}
		return EnchantingTableUpgrades.GetUpgradeCost(feature, 0);
	}

	public List<InventoryItemListElement> GetFeatureUpgradeCost(EnchantingFeature feature)
	{
		if (IsFeatureLocked(feature) || !IsFeatureAvailable(feature))
		{
			Debug.LogWarning("[EpicLoot] Warning: " + $"tried to get enchanting feature unlock cost for a feature that is locked or unavailable! ({feature})");
		}
		int featureLevel = GetFeatureLevel(feature);
		return EnchantingTableUpgrades.GetUpgradeCost(feature, featureLevel + 1);
	}

	public Tuple<float, float> GetFeatureValue(EnchantingFeature feature, int level)
	{
		if (!IsFeatureAvailable(feature))
		{
			return new Tuple<float, float>(float.NaN, float.NaN);
		}
		if (level < 0 || level > EnchantingTableUpgrades.GetFeatureMaxLevel(feature))
		{
			return new Tuple<float, float>(float.NaN, float.NaN);
		}
		List<float[]> list = feature switch
		{
			EnchantingFeature.Sacrifice => EnchantingTableUpgrades.Config.UpgradeValues.Sacrifice,
			EnchantingFeature.ConvertMaterials => EnchantingTableUpgrades.Config.UpgradeValues.ConvertMaterials,
			EnchantingFeature.Enchant => EnchantingTableUpgrades.Config.UpgradeValues.Enchant,
			EnchantingFeature.Augment => EnchantingTableUpgrades.Config.UpgradeValues.Augment,
			EnchantingFeature.Disenchant => EnchantingTableUpgrades.Config.UpgradeValues.Disenchant,
			EnchantingFeature.Rune => EnchantingTableUpgrades.Config.UpgradeValues.Rune,
			EnchantingFeature.Storage => EnchantingTableUpgrades.Config.UpgradeValues.Storage,
			_ => throw new ArgumentOutOfRangeException("feature", feature, null),
		};
		if (list == null || level >= list.Count)
		{
			return new Tuple<float, float>(float.NaN, float.NaN);
		}
		float[] array = list[level];
		if (array.Length == 1)
		{
			return new Tuple<float, float>(array[0], float.NaN);
		}
		if (array.Length >= 2)
		{
			return new Tuple<float, float>(array[0], array[1]);
		}
		return new Tuple<float, float>(float.NaN, float.NaN);
	}

	public Tuple<float, float> GetFeatureCurrentValue(EnchantingFeature feature)
	{
		return GetFeatureValue(feature, GetFeatureLevel(feature));
	}
}
