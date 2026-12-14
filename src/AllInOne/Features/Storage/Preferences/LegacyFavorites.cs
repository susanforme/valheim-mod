using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AllInOne.Storage;

// QuickStackStore 1.4.16 saves three consecutive NRBF streams containing
// List<Tuple<int,int>>, List<string>, List<string>. Accept only those records.
// No type resolution, object graph deserialization or write to the old file.
internal static class LegacyFavorites
{
	internal static string Read(Stream stream)
	{
		Expect(stream.Length > 0 && stream.Length <= 1024 * 1024);
		using var reader = new BinaryReader(stream, new UTF8Encoding(false, true), leaveOpen: true);
		var values = new List<string>();
		ReadList(reader, 'S', values);
		ReadList(reader, 'F', values);
		ReadList(reader, 'T', values);
		Expect(stream.Position == stream.Length);
		return string.Join("\n", values);
	}

	private static void Expect(bool valid)
	{
		if (!valid) throw new InvalidDataException("Unsupported stack preferences file");
	}

	private static void ReadList(BinaryReader reader, char kind, List<string> output)
	{
		bool slots = kind == 'S';
		// SerializedStreamHeader and SystemClassWithMembersAndTypes.
		Expect(reader.ReadByte() == 0 && reader.ReadInt32() == 1 && reader.ReadInt32() == -1 &&
			reader.ReadInt32() == 1 && reader.ReadInt32() == 0 && reader.ReadByte() == 4 && reader.ReadInt32() == 1);
		string element = slots ? "System.Tuple`2[[System.Int32," : "System.String,";
		Expect(reader.ReadString().StartsWith("System.Collections.Generic.List`1[[" + element, StringComparison.Ordinal));
		Expect(reader.ReadInt32() == 3 && reader.ReadString() == "_items" && reader.ReadString() == "_size" &&
			reader.ReadString() == "_version" && reader.ReadByte() == (slots ? 3 : 6) && reader.ReadUInt16() == 0);
		if (slots) Expect(reader.ReadString().StartsWith(element, StringComparison.Ordinal));
		Expect(reader.ReadUInt16() == 0x0808 && reader.ReadByte() == 9);
		int arrayId = reader.ReadInt32();
		int count = reader.ReadInt32();
		reader.ReadInt32(); // List version
		Expect(reader.ReadByte() == (slots ? 7 : 17) && reader.ReadInt32() == arrayId);
		if (slots) Expect(reader.ReadByte() == 0 && reader.ReadInt32() == 1);
		int capacity = reader.ReadInt32();
		Expect(count >= 0 && count <= capacity && capacity <= 16384);
		if (slots) Expect(reader.ReadByte() == 3 && reader.ReadString().StartsWith(element, StringComparison.Ordinal));

		var ids = new HashSet<int>();
		for (int i = 0; i < count; ++i)
		{
			Expect(reader.ReadByte() == (slots ? 9 : 6) && ids.Add(reader.ReadInt32()));
			if (slots) continue;
			string value = reader.ReadString();
			Expect(value.Length > 0 && value.Length <= 1024);
			output.Add(kind + Uri.EscapeDataString(value));
		}
		for (int remaining = capacity - count; remaining > 0;)
		{
			int padding = reader.ReadByte() switch
			{
				10 => 1, 13 => reader.ReadByte(), 14 => reader.ReadInt32(),
				_ => throw new InvalidDataException("Unexpected array padding")
			};
			Expect(padding > 0 && padding <= remaining);
			remaining -= padding;
		}
		if (slots)
		{
			int metadataId = -1;
			for (int i = 0; i < count; ++i)
			{
				// Only the first tuple includes type metadata. Others refer back to it.
				Expect(reader.ReadByte() == (i == 0 ? 4 : 1));
				int id = reader.ReadInt32();
				Expect(ids.Remove(id));
				if (i == 0)
				{
					metadataId = id;
					Expect(reader.ReadString().StartsWith(element, StringComparison.Ordinal) && reader.ReadInt32() == 2 &&
						reader.ReadString() == "m_Item1" && reader.ReadString() == "m_Item2" &&
						reader.ReadUInt16() == 0 && reader.ReadUInt16() == 0x0808);
				}
				else Expect(reader.ReadInt32() == metadataId);
				int x = reader.ReadInt32(), y = reader.ReadInt32();
				Expect(x >= 0 && y >= 0);
				output.Add($"S{x},{y}");
			}
		}
		Expect(reader.ReadByte() == 11);
	}
}
