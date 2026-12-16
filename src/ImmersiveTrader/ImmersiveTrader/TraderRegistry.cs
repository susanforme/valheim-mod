using System.Collections.Generic;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

public static class TraderRegistry
{
	public static readonly IReadOnlyList<TraderDefinition> Traders = new List<TraderDefinition>
	{
		new TraderDefinition("midka", Tr.N("Midka"), Tr.N("Meadows"), 0, Tr.N("War healer & field medic")),
		new TraderDefinition("troldad", Tr.N("Troldad"), Tr.N("Meadows"), 0, Tr.N("He came back to life after stroke like this"), LiesAboutRewards: true),
		new TraderDefinition("grimvald", Tr.N("Grimvald"), Tr.N("Black Forest"), 1, Tr.N("Forest quartermaster")),
		new TraderDefinition("rudy_warg", Tr.N("Rudy Warg"), Tr.N("Black Forest"), 1, Tr.N("Tracker of the old forest")),
		new TraderDefinition("mokra_dzika", Tr.N("Mokra Dzika"), Tr.N("Swamp"), 2, Tr.N("Swamp herbalist")),
		new TraderDefinition("encek", Tr.N("Encek"), Tr.N("Swamp"), 2, Tr.N("Pro Roguelike player")),
		new TraderDefinition("hrothgar", Tr.N("Hrothgar"), Tr.N("Mountains"), 3, Tr.N("Wolf hunter of the high peaks")),
		new TraderDefinition("ylva_frost", Tr.N("Ylva Frost"), Tr.N("Mountains"), 3, Tr.N("Keeper of frost and mountain herbs")),
		new TraderDefinition("bjarki_goldtooth", Tr.N("Bjarki Goldtooth"), Tr.N("Plains"), 4, Tr.N("Gold-toothed caravan master")),
		new TraderDefinition("ragnar_turnipson", Tr.N("Ragnar Turnipson"), Tr.N("Plains"), 4, Tr.N("Plains cook and stubborn farmer")),
		new TraderDefinition("cmok", Tr.N("Tyrron"), Tr.N("Mistlands"), 5, Tr.N("Dungeon Hunter")),
		new TraderDefinition("grelka", Tr.N("Grelka"), Tr.N("Mistlands"), 5, Tr.N("Mistlands mushroom forager")),
		new TraderDefinition("spalony_zenek", Tr.N("Spalony Zenek"), Tr.N("Ashlands"), 6, Tr.N("Ashlands scavenger and firebrand")),
		new TraderDefinition("skjold_cinderborn", Tr.N("Skjold Cinderborn"), Tr.N("Ashlands"), 6, Tr.N("Shieldsmith of the burning coast")),
		new TraderDefinition("legendary_mieteg", Tr.N("Legendary Mieteg"), Tr.N("Special"), 99, Tr.N("Legendary cache and jackpot"), LiesAboutRewards: false, IsLegendary: true)
	};

	public static void Initialize()
	{
	}
}
