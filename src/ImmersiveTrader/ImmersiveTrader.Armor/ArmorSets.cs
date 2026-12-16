using System;
using HypnoCode.ItemKit;

namespace ImmersiveTrader.Armor;

internal static class ArmorSets
{
	internal static void Start()
	{
		try
		{
			Kit.Log = Plugin.Log;
			Kit.Name = "ImmersiveTrader";
			Kit.AssetPrefix = "ImmersiveTrader.Armor.assets.";
			foreach (string item in ArmorRecipes.AllPieces())
			{
				ItemKit.Declare(item, ItemRole.Loot);
			}
			string[] array = new string[3] { "IT_FisherHelmet", "IT_FisherChest", "IT_FisherLegs" };
			for (int i = 0; i < array.Length; i++)
			{
				ItemKit.Declare(array[i], ItemRole.Loot);
			}
			WhiteBronze.Start();
			IronSentinel.Start();
			FrostboundWarlord.Start();
			EmeraldWarlord.Start();
			VoidforgedWarlord.Start();
			MoltenWarlord.Start();
			RobeSets.Start();
			NomadMage.Start();
			VioletRaven.Start();
			Emberbone.Start();
			BfGear.Start();
			SwGear.Start();
			MtGear.Start();
			FgGear.Start();
			AmGear.Start();
			AsGear.Start();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("The armour sets failed to start: " + ex);
		}
	}
}
