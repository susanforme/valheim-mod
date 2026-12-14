using System.Collections.Generic;
using System.Linq;
using System.Text;
using Jotunn;

namespace PlanBuild.Blueprints;

internal class BlueprintDictionary : Dictionary<string, Blueprint>
{
	public static BlueprintDictionary FromZPackage(ZPackage zpkg)
	{
		Logger.LogDebug("Deserializing blueprint list from ZPackage");
		BlueprintDictionary blueprintDictionary = new BlueprintDictionary();
		int num = zpkg.ReadInt();
		while (num > 0)
		{
			Blueprint blueprint = Blueprint.FromZPackage(zpkg.ReadPackage());
			blueprintDictionary.Add(blueprint.ID, blueprint);
			num--;
			Logger.LogDebug(blueprint.ID);
		}
		return blueprintDictionary;
	}

	public ZPackage ToZPackage(int request)
	{
		Logger.LogDebug("Serializing blueprint list to ZPackage");
		ZPackage zPackage = AllInOne.NetworkProtocol.CreatePacket();
		zPackage.Write(request);
		zPackage.Write(base.Count);
		using Enumerator enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			KeyValuePair<string, Blueprint> current = enumerator.Current;
			Logger.LogDebug(current.Key ?? "");
			zPackage.Write(current.Value.ToZPackage());
		}
		return zPackage;
	}

	public override string ToString()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(Loc.T("blueprint.count", base.Count));
		foreach (KeyValuePair<string, Blueprint> item in this.OrderBy((KeyValuePair<string, Blueprint> x) => x.Key))
		{
			stringBuilder.AppendLine(item.Value.ToString());
		}
		return stringBuilder.ToString();
	}
}
