using UnityEngine;

namespace ImmersiveTrader;

internal sealed class SE_ShellCompass : StatusEffect
{
	internal ShellItems.Tier InfoTier;

	public override void Setup(Character character)
	{
		base.Setup(character);
		if (character is Player player && (object)player == Player.m_localPlayer)
		{
			if (!LegendaryMietegSchedule.TryGetActive(out LegendaryMietegSchedule.State state))
			{
				player.Message(MessageHud.MessageType.Center, Tr.T("The shell falls silent. The sea has no tale to tell just now."));
				return;
			}
			Vector3 to = state.Position - player.transform.position;
			to.y = 0f;
			string text = Compass(to);
			player.Message(MessageHud.MessageType.Center, InfoTier switch
			{
				ShellItems.Tier.Reef => Tr.F("Sail {0}; the sea holds something extraordinary there.", text),
				ShellItems.Tier.Deep => Tr.F("Sail {0} towards the {1}; something extraordinary waits there.", text, Biome(state.Position)),
				_ => Tr.F("Sail {0} towards the {1}. Something extraordinary is {2} away.", text, Biome(state.Position), DistanceBand(to.magnitude)),
			});
		}
	}

	private static string DistanceBand(float metres)
	{
		if (!(metres > 7000f))
		{
			if (!(metres > 5000f))
			{
				if (!(metres > 3500f))
				{
					if (!(metres > 2000f))
					{
						if (metres > 1000f)
						{
							return "nearby";
						}
						return Tr.T("very close");
					}
					return Tr.T("some distance away");
				}
				return Tr.T("far away");
			}
			return Tr.T("very far away");
		}
		return Tr.T("very, very far away");
	}

	private static string Compass(Vector3 to)
	{
		if (to.sqrMagnitude < 25f)
		{
			return Tr.T("right where you stand");
		}
		float num = Mathf.Atan2(to.x, to.z) * 57.29578f;
		if (num < 0f)
		{
			num += 360f;
		}
		string[] array = new string[8] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
		int num2 = Mathf.RoundToInt(num / 45f) % 8;
		return array[num2];
	}

	private static string Biome(Vector3 position)
	{
		return ((WorldGenerator.instance != null) ? WorldGenerator.instance.GetBiome(position) : Heightmap.Biome.None) switch
		{
			Heightmap.Biome.Meadows => Tr.T("Meadows"),
			Heightmap.Biome.BlackForest => Tr.T("Black Forest"),
			Heightmap.Biome.Swamp => Tr.T("Swamp"),
			Heightmap.Biome.Mountain => Tr.T("Mountains"),
			Heightmap.Biome.Plains => Tr.T("Plains"),
			Heightmap.Biome.Mistlands => Tr.T("Mistlands"),
			Heightmap.Biome.AshLands => Tr.T("Ashlands"),
			Heightmap.Biome.DeepNorth => Tr.T("Deep North"),
			Heightmap.Biome.Ocean => Tr.T("Ocean"),
			_ => Tr.T("unknown lands"),
		};
	}
}
