using System.Collections.Generic;

namespace HypnoCode.ItemKit;

internal sealed class ItemDef
{
	public string Id;

	public string Kind = "clone";

	public string Base;

	public string Requires;

	public string Name;

	public string Description;

	public string Icon;

	public string Set;

	public StatsDef Stats = new StatsDef();

	public EffectDef Equip;

	public ModelDef Model;

	public List<MaterialDef> Materials = new List<MaterialDef>();

	public RecipeDef Recipe;

	public List<string> Extras = new List<string>();
}
