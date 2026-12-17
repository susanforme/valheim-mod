using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;

namespace ValheimWorks;

internal sealed class WorkRecipe(string id, ItemDrop product, int amount, (ItemDrop Item, int Count)[] inputs, int quality)
{
    internal readonly string Id = id;
    internal readonly ItemDrop Product = product;
    internal readonly int Amount = amount;
    internal readonly (ItemDrop Item, int Count)[] Inputs = inputs;
    internal readonly int Quality = quality;
}

[HarmonyPatch]
internal static class Recipes
{
    // Capture the game's data before third-party registration or balance edits.
    // These definitions contain only vanilla IDs and numbers, never scene objects.
    private sealed class Definition(WorkKind kind, string id, string product, int amount,
        (string Name, int Count)[] inputs, int quality = 0)
    {
        internal readonly WorkKind Kind = kind;
        internal readonly string Id = id, Product = product;
        internal readonly int Amount = amount, Quality = quality;
        internal readonly (string Name, int Count)[] Inputs = inputs;
    }

    private static readonly List<Definition> Vanilla = new()
    {
        new(WorkKind.Kneader, "BreadDough", "BreadDough", 2, new[] { ("BarleyFlour", 10) })
    };
    private static ObjectDB bound;
    private static readonly Dictionary<WorkKind, List<WorkRecipe>> choices = new();
    private static readonly Dictionary<(WorkKind, string), WorkRecipe> index = new();

