namespace ImmersiveTrader.Roots;

internal static class PlantCatalog
{
	internal static readonly PlantItem[] Items = new PlantItem[6]
	{
		new PlantItem("SunflowerSeeds", Tr.N("Sunflower Seeds"), 7, seed: true),
		new PlantItem("SunflowerHead", Tr.N("Sunflower Head"), 3, seed: false),
		new PlantItem("MugwortSeeds", Tr.N("Mugwort Seeds"), 15, seed: true),
		new PlantItem("Mugwort", Tr.N("Mugwort Sprigs"), 11, seed: false),
		new PlantItem("FoxgloveFlowers", Tr.N("Foxglove Flowers"), 19, seed: false),
		new PlantItem("LavenderFlowers", Tr.N("Lavender Flowers"), 27, seed: false)
	};

	internal static readonly string[] PlantNames = new string[8]
	{
		Tr.N("Sunflower"),
		Tr.N("Sunflower"),
		Tr.N("Mugwort"),
		Tr.N("Mugwort"),
		Tr.N("Foxglove"),
		Tr.N("Foxglove"),
		Tr.N("Lavender"),
		Tr.N("Lavender")
	};

	internal static readonly float[] Heights = new float[8] { 2.3f, 2.3f, 0.85f, 0.85f, 2f, 2f, 1.2f, 1.2f };

	internal static readonly int[] Rows = new int[6] { 0, 1, 2, 3, 4, 6 };

	internal const float FlowerRespawnMinutes = 300f;

	internal static string Description(string id)
	{
		return id switch
		{
			"SunflowerHead" => Tr.T("A heavy golden head, full of oily seeds. Press it for sunflower oil."),
			"Mugwort" => Tr.T("Grey-green sprigs of mugwort. Bitter smelling, and loved by dreamers and brewers."),
			"FoxgloveFlowers" => Tr.T("Tall, speckled bells of foxglove. Beautiful, powerful and not to be eaten raw."),
			"LavenderFlowers" => Tr.T("Soft purple lavender, dried until it rustles. Calms the mind and sweetens a brew."),
			_ => Tr.T("A useful plant."),
		};
	}

	internal static bool Bush(int row)
	{
		return row >= 4;
	}

	internal static int Input(int row)
	{
		if (row >= 4)
		{
			if (row >= 6)
			{
				return 5;
			}
			return 4;
		}
		return row;
	}

	internal static int Output(int row)
	{
		if (row >= 4)
		{
			return Input(row);
		}
		return row ^ 1;
	}

	internal static int Cost(int row)
	{
		if (!Bush(row))
		{
			return 1;
		}
		return 3;
	}

	internal static float Radius(int row)
	{
		if (row >= 2)
		{
			if (!Bush(row))
			{
				return 0.35f;
			}
			return 0.75f;
		}
		return 0.28f;
	}

	internal static float ColliderRadius(int row)
	{
		if (!Bush(row))
		{
			return Radius(row);
		}
		return 0.42f;
	}

	internal static float GrowSeconds(int row)
	{
		if (!Bush(row))
		{
			return 2400f;
		}
		return 4500f;
	}

	internal static int Yield(int row)
	{
		if (row % 2 != 0)
		{
			return 3;
		}
		return 1;
	}

	internal static string CropPrefab(int row)
	{
		return row switch
		{
			3 => "IT_MugwortSeedPlant",
			2 => "IT_MugwortPlant",
			_ => "IT_Crop" + row,
		};
	}
}
