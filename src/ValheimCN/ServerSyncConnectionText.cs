using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;

namespace ValheimCN;

[HarmonyPatch(typeof(FejdStartup), "ShowConnectError")]
internal static class ServerSyncConnectionText
{
    private static readonly Regex RequiredModLine = new(
        @"(?m)^Server expects you to have ([^\r\n]+) \(Version: ([^\r\n]+)\) installed\.(?=\r?$)",
        RegexOptions.Compiled);

    // ServerSync adds these lines for required mods even when their dictionaries are inactive.
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(TMP_Text ___m_connectionFailedError)
    {
        if (___m_connectionFailedError == null || !LocEngine.ShouldTranslate())
            return;

        string text = ___m_connectionFailedError.text;
        if (string.IsNullOrEmpty(text))
            return;

        string translated = RequiredModLine.Replace(text, "服务器要求安装 $1（版本：$2）。");
        if (translated != text)
            ___m_connectionFailedError.text = translated;
    }
}
