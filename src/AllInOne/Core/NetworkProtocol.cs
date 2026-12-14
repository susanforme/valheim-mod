namespace AllInOne;

internal static class NetworkProtocol
{
	internal const string MapShare = "AllInOne.MapShare";
	internal const string PortalRequest = "AllInOne.PortalMap.Request";
	internal const string PortalReply = "AllInOne.PortalMap.Reply";

	// Little-endian "AIO1". Every custom RPC starts with this protocol marker.
	private const int Header = 0x314F4941;

	internal static ZPackage CreatePacket()
	{
		var packet = new ZPackage();
		packet.Write(Header);
		return packet;
	}

	internal static bool TryReadHeader(ZPackage packet) =>
		packet != null && packet.Size() - packet.GetPos() >= sizeof(int) && packet.ReadInt() == Header;
}
