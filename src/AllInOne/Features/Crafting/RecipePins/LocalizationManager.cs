// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
namespace AllInOne.RecipePins;

internal sealed class LocalizationManager
{
	internal string GetText(string key) => Loc.T("pins." + key);
}
