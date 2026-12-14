namespace AllInOne;

internal static class ContainerContents
{
	// Container.Save writes the packed byte array. Only old saves use Base64.
	// Malformed data must never be interpreted as an empty hold.
	internal static bool TryRead(ZDO record, out byte[] contents)
	{
		contents = record.GetByteArray(ZDOVars.s_items);
		if (contents != null) return true;
		string text = record.GetString(ZDOVars.s_items);
		if (string.IsNullOrEmpty(text)) return true;
		try
		{
			contents = System.Convert.FromBase64String(text);
			return contents.Length != 0;
		}
		catch (System.FormatException) { return false; }
	}
}
