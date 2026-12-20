namespace EpicLoot.Compendium;

public class MagicTableGroup : MagicTextGroup
{
	private readonly MagicTextTable _table;

	public MagicTextTable Table => _table;

	public MagicTableGroup(MagicTextTable table)
		: base(table)
	{
		_table = table;
	}

	public override void Filter(string query)
	{
		_table.Filter(query.ToLowerInvariant());
	}
}
