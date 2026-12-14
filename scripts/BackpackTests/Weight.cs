public partial class ItemDrop
{
	public partial class ItemData
	{
		public bool Locked;
		public Inventory Contents;
		public int Loads;
		public Definition Definition;
		public ItemData Data() { Loads++; return this; }
		public T GetOrCreate<T>() where T : AdventureBackpacks.Components.BackpackComponent, new() => new T { Inventory = Contents };
	}
}

public class Definition
{
	public Definition WeightMultiplier => this;
	public float Value => .25f;
}

namespace AdventureBackpacks.Assets
{
	public static class Catalog
	{
		public static bool TryGetBackpackItem(this ItemDrop.ItemData item, out Definition definition)
		{
			definition = item.Definition;
			return definition != null;
		}
	}
}
namespace AdventureBackpacks.Components
{
	public class BackpackComponent
	{
		public Inventory Inventory;
		public Inventory GetInventory() => Inventory;
	}
}
namespace Vapok.Common.Managers { }
