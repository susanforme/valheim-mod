// Adapted from SpikeHimself/XPortal 1.2.26. Translation contributors include kaiqueknup,
// makou, Smok3y97, MexExe, hanawa07, VasariRulez, Felix, cawa-93 and Yukimimiya.
namespace AllInOne.PortalList;

internal sealed class PortalText
{
	internal static readonly PortalText Current = new();

	internal string Configure => Loc.T("portal.Configure");
	internal string Name => Loc.T("portal.Name");
	internal string Target => Loc.T("portal.Target");
	internal string None => Loc.T("portal.None");
	internal string Unnamed => Loc.T("portal.Unnamed");
	internal string Default => Loc.T("portal.Default");
	internal string Title => Loc.T("portal.Title");
}
