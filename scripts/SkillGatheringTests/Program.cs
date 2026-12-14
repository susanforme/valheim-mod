using System;
using System.Reflection;
using AllInOne;
using AllInOne.SkillFeatures;

int checks=0;
void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
    ++checks;
}
void Damage(float expected, string scenario, float level = 100)
{
    var hit=new HitData();
    foreach (var (target, patch) in new [] { (typeof(MiningSkillBonus),"MineRock_RPC_Hit_Patch"), (typeof(WoodcuttingSkillBonus),"TreeBase_RPC_Damage_Patch") })
    {
        hit.m_skill = target == typeof(MiningSkillBonus) ? Skills.SkillType.Pickaxes : Skills.SkillType.WoodCutting;
        hit.m_skillLevel = level;
        target.GetNestedType(patch,BindingFlags.NonPublic).GetMethod("Prefix",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,[hit]);
    }
    Check(Math.Abs(hit.m_damage.m_pickaxe-expected)<.001,scenario+" (mine)");
    Check(Math.Abs(hit.m_damage.m_chop-expected)<.001,scenario+" (tree)");
}
Damage(100,"No local bonus before server sync");
Settings.Ready=true;
Damage(140,"Only strongest direct bonus once");
PerkConfig.MiningDmgMod = PerkConfig.WoodCuttingDmgMod = new(.1f);
Damage(125,"Alternate bonus wins when higher");
PerkConfig.EnableMining = PerkConfig.EnableWoodcutting = new(false);
Damage(125,"Secondary skill works independently");
SkillHitUtil.Level = -100;
Damage(75,"Negative skill penalty preserved");
SkillHitUtil.Level = 100;
SkillServices.Settings.WoodcuttingBonusEnabled = SkillServices.Settings.MiningBonusEnabled = new(false);
Damage(100,"Both off");
PerkConfig.EnableMining = PerkConfig.EnableWoodcutting = new(true);
Damage(110,"Primary perk works independently");
PerkConfig.MiningBonusesPastLevel100 = PerkConfig.WoodcuttingBonusesPastLevel100 = new(true);
Damage(115, "Uncapped skill survives dispatch", 150);
var work = new GatherWork();
int first = work.Begin(5, 10);
Check(first != 0 && work.Active(first), "first sweep");
Check(work.Begin(8, 10) == 0, "nested sweep blocked");
int next = work.Begin(16, 10);
Check(next != 0 && !work.Active(first), "timeout cancels stale work");
work.End(first);
Check(work.Active(next), "late completion cannot end a new job");
work.Reset();
Check(!work.Active(next), "disconnect invalidates pending job");
int current = work.Begin(16,10);
Check(current != next && work.Active(current), "old job cannot resume after reset");
foreach (var (quantity, max, stacks) in new[] {(0,10,0),(1,10,1),(10,10,1),(11,10,2),(29,10,3),(25,1,25)})
{
    int count=0, total=0, remaining=quantity;
    while (GatherWork.NextStack(ref remaining,max,out int stack)) { total+=stack; ++count; }
    Check(quantity==total && count==stacks, "no excess or missing drops");
}
Check(GatherWork.UseLegacyHarvest(true,true,false,true), "no crop overlap");
Check(!GatherWork.UseLegacyHarvest(true,true,true,true), "main harvesting takes precedence");
Check(!GatherWork.UseLegacyHarvest(false,true,false,true), "no unsynced harvest");
Check(!GatherWork.UseLegacyHarvest(true,true,false,false), "AOE toggle disables both pathways");
Check(GatherWork.ExtraDrops(2, 100, .5f, 3, .25f) == 3, "overlapping rewards use max, never sum");
Check(GatherWork.ExtraDrops(2, 50, .5f, 3, .3f) == 2, "failed alternate roll keeps primary");
Check(GatherWork.ExtraDrops(1, 100, .5f, 0, .01f) == 1, "disabled reward");
Check(GatherWork.ExtraDrops(1, 0, 1, 4, 0) == 1, "zero chance");
Check(GatherWork.ExtraDrops(1, 100, 1, 4, 1) == 4, "guaranteed harvest");
Check(GatherWork.DirectMultiplier(150, 1, true, .5f, true) == 1.75f, "uncapped skill");
Check(GatherWork.DirectMultiplier(150, 1, true, .5f, false) == 1.5f, "capped skill");
Console.WriteLine($"{checks} skill gathering and mining checks passed.");
