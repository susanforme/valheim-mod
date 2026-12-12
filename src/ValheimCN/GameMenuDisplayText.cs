using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ValheimCN;

internal static class GameMenuDisplayText
{
    private const string MissingBinding = "MISSING BUTTON DEF \"";
    private static readonly Regex Binding = new(@"MISSING BUTTON DEF ""([A-Za-z][A-Za-z0-9_]*)""");
    private static readonly Regex ConsoleVersion = new(@"\AValheim ([0-9]+(?:\.[0-9]+)+) \(network version ([0-9]+)\)\z");
    private static readonly Dictionary<string, (string Control, string Chinese)> Captions = new(StringComparer.Ordinal)
    {
        ["Local Save"] = ("FileSource", "本地存档"),
        ["Move to Cloud"] = ("Text", "移至云端"),
        ["* Using local saves with cloud enabled will move this file to the cloud. A local backup will be kept."] =
            ("SourceInfoChar", "* 启用云存档后，使用此本地存档会将文件移至云端，并保留一份本地备份。"),
        ["Incompatible world-file"] = ("topic", "世界存档不兼容"),
        ["Incompatible Character-file"] = ("topic", "角色存档不兼容"),
        ["An incompatible and possibly old world-file was found. This version of Fejd cant load it.\n\n\nWould you like to continue starting Fejd and erase the old world-file?"] =
            ("Text", "发现不兼容的世界存档，可能来自旧版本。当前版本无法加载。\n\n要继续启动游戏并删除旧世界存档吗？"),
        ["This character is incompatible with this version of Fejd.\n\nWould you like to continue starting Fejd and erase the old character-file?"] =
            ("Text", "此角色存档与当前游戏版本不兼容。\n\n要继续启动游戏并删除旧角色存档吗？"),
        ["Beware that joining any online server will put your game character at risk. It might be a good idea to create a separate character when playing online to reduce the risk of losing precious possessions. Also be aware that there is always a risk of encountering cheaters and griefers when playing online. Good luck!"] =
            ("Text", "加入在线服务器可能会让你的角色面临风险。建议为联机单独创建角色，以减少丢失贵重物品的风险。联机时也可能遇到作弊或蓄意破坏的玩家。祝你好运！"),
        ["Connection failed"] = ("topic", "连接失败"),
        ["[menu_refresh]"] = ("Text", "刷新"),
        ["[menu_difficulty]"] = ("label", "难度"),
    };

    internal static string ConsoleLine(string text)
    {
        if (text == "type \"help\" - for commands")
            return "输入 help 查看命令";
        return text.StartsWith("Valheim ", StringComparison.Ordinal)
            ? ConsoleVersion.Replace(text, "Valheim $1（网络版本 $2）") : text;
    }

    internal static string Translate(string text, Component host)
    {
        if (host == null || string.IsNullOrEmpty(text))
            return text;
        if (Captions.TryGetValue(text, out var caption))
            return host.name == caption.Control && LocEngine.ShouldTranslate() ? caption.Chinese : text;

        if (text.StartsWith("Press [<color=yellow>", StringComparison.Ordinal) &&
            text.EndsWith("</color>] to hide", StringComparison.Ordinal) && host.name == "CloseText" && LocEngine.ShouldTranslate())
            return "按 " + text.Substring(6, text.Length - 6 - " to hide".Length) + " 隐藏";

        int hint = text.IndexOf(" <mspace=", StringComparison.Ordinal);
        if (hint > 0 && text.EndsWith("</mspace>", StringComparison.Ordinal))
        {
            string captionText = text.Substring(0, hint);
            string chinese = captionText switch
            {
                "Focus Tags" when host.name == "Text - FocusTags" => "切换到标签",
                "Focus Pieces" when host.name == "Text - FocusPieces" => "切换到建造件",
                "Search" when host.name.StartsWith("Text", StringComparison.Ordinal) => "搜索",
                _ => null
            };
            if (chinese != null && LocEngine.ShouldTranslate())
                return chinese + text.Substring(hint);
        }
        if (text.IndexOf(MissingBinding, StringComparison.Ordinal) >= 0 &&
            (host.name == "Text" || host.name.StartsWith("Text - ", StringComparison.Ordinal) ||
             host.name.StartsWith("help_text_", StringComparison.Ordinal)) && LocEngine.ShouldTranslate())
            return Binding.Replace(text, "未定义按键「$1」");
        return text;
    }
}
