using System.Reflection;
using ValheimWorks;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

static void Prefix(string method, ObjectDB source) =>
    typeof(Recipes).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [source]);

var db = ObjectDB.instance = new ObjectDB();
Prefix("ValheimWorks_ReadWorldRecipes", db);
Check(Recipes.For(WorkKind.Fish).Count == 0, "Early Awake must not cache an empty catalog.");
var hammer = db.Add("Hammer");
var stove = new CookingStation();
var barrel = new Fermenter();
hammer.m_buildPieces = new PieceTable { m_pieces = [new("fermenter", barrel)] };
var flour = db.Add("BarleyFlour");
var dough = db.Add("BreadDough");
var honey = db.Add("Honey");
var berry = db.Add("Raspberry");
var baseItem = db.Add("MeadBaseTasty");
var barley = db.Add("BarleyWineBase");
var nonMead = db.Add("OtherBase");
var pie = db.Add("LoxPieUncooked");
var novel = db.Add("FutureOvenInput");
var raw = db.Add("FishRaw");
var fish = new[] { db.Add("Fish1"), db.Add("Fish3"), db.Add("Fish9") };
foreach (var f in fish) f.m_maxQuality = 5;
barrel.m_conversion.AddRange([(baseItem, db.Add("MeadTasty")), (barley, db.Add("BarleyWine")), (nonMead, honey)]);
stove.m_conversion.AddRange([(dough, db.Add("Bread")), (pie, db.Add("LoxPie")), (novel, db.Add("FutureFood"))]);
db.m_recipes.AddRange([
    new("Recipe_Bread", dough, 2, new Requirement(flour, 10)),
    new("Recipe_Mead", baseItem, 1, new(honey, 2), new(berry, 3), new(honey, 4)),
    new("Recipe_Wine", barley, 1, new Requirement(berry, 1)),
    new("Recipe_Other", nonMead, 1, new Requirement(honey, 1)),
    new("Recipe_Pie", pie, 2, new(flour, 2), new(berry, 2), new(honey, 1) { m_upgraderResource = true }),
    new("Recipe_Pie_Alt", pie, 1, new Requirement(flour, 3)),
    new("Recipe_New", novel, 3, new Requirement(dough, 2)),
    new("Recipe_Disabled", pie, 1, new Requirement(berry, 1)) { m_enabled = false },
    new("Recipe_Upgrade", pie, 1, new Requirement(berry, 1)) { m_noCraftOnlyUpgrade = true },
    new("Recipe_Fish1", raw, 1, new(fish[0], 1), new(fish[1], 1, 1), new(fish[2], 1, 2))
        { m_requireOnlyOneIngredient = true, m_qualityResultAmountMultiplier = 3 }
]);
Prefix("ValheimWorks_ReadMenuRecipes", db);
Check(Recipes.For(WorkKind.Prep).Count == 0, "Registration before DB indexing must be harmless.");
db.Ready = true;
Check(Recipes.For(WorkKind.Prep).Count == 0 && Recipes.For(WorkKind.Fish).Count == 15 &&
      Recipes.For(WorkKind.Kettle).Count == 2 && Recipes.For(WorkKind.Kneader).Count == 1,
    "A missing oven must not disable unrelated devices.");
hammer.m_buildPieces.m_pieces.Add(new("piece_oven", stove));
Prefix("ValheimWorks_ReadWorldRecipes", db);
db.m_recipes.Add(new("Modded_Pie", pie, 300, new Requirement(berry, 1)));
db.m_recipes[1].m_resources[1].m_amount = 99;
var player = new Player();
var mix = Recipes.For(WorkKind.Kneader).Single();
Check(mix.Inputs.Single() == (flour, 10) && mix.Product == dough && mix.Amount == 2, "Kneader proportions.");
player.Known.Add(flour.m_name);
Check(Recipes.Known(player, mix), "Kneader requires only flour.");
var kettle = Recipes.For(WorkKind.Kettle);
Check(kettle.Count == 2 && kettle.Any(x => x.Product == barley), "Mead and barley base classification.");
var recipe = Recipes.Find(WorkKind.Kettle, "Recipe_Mead");
Check(recipe.Inputs.SequenceEqual([(honey, 6), (berry, 3)]), "Coalescing and original quantity preservation.");
player.Known.Add(honey.m_name);
Check(!Recipes.Known(player, recipe), "Premature unlock.");
player.Known.Add(berry.m_name);
Check(Recipes.Known(player, recipe), "Complete materials must unlock.");
var prep = Recipes.For(WorkKind.Prep);
Check(prep.Count == 3 && prep.All(r => r.Product != dough) && prep.Count(r => r.Product == pie) == 2 &&
      prep.Any(r => r.Product == novel && r.Amount == 3), "Oven conversion scope or recipe variants.");
Check(Recipes.Find(WorkKind.Prep, "Recipe_Pie").Inputs.Length == 2, "Upgrade-only requirement.");
Check(Recipes.Find(WorkKind.Kettle, "Recipe_Pie") == null, "Wrong station lookup.");
var fillets = Recipes.For(WorkKind.Fish);
Check(fillets.Count == 15 && fillets.All(r => !Recipes.Known(player, r)), "Fish unlock.");
player.Known.Add(fish[1].m_name);
for (int i = 0; i < fish.Length; i++)
    for (int q = 1; q <= 5; q++)
    {
        var r = Recipes.Find(WorkKind.Fish, fish[i].name + "@" + q);
        Check(r.Inputs.Single() == (fish[i], 1) && r.Quality == q && r.Amount == 1 + 3 * (q - 1) + i &&
            Recipes.Known(player, r) == (i == 1), "Fish species, quality or bonus.");
    }
Check(Recipes.Find(WorkKind.Fish, "Fish1@6") == null, "Invalid quality accepted.");
Recipes.Reset();
var next = ObjectDB.instance = new ObjectDB { Ready = true };
foreach (var item in db.m_items) if (item.name != "Raspberry") next.Add(item.name);
Check(Recipes.Find(WorkKind.Kettle, "Recipe_Mead") == null, "Missing input may not become a cheaper recipe.");
var rebound = Recipes.For(WorkKind.Kneader).Single();
Check(rebound.Product != dough && rebound.Product.name == dough.name && rebound.Inputs[0].Item != flour,
    "References persisted across worlds.");
Console.WriteLine("Workshop vanilla scope, proportions, recipe variants, discovery, quality bonuses and session rebinding passed.");
