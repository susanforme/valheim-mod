using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace ValheimCommon.Storage;

[Serializable]
public class AtomicStore<T> where T : class, new()
{
	private sealed class Snapshot
	{
		public long Revision;
		public T Value;
	}

	private readonly int magic;
	private readonly Func<long, string> recovered;
	private readonly string unreadable, badHeader, badLength, badHash;
	private readonly string path;
	private readonly XmlSerializer serializer = new XmlSerializer(typeof(T));
	private long revision;
	private bool loaded;
	public string RecoveryNotice { get; private set; } = "";
	public AtomicStore(string path, int magic, Func<long, string> recovered,
		string unreadable, string badHeader, string badLength, string badHash)
	{
		this.magic = magic;
		this.recovered = recovered;
		this.unreadable = unreadable;
		this.badHeader = badHeader;
		this.badLength = badLength;
		this.badHash = badHash;
		this.path = Path.GetFullPath(path);
	}

	public T Load()
	{
		RecoveryNotice = "";
		string file = path + ".mirror";
		if (!File.Exists(path) && !File.Exists(file))
		{
			loaded = true;
			return new T();
		}
		Exception ex = null;
		Exception ex2 = null;
		Snapshot snapshot = null;
		Snapshot snapshot2 = null;
		try
		{
			snapshot = Read(path);
		}
		catch (Exception ex3)
		{
			ex = ex3;
		}
		try
		{
			snapshot2 = Read(file);
		}
		catch (Exception ex4)
		{
			ex2 = ex4;
		}
		if (snapshot == null && snapshot2 == null)
		{
			throw new InvalidDataException(unreadable, new AggregateException(ex, ex2));
		}
		Snapshot snapshot3;
		if (snapshot == null)
		{
			snapshot3 = snapshot2;
		}
		else
		{
			snapshot3 = ((snapshot2 == null || snapshot.Revision >= snapshot2.Revision) ? snapshot : snapshot2);
		}
		if (snapshot == null || snapshot2 == null || snapshot.Revision != snapshot2.Revision)
		{
			RecoveryNotice = recovered(snapshot3.Revision);
		}
		revision = snapshot3.Revision;
		loaded = true;
		return snapshot3.Value;
	}

	public void Save(T value)
	{
		if (!loaded)
		{
			Load();
		}
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		byte[] payload;
		using (MemoryStream memoryStream = new MemoryStream())
		{
			using (XmlWriter xmlWriter = XmlWriter.Create(memoryStream, new XmlWriterSettings
			{
				Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
				CloseOutput = false
			}))
			{
				serializer.Serialize(xmlWriter, value);
			}
			payload = memoryStream.ToArray();
		}
		long number = checked(revision + 1);
		byte[] hash = Digest(number, payload);
		WriteCopy(path, number, payload, hash);
		revision = number;
		WriteCopy(path + ".mirror", number, payload, hash);
		RecoveryNotice = "";
	}

	private void WriteCopy(string target, long number, byte[] payload, byte[] hash)
	{
		string sourceFileName = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (FileStream fileStream = new FileStream(sourceFileName, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				using (BinaryWriter binaryWriter = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: true))
				{
					binaryWriter.Write(magic);
					binaryWriter.Write(number);
					binaryWriter.Write(payload.Length);
					binaryWriter.Write(hash);
					binaryWriter.Write(payload);
				}
				fileStream.Flush(flushToDisk: true);
			}
			if (File.Exists(target))
			{
				File.Replace(sourceFileName, target, null);
			}
			else
			{
				File.Move(sourceFileName, target);
			}
		}
		finally
		{
			if (File.Exists(sourceFileName))
			{
				File.Delete(sourceFileName);
			}
		}
	}

	private Snapshot Read(string file)
	{
		using FileStream fileStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
		using BinaryReader binaryReader = new BinaryReader(fileStream);
		if (binaryReader.ReadInt32() != magic)
		{
			throw new InvalidDataException(badHeader);
		}
		long num = binaryReader.ReadInt64();
		int num2 = binaryReader.ReadInt32();
		byte[] second = binaryReader.ReadBytes(32);
		if (num < 1 || num2 < 1 || num2 != fileStream.Length - fileStream.Position)
		{
			throw new InvalidDataException(badLength);
		}
		byte[] array = binaryReader.ReadBytes(num2);
		if (!Digest(num, array).SequenceEqual(second))
		{
			throw new InvalidDataException(badHash);
		}
		using MemoryStream input = new MemoryStream(array);
		using XmlReader xmlReader = XmlReader.Create(input, new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null
		});
		return new Snapshot
		{
			Revision = num,
			Value = (T)serializer.Deserialize(xmlReader)
		};
	}

	private byte[] Digest(long number, byte[] payload)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
		{
			binaryWriter.Write(magic);
			binaryWriter.Write(number);
			binaryWriter.Write(payload.Length);
			binaryWriter.Write(payload);
		}
		memoryStream.Position = 0L;
		using SHA256 sHA = SHA256.Create();
		return sHA.ComputeHash(memoryStream);
	}
}
