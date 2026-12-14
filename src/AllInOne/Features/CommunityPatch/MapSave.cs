using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.CommunityPatch.Client;

// Only replace the two bit-to-byte loops. Pin records, sharing state, compression,
// header and game version stay under Minimap.GetMapData's control.
[HarmonyPatch(typeof(Minimap), "GetMapData")]
internal static class MapSave
{
	private static readonly byte[] Expanded = Table();

	private static byte[] Table()
	{
		var table = new byte[256 * 8];
		for (int i = 0; i < table.Length; i++) table[i] = (byte)((i >> 3) >> (i & 7) & 1);
		return table;
	}

	internal static void Expand(BitArray bits, byte[] packed, byte[] result)
	{
		bits.CopyTo(packed, 0);
		for (int i = 0; i < bits.Length / 8; i++)
			System.Buffer.BlockCopy(Expanded, 8 * packed[i], result, 8 * i, 8);
		for (int i = bits.Length & ~7; i < bits.Length; i++) result[i] = bits[i] ? (byte)1 : (byte)0;
	}

	private static void Write(Minimap map, ZPackage package)
	{
		int count = map.m_explored.Length;
		if (!Performance.MapSave.Value || map.m_exploredOthers.Length != count)
		{
			for (int i = 0; i < count; i++) package.Write(map.m_explored[i]);
			for (int i = 0; i < count; i++) package.Write(map.m_exploredOthers[i]);
			return;
		}
		var packed = new byte[(count + 7) / 8];
		var result = new byte[count];
		Expand(map.m_explored, packed, result);
		package.m_writer.Write(result);
		Expand(map.m_exploredOthers, packed, result);
		package.m_writer.Write(result);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		int size = code.FindIndex(op => op.LoadsField(AccessTools.Field(typeof(Minimap), "m_textureSize")));
		int pins = code.FindIndex(op => op.LoadsField(AccessTools.Field(typeof(Minimap), "m_pins")));
		if (size < 2 || pins <= size + 4 || !code[size - 2].IsLdloc() || code[pins - 1].opcode != OpCodes.Ldarg_0 ||
			!code[size + 1].Calls(AccessTools.Method(typeof(ZPackage), "Write", new[] { typeof(int) }))) return code;
		int begin = size + 2;
		int length = pins - 1 - begin;
		var loops = code.GetRange(begin, length);
		var write = AccessTools.Method(typeof(ZPackage), "Write", new[] { typeof(bool) });
		var item = AccessTools.PropertyGetter(typeof(BitArray), "Item");
		if (length != 36 || loops.FindAll(op => op.Calls(write)).Count != 2 ||
			loops.FindAll(op => op.Calls(item)).Count != 2 || loops.Exists(op => op.blocks.Count > 0) ||
			!loops[5].LoadsField(AccessTools.Field(typeof(Minimap), "m_explored")) ||
			!loops[23].LoadsField(AccessTools.Field(typeof(Minimap), "m_exploredOthers"))) return code;
		var loadMap = new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code[begin]);
		code.RemoveRange(begin, length);
		code.InsertRange(begin, new[] { loadMap, code[size - 2].Clone(),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MapSave), nameof(Write))) });
		return code;
	}
}
