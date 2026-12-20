using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Biomes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure;

[RequireComponent(typeof(Minimap))]
public class MinimapController : MonoBehaviour
{
	private readonly struct PanelLayout(RectTransform rect)
	{
		private readonly RectTransform _rect = rect;

		private readonly Vector2 _sizeDelta = rect.sizeDelta;

		private readonly Vector3 _localPosition = rect.localPosition;

		public void Restore()
		{
			if (!(_rect == null))
			{
				_rect.sizeDelta = _sizeDelta;
				_rect.localPosition = _localPosition;
			}
		}
	}

	private static readonly Queue<PinJob> MinimapPinQueue = new Queue<PinJob>();

	private Minimap _minimap;

	public const float AreaScale = 2.1f;

	public const float PinDetailZoom = 0.1f;

	private const float RewardIconSize = 20f;

	private const float RewardRowGap = 2f;

	public static readonly Dictionary<Tuple<int, Heightmap.Biome>, AreaPinInfo> TreasureMapPins = new Dictionary<Tuple<int, Heightmap.Biome>, AreaPinInfo>();

	public static readonly Dictionary<string, AreaPinInfo> BountyPins = new Dictionary<string, AreaPinInfo>();

	public static bool DebugMode;

	private static AdventurePinFilter _bountyPinFilter;

	private static AdventurePinFilter _treasurePinFilter;

	private static readonly List<PanelLayout> VanillaPanelLayout = new List<PanelLayout>();

	private static readonly Color VanillaAreaFill = new Color32(byte.MaxValue, 15, 0, 112);

	private static readonly Color GoldAreaRim = new Color32(245, 218, 83, byte.MaxValue);

	private static Sprite _goldAreaSprite;

	public static float AreaWorldSize => Mathf.Max(0f, AdventureDataManager.Config.TreasureMap.MinimapAreaRadius) * 2.1f;

	public static float AreaRadius => AreaWorldSize * 0.5f;

	public virtual void Awake()
	{
		_minimap = GetComponent<Minimap>();
	}

	private void Start()
	{
		RegisterPinTypes();
		SetupPinFilters();
		RefreshAdventurePinFilters();
	}

	public virtual void Update()
	{
		if (!(Player.m_localPlayer == null))
		{
			while (MinimapPinQueue.Any())
			{
				ProcessMinimapPinTask(MinimapPinQueue.Dequeue());
			}
			UpdatePinDetails();
		}
	}

	private void UpdatePinDetails()
	{
		bool flag = _minimap.LargeZoom <= 0.1f;
		foreach (AreaPinInfo value in BountyPins.Values)
		{
			if (value.RewardRow != null)
			{
				if (value.RewardRow.activeSelf != flag)
				{
					value.RewardRow.SetActive(flag);
				}
			}
			else if (flag && value.Rewards != null && value.Rewards.Count != 0)
			{
				TMP_Text tMP_Text = value.Pin?.m_NamePinData?.PinNameText;
				if (tMP_Text != null && tMP_Text.gameObject.activeInHierarchy)
				{
					value.RewardRow = CreateRewardRow(tMP_Text, value.Rewards);
				}
			}
		}
	}

