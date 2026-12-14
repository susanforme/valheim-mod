// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
namespace TeleportCreatures;

internal static class TransportLanguage
{
    internal static string Text(string token, string count = "") =>
        Loc.T("transport." + token.TrimStart('$')).Replace("$1", count);
}
