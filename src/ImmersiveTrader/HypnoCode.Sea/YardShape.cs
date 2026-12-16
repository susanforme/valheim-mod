using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class YardShape
{
	internal sealed class Plot
	{
		internal float X;

		internal float Z;

		internal float R;

		internal float H;

		internal int Kind;
	}

	internal readonly List<Plot> Plots = new List<Plot>();

	internal float ShelfBase;

	internal bool Box = true;

	internal bool UsePad = true;

	internal float BareX;

	internal float BareZ0;

	internal float BareZ1;

	internal float PlantFree = -1f;

	internal float Disc = 40f;

	internal float BoxFrom = 26f;

	internal float BoxTo = 50f;

	internal float BoxHalf = 14f;

	internal float Corner = 6f;

	internal float Inland = 3.6f;

	internal float BeachWidth = 8f;

	internal float HillFrom = 16f;

	internal float HillSlope = 8f;

	internal float PadZ = 40f;

	internal float PadHalfX = 9f;

	internal float PadHalfZ = 10f;

	internal float PadHeight = 3.2f;

	internal bool PavedRoad;

	internal float RoadFrom = 11.5f;

	internal float RoadHalf = 2.6f;

	internal float PlazaZ = 25.5f;

	internal float PlazaHalfX = 7f;

	internal float PlazaHalfZ = 3.5f;

	internal float Reach
	{
		get
		{
			float num = Disc;
			if (Box)
			{
				num = Mathf.Max(num, Mathf.Sqrt(BoxHalf * BoxHalf + BoxTo * BoxTo));
			}
			return num + 75f;
		}
	}

	internal float RoadX(float z)
	{
		return 3.2f * Mathf.Sin((z - RoadFrom) / 8f);
	}
}