	private static GameObject CreateRewardRow(TMP_Text label, List<KeyValuePair<Sprite, int>> rewards)
	{
		label.ForceMeshUpdate();
		Bounds textBounds = label.textBounds;
		RectTransform rectTransform = CreateLayoutRow("EpicLootBountyRewards", label.rectTransform, 8f);
		rectTransform.gameObject.SetActive(value: false);
		rectTransform.anchorMin = label.rectTransform.pivot;
		rectTransform.anchorMax = label.rectTransform.pivot;
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(textBounds.center.x, textBounds.min.y - 2f);
		ContentSizeFitter contentSizeFitter = rectTransform.gameObject.AddComponent<ContentSizeFitter>();
		contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		foreach (KeyValuePair<Sprite, int> reward in rewards)
		{
			RectTransform parent = CreateLayoutRow("Reward", rectTransform, 2f);
			Image image = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
			image.transform.SetParent(parent, worldPositionStays: false);
			image.sprite = reward.Key;
			image.preserveAspect = true;
			image.raycastTarget = false;
			LayoutElement layoutElement = image.gameObject.AddComponent<LayoutElement>();
			layoutElement.preferredWidth = 20f;
			layoutElement.preferredHeight = 20f;
			GameObject gameObject = new GameObject("Count", typeof(RectTransform));
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.font = label.font;
			textMeshProUGUI.fontSharedMaterial = label.fontSharedMaterial;
			textMeshProUGUI.fontSize = label.fontSize;
			textMeshProUGUI.color = label.color;
			textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.text = reward.Value.ToString();
		}
		rectTransform.gameObject.SetActive(value: true);
		return rectTransform.gameObject;
	}

