using System.Collections.Generic;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderCampRegistry
{
	public static readonly IReadOnlyList<TraderCampDefinition> Camps = new List<TraderCampDefinition>
	{
		Camp("midka", P("piece_sitting_log", 1f, -2.5f, 15f)),
		Camp("troldad", P("piece_sitting_log", 1.5f, -2.5f, 25f), P("wood_stack", -3.5f, -1.5f, 80f)),
		Camp("grimvald", P("wood_stack", -3.5f, -1f, 70f), P("piece_sitting_log", 1f, -2.5f)),
		Camp("rudy_warg", P("piece_sitting_log", 1f, -2.5f, 350f)),
		Camp("mokra_dzika", P("piece_sitting_log", 1f, -2.5f, 20f)),
		Camp("encek", P("piece_sitting_log", 1f, -2.5f, 340f)),
		Camp("hrothgar", P("piece_sitting_log", 1f, -2.5f)),
		Camp("ylva_frost", P("piece_sitting_log", 1f, -2.5f, 15f)),
		Camp("bjarki_goldtooth", P("piece_sitting_log", 1f, -2.5f)),
		Camp("ragnar_turnipson", P("piece_sitting_log", 1f, -2.5f)),
		Camp("cmok", P("piece_sitting_log", 1f, -2.5f)),
		Camp("grelka", P("piece_sitting_log", 1f, -2.5f)),
		Camp("spalony_zenek", P("piece_sitting_log", 1f, -2.5f)),
		Camp("skjold_cinderborn", P("piece_sitting_log", 1f, -2.5f))
	};

	private static TraderCampDefinition Camp(string id, params TraderCampProp[] props)
	{
		return new TraderCampDefinition(id, props);
	}

	private static TraderCampProp P(string prefab, float x, float z, float y = 0f, float scale = 1f)
	{
		return new TraderCampProp(prefab, new Vector3(x, 0f, z), new Vector3(0f, y, 0f), scale);
	}
}
