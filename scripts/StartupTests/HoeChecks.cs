using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.TerrainTools;

static class HoeChecks
{
	internal static void Run()
	{
		var player = new Player();
		var cost = typeof(HoeStamina).GetMethod("Cost", BindingFlags.Static | BindingFlags.NonPublic)!;
		void Check(string tool, bool free, string piece = "")
		{
			player.Tool.name = tool;
			player.Selection.name = piece;
			object[] args = [player, 5f];
			cost.Invoke(null, args);
			if (HoeStamina.CanUse(player, 5) != free || (float)args[1] != (free ? 0f : 5f))
				throw new Exception($"Stamina check and charge disagree for {tool} {piece}.");
		}
		Settings.Ready = false;
		Check("Hoe", false);
		Settings.Ready = true;
		Check("Hoe", true);
		Check("DirtyHoe", true);
		Check("Hammer", false);
		Check("ATM_Shovel", false);
		Check("Cultivator", true, "cultivate_v2_square");
		Check("Cultivator", false, "sapling_carrot");
		TerrainModule.HoeStaminaUsage.Value = true;
		Check("Hoe", false);
		Check("DirtyHoe", true);
		LandscapeSettings.staminaUsage.Value = true;
		Check("DirtyHoe", false);

		var patch = typeof(HoeStamina).GetMethod("CheckPlacement", BindingFlags.Static | BindingFlags.NonPublic)!;
		var code = new[] { typeof(Player), typeof(Character) }.Select(type =>
			new CodeInstruction(OpCodes.Callvirt, type.GetMethod(nameof(Player.HaveStamina))!)).ToArray();
		var patched = (IEnumerable<CodeInstruction>)patch.Invoke(null, [code])!;
		if (patched.Count(i => i.opcode == OpCodes.Call && ((MethodInfo)i.operand).Name == "CanUse") != 2)
			throw new Exception("Placement stamina pre-checks were not redirected.");
		Console.WriteLine("Hoe costs, zero-stamina placement, tool isolation and synchronized rule changes passed.");
	}
}

class Character { public virtual bool HaveStamina(float amount) => false; }
class Player : Character
{
	public readonly Piece Tool = new(), Selection = new();
	public bool m_buildPieces => true;
	public Piece GetRightItem() => Tool;
	public Piece GetSelectedPiece() => Selection;
	public override bool HaveStamina(float amount) => false;
	public void UpdatePlacement() {}
	public float GetBuildStamina() => 5;
}
class Piece
{
	public string name;
	public Piece m_dropPrefab => this;
	public static implicit operator bool(Piece p) => p != null;
}
class Option { public bool Value; }
static class Settings { public static bool Ready; }
static class TerrainModule { public static Option HoeStaminaUsage = new(); }
static class LandscapeSettings { public static Option staminaUsage = new(); }