	private static RectTransform CreateLayoutRow(string name, RectTransform parent, float spacing)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = spacing;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = false;
		return (RectTransform)gameObject.transform;
	}

	private void OnDestroy()
	{
		MinimapPinQueue.Clear();
		TreasureMapPins.Clear();
		BountyPins.Clear();
		_bountyPinFilter?.Destroy();
		_treasurePinFilter?.Destroy();
		_bountyPinFilter = null;
		_treasurePinFilter = null;
		VanillaPanelLayout.Clear();
	}

	private void RegisterPinTypes()
	{
		bool[] array = _minimap.m_visibleIconTypes ?? Enumerable.Repeat(element: true, Enum.GetValues(typeof(Minimap.PinType)).Length).ToArray();
		EpicLoot.BountyPinType = (Minimap.PinType)array.Length;
		EpicLoot.TreasureMapPinType = (Minimap.PinType)(array.Length + 1);
		bool[] array2 = new bool[array.Length + 2];
		Array.Copy(array, array2, array.Length);
		array2[(int)EpicLoot.BountyPinType] = true;
		array2[(int)EpicLoot.TreasureMapPinType] = true;
		_minimap.m_visibleIconTypes = array2;
		_minimap.m_icons.Add(new Minimap.SpriteData
		{
			m_name = EpicLoot.BountyPinType,
			m_icon = EpicAssets.MapIconBounty
		});
		_minimap.m_icons.Add(new Minimap.SpriteData
		{
			m_name = EpicLoot.TreasureMapPinType,
			m_icon = EpicAssets.MapIconTreasureMap
		});
	}

	private void SetupPinFilters()
	{
		if (_minimap.m_selectedIconDeath == null || _minimap.m_selectedIconBoss == null)
		{
			EpicLoot.LogError("Could not find the minimap pin filter panel, adventure pins cannot be filtered!");
			return;
		}
		_bountyPinFilter = new AdventurePinFilter(_minimap, EpicLoot.BountyPinType, EpicAssets.MapIconBounty, "$mod_epicloot_merchant_bounties");
		_treasurePinFilter = new AdventurePinFilter(_minimap, EpicLoot.TreasureMapPinType, EpicAssets.MapIconTreasureMap, "$mod_epicloot_merchant_treasuremaps");
	}

	private static void LayoutPinFilterPanel()
	{
		RestorePinFilterPanel();
		int num = ((_bountyPinFilter?.Active ?? false) ? 1 : 0) + ((_treasurePinFilter?.Active ?? false) ? 1 : 0);
		if (num > 0)
		{
			GrowPinFilterPanel(num);
		}
	}

	private static void GrowPinFilterPanel(int addedIcons)
	{
		Minimap instance = Minimap.instance;
		if (instance == null || instance.m_selectedIconDeath == null || instance.m_selectedIconBoss == null || !(instance.m_selectedIconDeath.transform.parent is RectTransform rectTransform) || !(instance.m_selectedIconBoss.transform.parent is RectTransform rectTransform2) || !(rectTransform.parent is RectTransform rectTransform3) || rectTransform3.parent == null)
		{
			return;
		}
		float num = (rectTransform2.anchoredPosition.y - rectTransform.anchoredPosition.y) * (float)addedIcons;
		if (num == 0f)
		{
			return;
		}
		bool flag = num > 0f;
		float num2 = Mathf.Abs(num);
		float num3 = rectTransform3.localPosition.y + (flag ? rectTransform3.rect.yMax : rectTransform3.rect.yMin);
		float num4 = rectTransform3.localPosition.x + rectTransform3.rect.center.x;
		float width = rectTransform3.rect.width;
		Capture(rectTransform3);
		rectTransform3.sizeDelta += new Vector2(0f, num2);
		rectTransform3.anchoredPosition += new Vector2(0f, flag ? (num2 * rectTransform3.pivot.y) : ((0f - num2) * (1f - rectTransform3.pivot.y)));
		List<RectTransform> list = new List<RectTransform> { rectTransform3 };
		foreach (RectTransform item in rectTransform3.parent.Cast<Transform>().OfType<RectTransform>())
		{
			if (!(item == rectTransform3) && !(item.rect.width > width * 2f) && !(Mathf.Abs(item.localPosition.x + item.rect.center.x - num4) > width * 0.5f))
			{
				float num5 = item.localPosition.y + (flag ? item.rect.yMin : item.rect.yMax);
				if (!(flag ? (num5 < num3) : (num5 > num3)))
				{
					Capture(item);
					item.localPosition += new Vector3(0f, flag ? num2 : (0f - num2), 0f);
					list.Add(item);
				}
			}
		}
		KeepIconColumnOnMap(instance, list);
	}

	private static void KeepIconColumnOnMap(Minimap minimap, List<RectTransform> column)
	{
		if (minimap.m_mapImageLarge == null)
		{
			return;
		}
		Vector3[] array = new Vector3[4];
		minimap.m_mapImageLarge.rectTransform.GetWorldCorners(array);
		float y = array[0].y;
		float y2 = array[1].y;
		float num = float.MaxValue;
		float num2 = float.MinValue;
		foreach (RectTransform item in column)
		{
			item.GetWorldCorners(array);
			num = Mathf.Min(num, array[0].y);
			num2 = Mathf.Max(num2, array[1].y);
		}
		float num3 = y2 - num2;
		float num4 = num - y;
		float num5 = 0f;
		if (num4 < 0f)
		{
			num5 = Mathf.Min(0f - num4, Mathf.Max(0f, num3));
		}
		else if (num3 < 0f)
		{
			num5 = 0f - Mathf.Min(0f - num3, Mathf.Max(0f, num4));
		}
		if (num5 == 0f)
		{
			return;
		}
		foreach (RectTransform item2 in column)
		{
			item2.position += new Vector3(0f, num5, 0f);
		}
	}

	private static void Capture(RectTransform rect)
	{
		VanillaPanelLayout.Add(new PanelLayout(rect));
	}

	private static void RestorePinFilterPanel()
	{
		foreach (PanelLayout item in VanillaPanelLayout)
		{
			item.Restore();
		}
		VanillaPanelLayout.Clear();
	}

	private static void RebuildSelectedIcons()
	{
		Minimap instance = Minimap.instance;
		if (instance == null)
		{
			return;
		}
		Dictionary<Minimap.PinType, Image> dictionary = new Dictionary<Minimap.PinType, Image>();
		bool flag = false;
		foreach (KeyValuePair<Minimap.PinType, Image> selectedIcon in instance.m_selectedIcons)
		{
			if (!IsAdventurePinType(selectedIcon.Key))
			{
				dictionary[selectedIcon.Key] = selectedIcon.Value;
				if (selectedIcon.Key == Minimap.PinType.Boss)
				{
					AddSelectedIcon(dictionary, _bountyPinFilter);
					AddSelectedIcon(dictionary, _treasurePinFilter);
					flag = true;
				}
			}
		}
		if (!flag)
		{
			AddSelectedIcon(dictionary, _bountyPinFilter);
			AddSelectedIcon(dictionary, _treasurePinFilter);
		}
		instance.m_selectedIcons = dictionary;
	}

	private static void AddSelectedIcon(Dictionary<Minimap.PinType, Image> icons, AdventurePinFilter filter)
	{
		if (filter != null && filter.Active)
		{
			icons[filter.pinType] = filter.selected;
		}
	}

	public static void RefreshAdventurePinFilters()
	{
		bool active = ShowAdventurePinFilters();
		_bountyPinFilter?.SetActive(active);
		_treasurePinFilter?.SetActive(active);
		LayoutPinFilterPanel();
		RebuildSelectedIcons();
		AddPinJobToQueue(new PinJob
		{
			Task = MinimapPinQueueTask.RefreshAll
		});
	}

	public static void OnPinFilterToggled(Minimap.PinType type)
	{
		if (type == EpicLoot.BountyPinType)
		{
			ToggleBounties(ShowAdventureBountyPins());
		}
		else if (type == EpicLoot.TreasureMapPinType)
		{
			ToggleTreasureMaps(ShowAdventureTreasurePins());
		}
	}

	public static bool IsAdventurePinType(Minimap.PinType type)
	{
		if (type != EpicLoot.BountyPinType)
		{
			return type == EpicLoot.TreasureMapPinType;
		}
		return true;
	}

	private static bool ShowAdventureBountyPins()
	{
		if (_bountyPinFilter != null)
		{
			return _bountyPinFilter.Visible;
		}
		return true;
	}

	private static bool ShowAdventureTreasurePins()
	{
		if (_treasurePinFilter != null)
		{
			return _treasurePinFilter.Visible;
		}
		return true;
	}

	private static bool ShowAdventurePinFilters()
	{
		return EpicLoot.IsAdventureModeEnabled();
	}

	private static void ToggleBounties(bool show)
	{
		if (!(Player.m_localPlayer == null))
		{
			RefreshBounties(show);
		}
	}

	private static void RefreshBounties(bool show)
	{
		if (ShowAdventurePinFilters() & show)
		{
			AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
			if (adventureSaveData == null)
			{
				return;
			}
			{
				foreach (BountyInfo inProgressBounty in adventureSaveData.GetInProgressBounties())
				{
					string iD = inProgressBounty.ID;
					if (!BountyPins.ContainsKey(iD))
					{
						AreaPinInfo value = CreateBountyPinInfo(inProgressBounty);
						AddPinJobToQueue(new PinJob
						{
							Task = MinimapPinQueueTask.AddBountyPin,
							DebugMode = DebugMode,
							BountyPin = new KeyValuePair<string, AreaPinInfo>(iD, value)
						});
					}
				}
				return;
			}
		}
		foreach (KeyValuePair<string, AreaPinInfo> bountyPin in BountyPins)
		{
			AddPinJobToQueue(new PinJob
			{
				Task = MinimapPinQueueTask.RemoveBountyPin,
				DebugMode = DebugMode,
				BountyPin = new KeyValuePair<string, AreaPinInfo>(bountyPin.Key, bountyPin.Value)
			});
		}
	}

	public static AreaPinInfo CreateBountyPinInfo(BountyInfo bounty)
	{
		bool flag = bounty.RewardGold > 0;
		AreaPinInfo areaPinInfo = new AreaPinInfo();
		areaPinInfo.Position = bounty.Position + bounty.MinimapCircleOffset;
		areaPinInfo.Type = EpicLoot.BountyPinType;
		areaPinInfo.Name = Localization.instance.Localize("$mod_epicloot_bounties_minimappin", AdventureDataManager.GetBountyName(bounty));
		areaPinInfo.Icon = AdventureDataManager.GetTrophyIconForMonster(bounty.Target.MonsterID, flag);
		areaPinInfo.AreaIcon = (flag ? GetGoldAreaSprite() : null);
		areaPinInfo.Rewards = GetBountyRewards(bounty);
		return areaPinInfo;
	}

	public static AreaPinInfo CreateTreasurePinInfo(TreasureMapChestInfo chestInfo)
	{
		AreaPinInfo areaPinInfo = new AreaPinInfo();
		areaPinInfo.Position = chestInfo.Position + chestInfo.MinimapCircleOffset;
		areaPinInfo.Type = EpicLoot.TreasureMapPinType;
		areaPinInfo.Name = Localization.instance.Localize("$mod_epicloot_treasurechest_minimappin", Localization.instance.Localize(BiomeDataManager.GetLocalizationToken(chestInfo.Biome)), (chestInfo.Interval + 1).ToString());
		return areaPinInfo;
	}

	private static List<KeyValuePair<Sprite, int>> GetBountyRewards(BountyInfo bounty)
	{
		List<KeyValuePair<Sprite, int>> list = new List<KeyValuePair<Sprite, int>>();
		AddBountyReward(list, "IronBountyToken", bounty.RewardIron);
		AddBountyReward(list, "GoldBountyToken", bounty.RewardGold);
		AddBountyReward(list, "Coins", bounty.RewardCoins);
		return list;
	}

	private static void AddBountyReward(List<KeyValuePair<Sprite, int>> rewards, string itemName, int amount)
	{
		if (amount > 0)
		{
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(itemName) : null);
			ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
			if (itemDrop != null)
			{
				rewards.Add(new KeyValuePair<Sprite, int>(itemDrop.m_itemData.GetIcon(), amount));
			}
		}
	}

	private static Sprite GetGoldAreaSprite()
	{
		if (_goldAreaSprite != null)
		{
			return _goldAreaSprite;
		}
		float num = 64f;
		Vector2 b = new Vector2(num, num);
		Color[] array = new Color[16384];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num2 = Vector2.Distance(new Vector2((float)j + 0.5f, (float)i + 0.5f), b);
				Color color = Color.Lerp(VanillaAreaFill, GoldAreaRim, Mathf.Clamp01(num2 - (num - 5f) + 0.5f));
				color.a *= Mathf.Clamp01(num - num2 + 0.5f);
				array[i * 128 + j] = color;
			}
		}
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false);
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels(array);
		texture2D.Apply();
		_goldAreaSprite = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		return _goldAreaSprite;
	}

	private static void ToggleTreasureMaps(bool show)
	{
		if (!(Player.m_localPlayer == null))
		{
			RefreshTreasureMaps(show);
		}
	}

	private static void RefreshTreasureMaps(bool show)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		if (ShowAdventurePinFilters() & show)
		{
			AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
			if (adventureSaveData == null)
			{
				return;
			}
			{
				foreach (TreasureMapChestInfo unfoundTreasureChest in adventureSaveData.GetUnfoundTreasureChests())
				{
					Tuple<int, Heightmap.Biome> key = new Tuple<int, Heightmap.Biome>(unfoundTreasureChest.Interval, unfoundTreasureChest.Biome);
					if (!TreasureMapPins.ContainsKey(key))
					{
						AreaPinInfo value = CreateTreasurePinInfo(unfoundTreasureChest);
						AddPinJobToQueue(new PinJob
						{
							Task = MinimapPinQueueTask.AddTreasurePin,
							DebugMode = DebugMode,
							TreasurePin = new KeyValuePair<Tuple<int, Heightmap.Biome>, AreaPinInfo>(key, value)
						});
					}
				}
				return;
			}
		}
		foreach (KeyValuePair<Tuple<int, Heightmap.Biome>, AreaPinInfo> treasureMapPin in TreasureMapPins)
		{
			AddPinJobToQueue(new PinJob
			{
				Task = MinimapPinQueueTask.RemoveTreasurePin,
				DebugMode = DebugMode,
				TreasurePin = new KeyValuePair<Tuple<int, Heightmap.Biome>, AreaPinInfo>(treasureMapPin.Key, treasureMapPin.Value)
			});
		}
	}

	public static void AddPinJobToQueue(PinJob pinJob)
	{
		if (pinJob != null)
		{
			MinimapPinQueue.Enqueue(pinJob);
		}
	}

	private void ProcessMinimapPinTask(PinJob pinJob)
	{
		switch (pinJob.Task)
		{
		case MinimapPinQueueTask.AddBountyPin:
			if (ShowAdventureBountyPins())
			{
				AddPin(pinJob);
			}
			break;
		case MinimapPinQueueTask.AddTreasurePin:
			if (ShowAdventureTreasurePins())
			{
				AddPin(pinJob);
			}
			break;
		case MinimapPinQueueTask.RemoveTreasurePin:
			RemovePin(pinJob.TreasurePin.Value);
			TreasureMapPins.Remove(pinJob.TreasurePin.Key);
			break;
		case MinimapPinQueueTask.RemoveBountyPin:
			RemovePin(pinJob.BountyPin.Value);
			BountyPins.Remove(pinJob.BountyPin.Key);
			break;
		case MinimapPinQueueTask.RefreshAll:
			RefreshPins();
			break;
		}
	}

	private void AddPin(PinJob pinJob)
	{
		AreaPinInfo areaPinInfo = null;
		switch (pinJob.Task)
		{
		case MinimapPinQueueTask.AddBountyPin:
			areaPinInfo = pinJob.BountyPin.Value;
			break;
		case MinimapPinQueueTask.AddTreasurePin:
			areaPinInfo = pinJob.TreasurePin.Value;
			break;
		}
		if (areaPinInfo != null)
		{
			areaPinInfo.Area = _minimap.AddPin(areaPinInfo.Position, Minimap.PinType.EventArea, string.Empty, save: false, isChecked: false, 0L);
			areaPinInfo.Area.m_worldSize = AreaWorldSize;
			if (areaPinInfo.AreaIcon != null)
			{
				areaPinInfo.Area.m_icon = areaPinInfo.AreaIcon;
			}
			areaPinInfo.Pin = _minimap.AddPin(areaPinInfo.Position, areaPinInfo.Type, areaPinInfo.Name, save: false, isChecked: false, 0L);
			if (areaPinInfo.Icon != null)
			{
				areaPinInfo.Pin.m_icon = areaPinInfo.Icon;
			}
			if (pinJob.DebugMode)
			{
				areaPinInfo.DebugPin = _minimap.AddPin(areaPinInfo.Position, Minimap.PinType.Icon3, $"{areaPinInfo.Position.x:0.0}, {areaPinInfo.Position.z:0.0}", save: false, isChecked: false, 0L);
			}
			switch (pinJob.Task)
			{
			case MinimapPinQueueTask.AddBountyPin:
				BountyPins[pinJob.BountyPin.Key] = pinJob.BountyPin.Value;
				break;
			case MinimapPinQueueTask.AddTreasurePin:
				TreasureMapPins[pinJob.TreasurePin.Key] = pinJob.TreasurePin.Value;
				break;
			}
		}
	}

	private void RemovePin(AreaPinInfo pinEntry)
	{
		_minimap.RemovePin(pinEntry.Pin);
		_minimap.RemovePin(pinEntry.Area);
		if (pinEntry.DebugPin != null)
		{
			_minimap.RemovePin(pinEntry.DebugPin);
		}
	}

	private void RefreshPins()
	{
		ToggleBounties(ShowAdventureBountyPins());
		ToggleTreasureMaps(ShowAdventureTreasurePins());
	}
}
