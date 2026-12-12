using System;
using System.Diagnostics;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimCN;

[BepInPlugin(ValheimCNPlugin.GUID, ValheimCNPlugin.NAME, ValheimCNPlugin.VERSION)]
[BepInDependency("Marsarah.MarsarahUI", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(AaaCraftingSearchPatch.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
public class ValheimCNPlugin : BaseUnityPlugin
{
	public const string GUID = "Anonymous.ValheimCN";

	public const string NAME = "ValheimCN - 英灵汉化";

	public const string VERSION = "1.3.33";

	internal static ValheimCNPlugin Instance;

	internal static Harmony HarmonyInstance;

	internal static readonly bool QuietConsole = true;

	internal static ConfigEntry<bool> CfgEnabled;

	internal static ConfigEntry<bool> CfgLoadingTips;

	internal static ConfigEntry<bool> CfgConfigDescriptions;

	internal static ConfigEntry<bool> CfgVerbose;

	internal static ConfigEntry<string> CfgDebugStrings;

	internal static ConfigEntry<bool> CfgShowPanelButton;

	internal static ConfigEntry<bool> CfgBridgeGameResources;

	internal static ConfigEntry<bool> CfgUnattributedFallback;

	internal static ConfigEntry<bool> CfgJotunnTakeover;

	internal static ConfigEntry<bool> CfgTokenBridge;

	internal static ConfigEntry<bool> CfgJotunnOfficialFill;

	internal static ConfigEntry<bool> CfgPointDirect;

	private bool _cfgSwitchWasOn = true;

	internal static bool InfoMuted
	{
		get
		{
			if (CfgVerbose != null && CfgVerbose.Value)
			{
				return false;
			}
			return QuietConsole;
		}
	}

	private void Awake()
	{
		Stopwatch startup = Stopwatch.StartNew();
		Instance = this;
		try
		{
			CfgEnabled = Config.Bind("00 - 总开关", "启用汉化", defaultValue: true, "关闭后本插件完全不介入，所有 MOD 保持英文原文。");
			CfgLoadingTips = Config.Bind("01 - 汉化范围", "汉化增强加载提示", defaultValue: true, "MarsarahUI 的增强加载提示原本只在游戏语言为英文时生效。开启后，中文环境下也显示这些提示的中文版。");
			CfgConfigDescriptions = Config.Bind("01 - 汉化范围", "汉化配置文件说明", defaultValue: true, "把各 MOD 的配置界面汉化：条目名、分组标题、候选项（如 Digital Clock），以及 cfg 文件里的说明文字。只改显示文字，不改键名，你已有的设置值不会丢。");
			CfgBridgeGameResources = Config.Bind("01 - 汉化范围", "桥接游戏原生资源名", defaultValue: true, "自动把 MOD 直接复用的游戏资源 / 地点（如 AutoPOIMarker 的地图标记）的英文标识符，桥接到游戏官方中文名（prefab / 地点的本地化）。能减少手写词典量且用官方译名。仅整串精确匹配、非 English 才生效；若发现误翻可在 cfg 里关掉。");
			CfgUnattributedFallback = Config.Bind("01 - 汉化范围", "无归属时整串兜底", defaultValue: false, "【默认关闭 · 2026-10-15 起】MOD 的物品名、建造名等显示在**游戏原版界面**里时（工艺合成列表、背包与悬停、地图标记），写文字的是游戏自己的代码，插件原本判断不出该问哪个 MOD 的词典 —— 旧做法是拿这条文字去所有已启用词典里「整串唯一命中」蒙一个译文（多种译文冲突就保持原文）。这本质是**猜**，作者写法千人千面，猜不可能全对。新做法：**不猜**。插件改为把「这条串 + 它唯一对应哪份词典」记进缺口清单，下次导出时直接回填到正确的那份词典 —— 补上之后由归属层精确命中，不再需要兜底。开启本项＝退回旧的猜测行为（过渡期万一某个 MOD 显示异常可临时打开）。");
			CfgTokenBridge = Config.Bind("01 - 汉化范围", "跨词典桥接 $token", defaultValue: true, "【2026-10-15 新增】MOD 代码里的 $token（如 $mp_choice_light）会先经本插件替换再交给游戏展开。默认开启＝与旧行为一致：某份词典声明过的 token，任何 MOD（含原版/Jotunn 中间层）都能借用其译文。若两个 MOD 用了同名 token 且译法不同，插件会自动弃权保持英文。关掉后只有「token 名字与某份已加载词典同名」这一条路也切断 —— $token 只由发出它的 MOD 自己的词典解释，可彻底杜绝跨 MOD 寄生（代价：依赖他 MOD token 的界面会退回英文）。");
			CfgJotunnTakeover = Config.Bind("01 - 汉化范围", "接管 Jotunn MOD 语言表", defaultValue: true, "很多 MOD 靠 Jotunn 提供多语言表，但 Jotunn 有个缺陷会让「MOD 自带中文」永远不生效：英文表先占住游戏语言表，随后整张中文表被拒。开启后，插件会在 MOD 语言加载完成后，把本插件词典的译文直接写进游戏语言表——既让本插件的汉化覆盖 MOD 自带中文，也让 MOD 自带的中文第一次真正显示出来。若发现某个 MOD 的界面被改坏，可关掉此项（关掉后回到「谁先占坑谁生效」的原状）。");
			CfgJotunnOfficialFill = Config.Bind("01 - 汉化范围", "补写 MOD 自带中文（未汉化部分）", defaultValue: true, "接管 Jotunn 语言表时，本插件词典没有覆盖、而 MOD 自带中文有的条目，把 MOD 自带的中文写进游戏语言表（总比显示英文好）。关掉后只写本插件词典的译文，未覆盖的部分保持 MOD 原样（通常是英文）。");
			CfgVerbose = Config.Bind("02 - 调试", "输出详细日志", defaultValue: false, "在 BepInEx 日志里打印每一条被替换的文本，以及**没有命中词典**的英文串（带控件名）。排查「词典里有、界面还是英文」时打开它。会让日志文件变大。");
			CfgDebugStrings = Config.Bind("02 - 调试", "调试串", "", "逗号分隔的子串（如：Fehu,Max carry）。只对**包含其中任一子串**的文本输出「进入/返回」定点诊断日志（含换行、颜色标签等不可见字符的转义形态），与「输出详细日志」无关、开销极小。用于追踪个别串在管线里的真实形态；排查完清空即可。");
			CfgPointDirect = Config.Bind("01 - 汉化范围", "点级返回值直取", defaultValue: true, "有一类文案的模板没有任何字面量锚（如附魔名的「X of Y」、花费的「Xx Y」、词缀值的「+N STR」），拼接后整串与模板不相等 ⇒ 串层通道结构上匹配不到，界面留英文。开启后，插件会把这些「串层无解」模板的宿主方法（产出文案的那个方法）找出来，在它的**返回值**处直接取完整串翻译 —— 归属与语境都由调用栈天然保证，不会误伤别的 MOD。若发现某个 MOD 的对白/数值显示异常，可关掉此项。");
			CfgShowPanelButton = Config.Bind("03 - 汉化界面", "主菜单显示汉化按钮", defaultValue: true, "在游戏主菜单底部显示「英灵汉化」按钮，可以查看已汉化的 MOD 和导出词典。");
			LocEngine.Initialize(Paths.ConfigPath, Logger);
			HarmonyInstance = new Harmony(GUID);
			PatchAllSafe(HarmonyInstance);
			TextSetTextPatch.Apply(HarmonyInstance);
			GuiLabelPatch.Apply(HarmonyInstance);
			TextApiPatches.Apply(HarmonyInstance);
			ConfigSavePatch.Apply(HarmonyInstance);
			ConfigManagerPatches.Install(HarmonyInstance);
			WriteSideLedgerPatch.Install(HarmonyInstance);
			ProductionLedgerPatch.Install(HarmonyInstance);
			FaceHookInstaller.Install(HarmonyInstance);
			JotunnLocalizationTakeover.Install(HarmonyInstance, quiet: false);
			PointDirectBridge.Install(HarmonyInstance);
			HangWatchdog.Start(Thread.CurrentThread);
			StringCapturer.Load();
			string status = CfgEnabled.Value ? $"已加载 {LocEngine.DictCount} 份词典，另有 {LocEngine.PendingDictCount} 份等待对应 MOD。" : "汉化总开关已关闭。";
			Logger.LogInfo($"{NAME} {VERSION} 初始化用时 {startup.ElapsedMilliseconds} ms。{status}");
			Log("[ValheimCN] 归属通道：" + LocEngine.AttributionSummary());
		}
		catch (Exception ex)
		{
			Logger.LogError("ValheimCN 初始化失败：" + ex);
		}
	}

	private void OnApplicationQuit()
	{
		try
		{
			Log("[ValheimCN] 归属通道（退出快照）：" + LocEngine.AttributionSummary());
		}
		catch
		{
		}
		try
		{
			StringCapturer.Save();
		}
		catch
		{
		}
	}

	private void PatchAllSafe(Harmony harmony)
	{
		int num = 0;
		int num2 = 0;
		try
		{
			Type[] types = typeof(ValheimCNPlugin).Assembly.GetTypes();
			foreach (Type type in types)
			{
				if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length != 0)
				{
					try
					{
						new PatchClassProcessor(harmony, type).Patch();
						num++;
					}
					catch (Exception ex)
					{
						num2++;
						Logger.LogError("补丁类 " + type.Name + " 应用失败（已跳过，其余补丁不受影响）：" + ex.Message);
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Logger.LogError("枚举补丁类失败：" + ex2.Message);
		}
		Log("Harmony 补丁应用完成：成功 " + num + " 类，失败 " + num2 + " 类。");
	}

	private void Update()
	{
		HangWatchdog.Heartbeat();
		long now = PerfMeter.Now;
		try
		{
			LocEngine.Tick();
			ConfigManagerPatches.TryLateInstall();
			SnapPointConfigText.TryLateInstall();
			VneiDisplayPatch.TryLateInstall();
			ImmersiveTraderQuestText.TryLateInstall();
			ImmersiveTraderGameplayText.TryLateInstall();
			CompendiumPatch.TryLateInstall();
			CllcLocalization.TryLateInstall();
			PlanBuildHoverText.TryLateInstall();
			ShipyardGameplayText.TryLateInstall();
			ModDisplayText.TryLateInstall();
			SeasonsDiagnosticsText.TryLateInstall();
			GeneratedDropConfigText.TryLateInstall();
			JotunnLocalizationTakeover.Tick();
			PointDirectBridge.Tick();
			FaceHookInstaller.Tick();
			bool flag = CfgConfigDescriptions != null && CfgConfigDescriptions.Value;
			if (flag && !_cfgSwitchWasOn)
			{
				ConfigLocalizer.RequestAll();
			}
			_cfgSwitchWasOn = flag;
			ConfigLocalizer.Drain();
			LocEngine.DrainPending();
		}
		catch (Exception)
		{
		}
		finally
		{
			PerfMeter.EndFrame(now);
		}
	}

	internal static void Log(string msg)
	{
		if (!InfoMuted)
		{
			Instance?.Logger.LogInfo(msg);
		}
	}

	internal static void Warn(string msg)
	{
		Instance?.Logger.LogWarning(msg);
	}

	internal static void Error(string msg)
	{
		Instance?.Logger.LogError(msg);
	}
}
