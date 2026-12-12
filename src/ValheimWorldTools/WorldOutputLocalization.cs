using System.Text.RegularExpressions;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private static readonly (Regex Pattern, string Chinese)[] WorldOutputTranslations =
    {
        Output(@"^Traders: (\d+)/(\d+)$", "商人营地：$1/$2"),
        Output(@"^Legendary: (\d+)/(\d+)$", "传奇商人地点：$1/$2"),
        Output(@"^Dungeon plots: (\d+), free: (\d+)$", "地牢场地：共 $1 处，空闲 $2 处"),
        Output(@"^Dungeon plots: (\d+) of (\d+) free, (\d+) in use, (\d+) promised, (\d+) being cleared",
            "地牢场地：共 $2 处，空闲 $1 处，使用中 $3 处，已预留 $4 处，清理中 $5 处"),
        Output(@"; (\d+) abandoned room\(s\) put out(?=\.$)", "，已回收 $1 处废弃房间"),
        Output(@"^Dungeon plots: the report failed \(see the server log\)\.$", "无法查询地牢场地，请查看服务器日志。"),
        Output(@"^Dungeon plots: ask the server\.$", "地牢场地状态请在服务器查询。"),
        Output(@"^The world is not loaded yet\.$", "世界尚未加载。"),
        Output(@"^The world is still generating its locations - check again later\.$", "世界地点仍在生成，请稍后再试。"),
        Output(@"^World refresh (\d+) started\. Every explored zone catches up when a player comes near it: seed plants, wild bushes and mushrooms appear, chests that still hold their loot get one roll\.$",
            "第 $1 次世界资源更新已登记。玩家接近已探索区域时，会补生成种子植物、野生灌木和蘑菇，战利品尚未取走的箱子会再抽取一次奖励。"),
        Output(@"^World refresh (\d+) started\. Every explored zone catches up when a player comes near it: seed plants, wild bushes and mushrooms appear, chests that still hold their loot get one roll \(chest items are off: ItemSource takes them from quests\)\.$",
            "第 $1 次世界资源更新已登记。玩家接近已探索区域时，会补生成种子植物、野生灌木和蘑菇。当前园艺物品来源设置为任务，箱子不会追加奖励。"),
        Output(@"^Force-searching for (\d+) missing locations in this world\. Explored zones are checked directly, then safe unexplored zones; a camp with no regular spot is put on the flattest free place left and its ground is levelled\. The server will report and save the result\.$",
            "正在为 $1 处缺失的地点寻找位置。先检查已探索区域，再检查安全的未探索区域。找不到常规位置的营地会放在剩余最平坦的空地，并平整地面。服务器会报告并保存结果。"),
        Output(@"^All ImmersiveTrader camps and Mieteg sites already exist in this save\.(?: Nothing changed\.)?", "当前存档已有全部商人营地和米特格地点，无需补生成。"),
        Output(@"^ImmersiveTrader camp generation is already running\.$", "商人营地正在生成。"),
        Output(@"^The server world must be fully loaded before generating camps\.$", "服务器世界完全加载后，才能生成商人营地。"),
        Output(@"^Valheim is still generating world locations\. Wait for it to finish and retry\.$", "世界地点仍在生成，请等生成完成后重试。"),
        Output(@"^This Valheim version has no compatible mid-game location API\. No world data was changed\.$", "当前游戏版本不支持游玩中补生成地点，世界数据未修改。"),
        Output(@"^Could not start camp generation\. Check the server log; no locations were added\.$", "无法开始生成商人营地。未添加地点，请查看服务器日志。"),
        Output(@"Camp watchdog: (\d+) camps: (\d+) standing, (\d+) not placed yet, (\d+) without a location object",
            "营地检查：共 $1 处，已建成 $2 处，待放置 $3 处，缺少地点对象 $4 处"),
        Output(@"; (\d+) placed from the server just now", "，服务器刚放置了 $1 处"),
        Output(@"Run 'it camps status' for each camp\.", "输入 it camps status 可查看各营地。"),
        Output(@"^ImmersiveTrader force: registered (\d+)/(\d+) missing locations \((\d+) explored, (\d+) unexplored\); world save ",
            "商人地点补生成：已登记 $1/$2 处，其中 $3 处位于已探索区，$4 处位于未探索区。"),
        Output(@"requested\. Complete prefabs appear when their zones load or reload\.", "已请求保存世界。区域载入或重载时会生成完整地点。"),
        Output(@"FAILED\. Complete prefabs appear when their zones load or reload\.", "世界保存失败。区域载入或重载时会生成完整地点。"),
        Output(@"unchanged\. Complete prefabs appear when their zones load or reload\.", "世界存档无变化。区域载入或重载时会生成完整地点。"),
        Output(@" (\d+) had no regular spot and took the flattest free place left; rough ground is levelled under them\.",
            "有 $1 处找不到常规位置，已安排在剩余最平坦的空地并平整地面。"),
        Output(@" (\d+) optional Mieteg sites were left out \(minimum (\d+) reached\)\.", "已达到米特格地点至少 $2 处的要求，另有 $1 处可选地点已跳过。"),
        Output(@" Still missing: ([^.\r\n]+)\.", "仍缺少：$1。"),
        Output(@"ImmersiveTrader locations in this save: camps (\d+)/(\d+), Mieteg sites (\d+)/(\d+) \(force guarantees every camp and at least (\d+) sites\);\s*(\d+) forced locations await zone reload\. Generation ",
            "当前存档有商人营地 $1/$2 处、米特格地点 $3/$4 处。强制补生成保证全部营地和至少 $5 处米特格地点。另有 $6 处地点等待区域重载。生成任务"),
        Output(@"(?<=生成任务)is running\.", "正在执行。"),
        Output(@"(?<=生成任务)is idle\.", "当前空闲。"),
        Output(@"^Camps:$", "营地："),
        Output(@"(?<=: )searching for a place, check again later$", "正在寻找位置，请稍后再试"),
        Output(@"(?<=: )not there, report at the discord$", "未找到营地，可在 Discord 报告"),
        Output(@"(?<= - )standing$", "已建成"),
        Output(@"(?<= - )broken, rebuilt when you get there$", "营地已损坏，抵达时会重建"),
        Output(@"(?<= - )ready, appears when you get there$", "已准备就绪，抵达时会出现"),
        Output(@"^No locations to generate\.$", "没有需要生成的地点。"),
        Output(@"^Error: No valid location ids\.$", "错误：没有有效的地点标识。"),
        Output(@"^Error: No valid vegetation ids\.$", "错误：没有有效的植被标识。"),
        Output(@"^Error: Location id ([^\r\n]+) not recognized\.$", "错误：无法识别地点 ID $1。"),
        Output(@"^Error: Vegetation id ([^\r\n]+) not recognized\.$", "错误：无法识别植被 ID $1。"),
        Output(@"^Output written to the log file instead of the console\.?$", "输出已写入日志文件。"),
        Output(@"^Generate completed\. (\d+) zones generated\.$", "已生成 $1 个区块。"),
        Output(@"^Generate completed\. (\d+) zones generated\. (\d+) errors\.$", "已生成 $1 个区块，发生 $2 个错误。"),
        Output(@"^Reset locations completed\. (\d+) locations reseted\.$", "已重置 $1 个地点。"),
        Output(@"^Reset locations completed\. (\d+) locations reseted\. (\d+) errors\.$", "已重置 $1 个地点，发生 $2 个错误。"),
        Output(@"^Spawn missing locations completed\. (\d+) locations spawned to already generated areas\.$",
            "已在现有区块补生成 $1 个缺失地点。"),
        Output(@"^Spawn missing locations completed\. (\d+) locations spawned to already generated areas\. (\d+) errors\.$",
            "已在现有区块补生成 $1 个缺失地点，发生 $2 个错误。"),
        Output(@"^Generating locations ([^.\r\n]+)\. This may take a while\.\.\.$", "正在生成地点 $1，可能需要一些时间……"),
        Output(@"^Generate locations(.*) in explored zones\.$", "在已探索区域生成地点$1。"),
        Output(@"^Generate locations(.*) in unexplored zones\.$", "在未探索区域生成地点$1。"),
        Output(@"^Generate locations(.*)\.$", "生成地点$1。"),
        Output(@"^(\d+) locations(.*) added to the world \(total amount in the world: (\d+)\)\.$",
            "新增 $1 处地点$2，当前世界合计 $3 处。"),
        Output(@"^(\d+) locations(.*) removed from the world \(total amount in the world: (\d+)\)\.$",
            "移除 $1 处地点$2，当前世界合计 $3 处。"),
        Output(@"^Add vegetation(.*) to zones\. Player base detection \((\d+)x(\d+) safe zones\)\.$",
            "向区块添加植被$1。已启用基地检测，保护范围为 $2×$3 个区块。"),
        Output(@"^Add vegetation(.*) to zones\. No player base detection\.$", "向区块添加植被$1。未启用基地检测。"),
        Output(@"^Add vegetation completed\. (\d+) vegetations added\.$", "植被补生成完成，新增 $1 株。"),
        Output(@"^Add vegetation completed\. (\d+) vegetations added\. (\d+) errors\.$", "植被补生成结束，新增 $1 株，遇到 $2 个错误。"),
        Output(@"^Operation failed: (.*)\. Remaining queued operations will be cancelled\. Changes already made are not rolled back\.$",
            "操作失败：$1。队列中剩余操作已取消，已完成的更改会保留。")
    };

    private static (Regex, string) Output(string pattern, string chinese) =>
        (new Regex(pattern, RegexOptions.Multiline | RegexOptions.CultureInvariant), chinese);

    private static string LocalizeWorldOutput(string text)
    {
        foreach (var entry in WorldOutputTranslations)
            text = entry.Pattern.Replace(text, entry.Chinese);
        return text;
    }
}
