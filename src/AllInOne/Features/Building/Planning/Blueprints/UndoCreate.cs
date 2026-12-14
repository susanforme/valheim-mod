using System.Collections.Generic;
using Jotunn.Utils;

namespace PlanBuild.Blueprints;

internal class UndoCreate : UndoActions.UndoCreate
{
	public UndoCreate(IEnumerable<ZDO> data)
		: base(data)
	{
	}

	public override void Undo()
	{
		ZDO[] data = Data;
		foreach (ZDO zDO in data)
		{
			Selection.Instance.Remove(zDO.m_uid);
		}
		base.Undo();
	}
}
