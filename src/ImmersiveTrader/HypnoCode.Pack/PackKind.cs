using System;
using UnityEngine;

namespace HypnoCode.Pack;

internal sealed class PackKind
{
	internal readonly string Key;

	internal readonly string Prefab;

	internal readonly string Donor;

	internal readonly float Health;

	internal readonly float Capacity;

	internal readonly int Width;

	internal readonly int Height;

	internal readonly bool Saddle;

	internal readonly bool Cart;

	private const string ItemPrefix = "TD_JukiItem_";

	internal const float LifeDays = 7f;

	internal const float FoodDays = 0.5f;

	internal const float FleeSeconds = 10f;

	internal const float FleeRange = 40f;

	internal const float ComeBack = 4f;

	internal const float HideSeconds = 2f;

	internal const double Cooldown = 20.0;

	internal const float BagReach = 2f;

	internal const float FleeBelow = 0.8f;

	internal const float LeashRange = 50f;

	internal const float HurtSeconds = 45f;

	internal const string CartPrefab = "TD_Juki_Cart";

	internal static readonly PackKind[] All = new PackKind[6]
	{
		new PackKind("boar", "TD_Juki_Boar", "Boar", 50f, 2, 2, 200f, saddle: false, cart: false),
		new PackKind("wolf", "TD_Juki_Wolf", "Wolf", 250f, 3, 2, 300f, saddle: false, cart: true),
		new PackKind("lox", "TD_Juki_Lox", "Lox", 1500f, 6, 4, 800f, saddle: false, cart: false),
		new PackKind("lox_siodlo", "TD_Juki_LoxSiodlo", "Lox", 1500f, 6, 4, 550f, saddle: true, cart: false),
		new PackKind("asksvin", "TD_Juki_Asksvin", "Asksvin", 1200f, 6, 3, 700f, saddle: false, cart: false),
		new PackKind("asksvin_siodlo", "TD_Juki_AsksvinSiodlo", "Asksvin", 1200f, 6, 3, 550f, saddle: true, cart: false)
	};

	internal string Item => "TD_JukiItem_" + Key;

	internal float Stride
	{
		get
		{
			if (!(Donor == "Lox"))
			{
				if (!(Donor == "Asksvin"))
				{
					return 1.2f;
				}
				return 2.4f;
			}
			return 3.2f;
		}
	}

	internal string Head => Donor.ToLowerInvariant();

	internal string Title => "$enemy_" + Donor.ToLowerInvariant() + (Saddle ? " ($td_juki_saddled)" : "");

	internal float Reach
	{
		get
		{
			if (!(Donor == "Lox"))
			{
				return 2f;
			}
			return 4f;
		}
	}

	internal float FollowStop
	{
		get
		{
			if (!(Donor == "Lox"))
			{
				return 0f;
			}
			return 4f;
		}
	}

	private PackKind(string key, string prefab, string donor, float health, int width, int height, float capacity, bool saddle, bool cart)
	{
		Key = key;
		Prefab = prefab;
		Donor = donor;
		Health = health;
		Width = width;
		Height = height;
		Capacity = capacity;
		Saddle = saddle;
		Cart = cart;
	}

	internal static PackKind Find(string key)
	{
		PackKind[] all = All;
		foreach (PackKind packKind in all)
		{
			if (packKind.Key == key)
			{
				return packKind;
			}
		}
		return null;
	}

	internal static PackKind Of(ItemDrop.ItemData item)
	{
		GameObject gameObject = item?.m_dropPrefab;
		if (!(gameObject != null) || !gameObject.name.StartsWith("TD_JukiItem_", StringComparison.Ordinal))
		{
			return null;
		}
		return Find(gameObject.name.Substring("TD_JukiItem_".Length));
	}
}
