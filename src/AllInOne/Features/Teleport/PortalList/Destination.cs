// Adapted from SpikeHimself/XPortal 1.2.26 KnownPortal and PortalColour.
using System;
using Splatform;
using UnityEngine;

namespace AllInOne.PortalList;

internal sealed class Destination
{
	internal readonly ZDOID Id, Target;
	internal readonly Vector3 Position;
	internal readonly string Name, Author;
	internal readonly int Prefab;
	internal string Display { get; private set; }
	internal string Arrow { get; private set; }

	internal Destination(ZDO portal)
	{
		Id = portal.m_uid;
		Target = portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
		Position = portal.GetPosition();
		Prefab = portal.GetPrefab();
		Name = Clean(portal.GetString(ZDOVars.s_tag));
		Author = portal.GetString(ZDOVars.s_tagauthor);
	}

	internal Destination(ZPackage packet)
	{
		Id = packet.ReadZDOID();
		Target = packet.ReadZDOID();
		Position = packet.ReadVector3();
		Prefab = packet.ReadInt();
		Name = Clean(packet.ReadString());
		Author = packet.ReadString();
	}

	internal void Write(ZPackage packet)
	{
		packet.Write(Id);
		packet.Write(Target);
		packet.Write(Position);
		packet.Write(Prefab);
		packet.Write(Name);
		packet.Write(Author);
	}

	internal static string Clean(string value) =>
		(value ?? "").RemoveRichTextTags().Replace('\n', ' ').Replace('\r', ' ').Replace("\0", "");

	// User-generated names must pass the same platform filtering as the base game.
	internal void Prepare()
	{
		try
		{
			var id = string.IsNullOrEmpty(Author) ? PlatformUserID.None : new PlatformUserID(Author);
			Display = Clean(CensorShittyWords.FilterUGC(Name, UGCType.Text, id, 0L));
		}
		catch (Exception) { Display = ""; }
		string colour = "#FF6400";
		GameObject prefab = ZNetScene.instance.GetPrefab(Prefab);
		if (prefab && prefab.name.Equals("portal", StringComparison.OrdinalIgnoreCase)) colour = "#33C7FF";
		else if (prefab && prefab.transform.Find("_target_found_red/Point light") is Transform point &&
			point.TryGetComponent(out Light light)) colour = "#" + ColorUtility.ToHtmlStringRGB(light.color);
		Arrow = "<color=" + colour + ">>> </color>";
	}

	internal string FriendlyName => string.IsNullOrEmpty(Display) ? PortalText.Current.Unnamed : Display;
	internal string Label => (PortalListModule.Colour.Value ? Arrow : "") + FriendlyName;

	internal string Option(Vector3 from)
	{
		if (PortalListModule.HideDistance.Value) return Label;
		int distance = (int)Vector3.Distance(Position, from);
		return Label + (distance >= 1000 ? Loc.T("Destination.km", distance / 1000f) : Loc.T("Destination.m", distance));
	}
}