    [HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
    private static void ValheimWorks_ReadMenuRecipes(ObjectDB other) => Capture(other);

    [HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ObjectDB), "Awake")]
    private static void ValheimWorks_ReadWorldRecipes(ObjectDB __instance) => Capture(__instance);

    private static void Capture(ObjectDB db)
    {
        if (!db || db.m_recipes.Count == 0) return;
        bool kettle = !Vanilla.Exists(static x => x.Kind == WorkKind.Kettle);
        bool prep = !Vanilla.Exists(static x => x.Kind == WorkKind.Prep);
        bool fish = !Vanilla.Exists(static x => x.Kind == WorkKind.Fish);
        if (!kettle && !prep && !fish) return;

        int previous = Vanilla.Count;
        var products = new Dictionary<string, WorkKind>(StringComparer.Ordinal);
        if (kettle || prep) ReadConversions(db, products, kettle, prep);
        foreach (var recipe in db.m_recipes)
        {
            if (!recipe || !recipe.m_item || !recipe.m_enabled || recipe.m_noCraftOnlyUpgrade ||
                recipe.m_amount <= 0 || recipe.m_resources == null || recipe.m_resources.Length == 0) continue;
            string product = recipe.m_item.name;
            if (fish && product == "FishRaw" && recipe.m_requireOnlyOneIngredient)
            {
                AddFish(recipe);
                continue;
            }
            if (!products.TryGetValue(product, out var kind) || recipe.m_requireOnlyOneIngredient) continue;
            var inputs = Ingredients(recipe);
            if (inputs == null || inputs.Length == 0 || string.IsNullOrEmpty(recipe.name)) continue;
            // Distinct recipes may produce the same item. Never persist the list position or translated name.
            Vanilla.Add(new Definition(kind, recipe.name, product, recipe.m_amount, inputs));
        }
        if (Vanilla.Count != previous) Reset();
    }

    // Awake precedes UpdateRegisters. Read the raw hammer table without needing
    // ZNetScene or a local player. A missing station cannot disable another device.
    private static void ReadConversions(ObjectDB db, Dictionary<string, WorkKind> products, bool kettle, bool prep)
    {
        var hammer = db.m_items.Find(static item => item && item.name == "Hammer");
        if (!hammer || !hammer.TryGetComponent(out ItemDrop tool)) return;
        var table = tool.m_itemData.m_shared.m_buildPieces;
        if (!table) return;
        foreach (var piece in table.m_pieces)
        {
            if (!piece) continue;
            if (kettle && piece.name == "fermenter" && piece.TryGetComponent(out Fermenter fermenter))
            {
                foreach (var conversion in fermenter.m_conversion)
                {
                    if (!conversion.m_from || !conversion.m_to) continue;
                    string name = conversion.m_from.name;
                    // Fire resistance uses a different prefab prefix at the same mead ketill.
                    if (name.StartsWith("MeadBase", StringComparison.Ordinal) || name == "BarleyWineBase")
                        products[name] = WorkKind.Kettle;
                }
                kettle = false;
            }
            if (prep && piece.name == "piece_oven" && piece.TryGetComponent(out CookingStation stove))
            {
                foreach (var conversion in stove.m_conversion)
                    if (conversion.m_from && conversion.m_to && conversion.m_from.name != "BreadDough")
                        products[conversion.m_from.name] = WorkKind.Prep;
                prep = false;
            }
            if (!kettle && !prep) break;
        }
    }

    private static (string Name, int Count)[] Ingredients(Recipe recipe)
    {
        var inputs = new List<(string Name, int Count)>(recipe.m_resources.Length);
        foreach (var req in recipe.m_resources)
        {
            if (req == null) return null;
            if (req.m_upgraderResource || req.m_amount == 0) continue;
            if (!req.m_resItem || req.m_amount < 0) return null;
            string name = req.m_resItem.name;
            int i = 0;
            while (i < inputs.Count && inputs[i].Name != name) i++;
            if (i == inputs.Count) inputs.Add((name, req.m_amount));
            else inputs[i] = (name, checked(inputs[i].Count + req.m_amount));
        }
        return inputs.ToArray();
    }

    private static void AddFish(Recipe recipe)
    {
        foreach (var req in recipe.m_resources)
        {
            if (req == null || !req.m_resItem || req.m_upgraderResource || req.m_amount != 1) continue;
            var fish = req.m_resItem;
            var input = new[] { (fish.name, 1) };
            for (int q = 1; q <= fish.m_itemData.m_shared.m_maxQuality; q++)
            {
                // Recipe.GetAmount calls Player.m_localPlayer. Mirror its arithmetic
                // using this exact fish, including the flat per-species bonus.
                int amount = recipe.m_amount + (int)Math.Ceiling((q - 1) * recipe.m_amount *
                    recipe.m_qualityResultAmountMultiplier) + req.m_extraAmountOnlyOneIngredient;
                if (amount <= 0) continue;
                string id = fish.name + "@" + q.ToString(CultureInfo.InvariantCulture);
                Vanilla.Add(new Definition(WorkKind.Fish, id, recipe.m_item.name, amount, input, q));
            }
        }
    }

    internal static void Reset()
    {
        bound = null;
        choices.Clear();
        index.Clear();
    }

    private static void Bind()
    {
        var db = ObjectDB.instance;
        if (ReferenceEquals(bound, db)) return;
        Reset();
        // Do not commit a negative cache while ObjectDB.UpdateRegisters is still pending.
        if (!db || db.m_items.Count == 0 || !db.GetItemPrefab("Hammer") &&
            !db.GetItemPrefab("BarleyFlour") && !db.GetItemPrefab("FishRaw")) return;
        foreach (var source in Vanilla)
        {
            var product = Resolve(source.Product);
            if (!product) continue;
            var inputs = new (ItemDrop Item, int Count)[source.Inputs.Length];
            int i = 0;
            foreach (var (name, count) in source.Inputs)
            {
                var item = Resolve(name);
                if (!item) break;
                inputs[i++] = (item, count);
            }
            if (i != inputs.Length || index.ContainsKey((source.Kind, source.Id))) continue;
            var recipe = new WorkRecipe(source.Id, product, source.Amount, inputs, source.Quality);
            index.Add((source.Kind, source.Id), recipe);
            if (!choices.TryGetValue(source.Kind, out var list))
                choices.Add(source.Kind, list = new List<WorkRecipe>());
            list.Add(recipe);
        }
        bound = db;

        ItemDrop Resolve(string name)
        {
            var prefab = db.GetItemPrefab(name);
            return prefab ? prefab.GetComponent<ItemDrop>() : null;
        }
    }

    internal static IReadOnlyList<WorkRecipe> For(WorkKind kind)
    {
        Bind();
        return choices.TryGetValue(kind, out var list) ? list : Array.Empty<WorkRecipe>();
    }

    internal static WorkRecipe Find(WorkKind kind, string id)
    {
        Bind();
        return id != null && index.TryGetValue((kind, id), out var recipe) ? recipe : null;
    }

    internal static bool Known(Player player, WorkRecipe recipe)
    {
        if (!player || recipe == null) return false;
        foreach (var (item, _) in recipe.Inputs)
            if (!item || !player.IsKnownMaterial(item.m_itemData.m_shared.m_name)) return false;
        return true;
    }
}
