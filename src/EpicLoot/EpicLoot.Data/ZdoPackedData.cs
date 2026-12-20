using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using Common;
using EpicLoot.Adventure;

namespace EpicLoot.Data;

internal static class ZdoPackedData
{
	private sealed class LegacyAdventureBinder : SerializationBinder
	{
		private static readonly Dictionary<string, Type> Allowed = new Dictionary<string, Type>
		{
			[typeof(BountyInfo).FullName] = typeof(BountyInfo),
			[typeof(BountyTargetInfo).FullName] = typeof(BountyTargetInfo),
			[typeof(BountyTargetInfo[]).FullName] = typeof(BountyTargetInfo[]),
			[typeof(BountyState).FullName] = typeof(BountyState),
			[typeof(TreasureMapChestInfo).FullName] = typeof(TreasureMapChestInfo),
			[typeof(TreasureMapState).FullName] = typeof(TreasureMapState),
			[typeof(SerializableVector3).FullName] = typeof(SerializableVector3),
			[typeof(Heightmap.Biome).FullName] = typeof(Heightmap.Biome)
		};

		private static readonly string BountyTargetListPrefix = "System.Collections.Generic.List`1[[" + typeof(BountyTargetInfo).FullName + ",";

		public override Type BindToType(string assemblyName, string typeName)
		{
			if (Allowed.TryGetValue(typeName, out var value))
			{
				return value;
			}
			if (typeName.StartsWith(BountyTargetListPrefix, StringComparison.Ordinal))
			{
				return typeof(List<BountyTargetInfo>);
			}
			throw new SerializationException("Type " + typeName + " is not allowed in adventure spawner data");
		}
	}

	private const int Marker = 828001349;

	public static byte[] Encode(Action<ZPackage> write)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(828001349);
		write(zPackage);
		return zPackage.GetArray();
	}

	public static bool TryDecode<T>(byte[] stored, Func<ZPackage, T> read, out T value) where T : class
	{
		value = null;
		if (stored == null || stored.Length < 4)
		{
			return false;
		}
		try
		{
			if (BitConverter.ToInt32(stored, 0) == 828001349)
			{
				ZPackage zPackage = new ZPackage(stored);
				zPackage.ReadInt();
				value = read(zPackage);
			}
			else
			{
				using MemoryStream serializationStream = new MemoryStream(stored);
				BinaryFormatter binaryFormatter = new BinaryFormatter
				{
					Binder = new LegacyAdventureBinder()
				};
				value = binaryFormatter.Deserialize(serializationStream) as T;
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Could not read adventure spawner data (" + typeof(T).Name + "): " + ex.Message);
			value = null;
		}
		return value != null;
	}
}
