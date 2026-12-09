using System.Reflection;
using HarmonyLib;
using TMPro;

namespace ValheimCN;

[HarmonyPatch]
internal static class AaaCraftingSearchPatch
{
    internal const string PluginGuid = "Azumatt.AzuAntiArthriticCrafting";
    private static MethodInfo createPaginator;

    private static bool Prepare()
    {
        var utilities = GameTypes.FindQualified("AzuAntiArthriticCrafting.Utilities.Utilities");
        createPaginator = utilities?.GetMethod("CreatePaginator", AccessTools.all, null, new[] { typeof(InventoryGui) }, null);
        return createPaginator != null;
    }

    private static MethodBase TargetMethod() => createPaginator;

    private static void Postfix(InventoryGui __0)
    {
        // The paginator prefab stores its placeholder directly and never assigns it through TMP_Text.text.
        if (!LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
            return;

        var input = __0.m_crafting.Find("Pagination_Horizontal(Clone)/InputField (TMP)")?.GetComponent<TMP_InputField>();
        if (input != null && input.placeholder is TMP_Text placeholder && placeholder != null &&
            placeholder.text == "Search..." && dictionary.GlobalExact.TryGetValue(placeholder.text, out string translated))
            placeholder.text = translated;
    }
}
