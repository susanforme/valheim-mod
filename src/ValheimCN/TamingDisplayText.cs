using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace ValheimCN;

internal static class TamingDisplayText
{
    // Only display literals from BetterTameHover. Its other strings include ZDO keys and method names.
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["Not tameable \n"] = "无法驯服\n",
        ["Prefab name is: "] = "生物 ID：",
        ["Prefab is: "] = "生物 ID：",
        [", is commandable= "] = "，可接受指令：",
        ["Pregnancy chance is too high: "] = "繁殖判定阈值过高：",
        ["\n Check the config and reduce"] = "\n请在配置中调低该值。",
        ["s\\"] = " 秒 / ",
        ["s"] = " 秒",
        ["s</b></color>)"] = " 秒</b></color>)",
        ["isValid: "] = "网络对象有效：",
        ["\nPregchance= "] = "\n繁殖判定阈值：",
        ["\nIsNotAlerted= "] = "\n已放松警戒：",
        ["\nIsNotHungry= "] = "\n处于饱食状态：",
        ["\nChanceToBreed: "] = "\n繁殖机会：",
        ["False"] = "否",
        ["True("] = "是（",
        ["%)"] = "%）",
        ["\nLess than max instance: True"] = "\n附近数量低于上限：是",
        ["\nLess than max instance: False"] = "\n附近数量低于上限：否",
        ["\nLess than max instance: False (needs mate)"] = "\n附近数量检查未通过（缺少配偶）",
        ["\nMax="] = "\n上限：",
        [", Mates="] = "，配偶：",
        [", Offspring="] = "，幼崽：",
        ["\nReady Mates="] = "\n可繁殖的配偶：",
        ["\nClosest 3 Creatures within range of "] = "\n附近最近的 3 只生物（半径 ",
        [" units are:\n"] = " 米）：\n",
        ["\nLess than max instance: Error"] = "\n附近数量检查出错",
        ["\nis invoking Procreate"] = "\n繁殖检查已启动",
        ["\nis invoking but not Procreate"] = "\n定时任务已启动，繁殖检查尚未启动",
        ["\nis not invoking"] = "\n定时任务尚未启动",
        ["\nLovePoints: "] = "\n求偶进度：",
        [" out of "] = " / ",
        ["(Tamed)"] = "（已驯服）",
        ["(Untamed)"] = "（未驯服）",
        ["(NotTameable)"] = "（无法驯服）",
        ["n/a"] = "无",
        ["n/a2"] = "无",
        ["n/a3"] = "无",
    };

    internal static IEnumerable<CodeInstruction> LocalizeHover(IEnumerable<CodeInstruction> instructions)
    {
        var selectLanguage = AccessTools.DeclaredMethod(typeof(TamingDisplayText), nameof(SelectLanguage));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode == OpCodes.Ldstr && Labels.TryGetValue((string)instruction.operand, out var chinese))
            {
                yield return new CodeInstruction(OpCodes.Ldstr, chinese);
                yield return new CodeInstruction(OpCodes.Call, selectLanguage);
            }
        }
    }

    private static string SelectLanguage(string original, string chinese) =>
        LocEngine.ShouldTranslate() ? chinese : original;

    internal static IEnumerable<CodeInstruction> LocalizeOffspringName(IEnumerable<CodeInstruction> instructions)
    {
        var name = AccessTools.Field(typeof(Character), nameof(Character.m_name));
        var localize = AccessTools.DeclaredMethod(typeof(TamingDisplayText), nameof(OffspringKey));
        foreach (var instruction in instructions)
        {
            // Character.m_name is display text. The Unity prefab name also identifies the creature in saved worlds.
            if (instruction.StoresField(name))
                yield return new CodeInstruction(OpCodes.Call, localize).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
            yield return instruction;
        }
    }

    private static string OffspringKey(string name) => name switch
    {
        "Fawn" => "$lmtycn_fawn",
        "Fenring Pup" => "$lmtycn_fenring",
        "Ulv Pup" => "$lmtycn_ulv",
        "Volture Chick" => "$lmtycn_volture",
        "Kvester" => "$lmtycn_kvester",
        _ => name
    };
}
