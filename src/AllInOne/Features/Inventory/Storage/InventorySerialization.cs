using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace AllInOne.InventoryFeatures;

internal static class InventorySerialization
{
	internal sealed class RecoveryRecord
	{
		internal string Payload;

		internal int PrefabHash;

		internal string PrefabName;

		internal int Stack;

		internal bool IsReadable;

		internal string Description => string.IsNullOrEmpty(PrefabName) ? $"prefab hash {PrefabHash}" : PrefabName;

		internal ItemDrop.ItemData Materialize(string inventoryName)
		{
			Inventory inventory = new Inventory(inventoryName, null, 256, 256);
			bool forceDisableInit = ZNetView.m_forceDisableInit;
			try
			{
				Load(inventory, new ZPackage(Payload).ReadCompressedPackage());
			}
			finally
			{
				ZNetView.m_forceDisableInit = forceDisableInit;
			}
			if (inventory.m_inventory.Count != 1)
			{
				return null;
			}
			ItemDrop.ItemData itemData = inventory.m_inventory[0];
			if (itemData?.m_dropPrefab == null || itemData.m_shared == null || Stack <= 0 || itemData.m_stack != Stack || itemData.m_dropPrefab.name.GetStableHashCode() != PrefabHash)
			{
				return null;
			}
			return itemData;
		}
	}

	private static readonly Lazy<Version.Item> currentItemDataVersion = new Lazy<Version.Item>(ReadCurrentItemDataVersion);

	internal static int CurrentVersion => (int)currentItemDataVersion.Value;

	private static Version.Item ReadCurrentItemDataVersion()
	{
		// A direct const reference would embed the build-time game's version.
		FieldInfo fieldInfo = typeof(Version).GetField("c_ItemDataVersion",
			BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (fieldInfo == null)
		{
			throw new MissingFieldException(typeof(Version).FullName, "c_ItemDataVersion");
		}
		return (Version.Item)Convert.ToInt32(fieldInfo.GetRawConstantValue());
	}

	internal static int ReadItemCount(ZPackage header) => ReadItemCount(header, out _);

	internal static int ReadItemCount(ZPackage header, out int version)
	{
		version = header.ReadInt();
		int num2 = ((version >= 108) ? header.ReadUShort() : header.ReadInt());
		if (num2 < 0)
		{
			throw new InvalidDataException($"Invalid inventory item count {num2}.");
		}
		return num2;
	}

	internal static List<RecoveryRecord> ReadRecoveryRecords(string payload)
	{
		ZPackage zPackage = new ZPackage(payload).ReadCompressedPackage();
		byte[] array = zPackage.GetArray();
		int num = ReadItemCount(new ZPackage(array));
		Version.Item item = (Version.Item)zPackage.ReadInt();
		if (item >= Version.Item.Smaller)
		{
			zPackage.ReadUShort();
		}
		else
		{
			zPackage.ReadInt();
		}
		if (num > array.Length)
		{
			throw new InvalidDataException("Inventory record count exceeds its payload size.");
		}
		List<RecoveryRecord> list = new List<RecoveryRecord>();
		for (int i = 0; i < num; i++)
		{
			int pos = zPackage.GetPos();
			RecoveryRecord recoveryRecord;
			if (item >= Version.Item.Smaller)
			{
				(int prefabHash, ItemDrop.ItemData itemData) tuple = ItemDrop.ItemData.Load(zPackage, item);
				int item2 = tuple.prefabHash;
				ItemDrop.ItemData item3 = tuple.itemData;
				recoveryRecord = new RecoveryRecord
				{
					PrefabHash = item2,
					Stack = item3.m_stack
				};
			}
			else
			{
				recoveryRecord = ReadLegacyRecord(zPackage, item);
			}
			int num2 = zPackage.GetPos() - pos;
			if (num2 <= 0 || pos > array.Length - num2)
			{
				throw new InvalidDataException($"Invalid inventory record boundary at index {i}.");
			}
			using (MemoryStream memoryStream = new MemoryStream())
			{
				using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
				binaryWriter.Write((int)item);
				if (item >= Version.Item.Smaller)
				{
					binaryWriter.Write((ushort)1);
				}
				else
				{
					binaryWriter.Write(1);
				}
				binaryWriter.Write(array, pos, num2);
				binaryWriter.Flush();
				ZPackage zPackage2 = new ZPackage();
				zPackage2.WriteCompressed(new ZPackage(memoryStream.ToArray()));
				recoveryRecord.Payload = zPackage2.GetBase64();
			}
			recoveryRecord.IsReadable = true;
			list.Add(recoveryRecord);
		}
		if (zPackage.GetPos() != array.Length)
		{
			throw new InvalidDataException("Inventory payload has unrecognized trailing data.");
		}
		return list;
	}

	private static RecoveryRecord ReadLegacyRecord(ZPackage package, Version.Item version)
	{
		string text = package.ReadString();
		int stack = package.ReadInt();
		package.ReadSingle();
		package.ReadVector2i();
		package.ReadBool();
		if (version >= Version.Item.Quality)
		{
			package.ReadInt();
		}
		if (version >= Version.Item.Variant)
		{
			package.ReadInt();
		}
		if (version >= Version.Item.CrafterID)
		{
			package.ReadLong();
			package.ReadString();
		}
		if (version >= Version.Item.CustomData)
		{
			int num = package.ReadInt();
			if (num < 0 || num > package.Size())
			{
				throw new InvalidDataException("Invalid legacy item custom-data count.");
			}
			for (int i = 0; i < num; i++)
			{
				package.ReadString();
				package.ReadString();
			}
		}
		if (version >= Version.Item.WorldLevel)
		{
			package.ReadInt();
		}
		if (version >= Version.Item.PickedUp)
		{
			package.ReadBool();
		}
		if (version == Version.Item.AbandonedDN || version >= Version.Item.ChunksNCheats)
		{
			package.ReadBool();
		}
		return new RecoveryRecord
		{
			PrefabName = text,
			PrefabHash = ((!string.IsNullOrEmpty(text)) ? text.GetStableHashCode() : 0),
			Stack = stack
		};
	}

	internal static ItemDrop.ItemData GetSavedRepresentation(ItemDrop.ItemData item)
	{
		ZPackage zPackage = new ZPackage();
		item.Save(zPackage);
		ZPackage zPackage2 = new ZPackage(zPackage.GetArray());
		ItemDrop.ItemData item2 = ItemDrop.ItemData.Load(zPackage2, currentItemDataVersion.Value).itemData;
		if (zPackage2.GetPos() != zPackage2.Size())
		{
			throw new InvalidDataException("Saved item payload has unrecognized trailing data.");
		}
		item2.m_dropPrefab = item.m_dropPrefab;
		item2.m_shared = item.m_shared;
		return item2;
	}

	internal static void Load(Inventory inventory, ZPackage package)
	{
		if (inventory == null)
		{
			throw new ArgumentNullException("inventory");
		}
		if (package == null)
		{
			throw new ArgumentNullException("package");
		}
		if (inventory.m_temoraryInventory)
		{
			throw new InvalidOperationException("Recovery requires a materialized inventory, not Inventory(bool). The original payload must be retained.");
		}
		ReadItemCount(new ZPackage(package.GetArray()));
		inventory.Load(package);
		if (package.GetPos() != package.Size())
		{
			throw new InvalidDataException("Inventory payload has unrecognized trailing data. The original payload must be retained.");
		}
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (item?.m_shared == null)
			{
				throw new InvalidDataException("Recovery returned an unmaterialized item. The original payload must be retained.");
			}
		}
	}
}
