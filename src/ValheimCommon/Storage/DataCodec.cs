using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace ValheimCommon.Storage;

public static class DataCodec
{
	private static readonly Dictionary<Type, XmlSerializer> serializers = new Dictionary<Type, XmlSerializer>();
	private static XmlSerializer Serializer(Type type)
	{
		lock (serializers)
		{
			if (!serializers.TryGetValue(type, out var value))
			{
				serializers.Add(type, value = new XmlSerializer(type));
			}
			return value;
		}
	}

	public static string Encode<T>(T value)
	{
		StringBuilder stringBuilder = new StringBuilder();
		using (StringWriter output = new StringWriter(stringBuilder, CultureInfo.InvariantCulture))
		{
			using XmlWriter xmlWriter = XmlWriter.Create(output, new XmlWriterSettings
			{
				OmitXmlDeclaration = true,
				Indent = false
			});
			Serializer(typeof(T)).Serialize(xmlWriter, value);
		}
		return stringBuilder.ToString();
	}

	public static T Decode<T>(string text, string emptyMessage)
	{
		if (string.IsNullOrEmpty(text))
		{
			throw new InvalidDataException(emptyMessage);
		}
		using StringReader input = new StringReader(text);
		using XmlReader xmlReader = XmlReader.Create(input, new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			MaxCharactersInDocument = 8388608L
		});
		return (T)Serializer(typeof(T)).Deserialize(xmlReader);
	}
}
