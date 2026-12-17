// Synthetic ObjectDB and prefab references only. The recipe discovery and yield logic
// in this test comes directly from the production source.
namespace HarmonyLib
{
    sealed class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(Type type, string method) {} }
    sealed class HarmonyPrefix : Attribute {}
    sealed class HarmonyPriority : Attribute { public HarmonyPriority(int priority) {} }
    static class Priority { public const int First = 800; }
}

class Asset
{
    public static implicit operator bool(Asset asset) => asset != null;
}
class Prefab(string id, object component) : Asset
{
    public string name => id;
    public T GetComponent<T>() where T : class => component as T;
    public bool TryGetComponent<T>(out T result) where T : class => (result = GetComponent<T>()) != null;
}
class ItemDrop(string id) : Asset
{
    public string name => id;
    public ItemDrop m_itemData => this;
    public ItemDrop m_shared => this;
    public string m_name => "$" + id;
    public int m_maxQuality = 1;
    public PieceTable m_buildPieces;
}
class PieceTable : Asset { public List<Prefab> m_pieces = new(); }
class Processor : Asset { public List<(ItemDrop m_from, ItemDrop m_to)> m_conversion = new(); }
class CookingStation : Processor {}
class Fermenter : Processor {}
class ObjectDB : Asset
{
    public static ObjectDB instance;
    public List<Recipe> m_recipes = new();
    public List<Prefab> m_items = new();
    public bool Ready;
    public Prefab GetItemPrefab(string name) => Ready ? m_items.Find(item => item.name == name) : null;
    public ItemDrop Add(string id)
    {
        var item = new ItemDrop(id);
        m_items.Add(new Prefab(id, item));
        return item;
    }
}
class Requirement(ItemDrop item, int count, int bonus = 0)
{
    public ItemDrop m_resItem = item;
    public int m_amount = count, m_extraAmountOnlyOneIngredient = bonus;
    public bool m_upgraderResource;
}
class Recipe(string id, ItemDrop product, int amount, params Requirement[] inputs) : Asset
{
    public string name = id;
    public ItemDrop m_item = product;
    public int m_amount = amount;
    public bool m_enabled = true, m_noCraftOnlyUpgrade, m_requireOnlyOneIngredient;
    public Requirement[] m_resources = inputs;
    public float m_qualityResultAmountMultiplier = 1;
}
class Player : Asset
{
    public HashSet<string> Known = new();
    public bool IsKnownMaterial(string name) => Known.Contains(name);
}
