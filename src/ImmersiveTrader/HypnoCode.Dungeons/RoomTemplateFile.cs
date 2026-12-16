using System.Collections.Generic;

namespace HypnoCode.Dungeons;

internal sealed class RoomTemplateFile
{
	internal string Name;

	internal string Path;

	internal readonly List<TemplateObject> Objects = new List<TemplateObject>();
}
