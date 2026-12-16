using System.Collections.Generic;

namespace HypnoCode.ItemKit;

internal sealed class MaterialDef
{
	public string Template = "source";

	public string Pick;

	public string Color;

	public string Normal;

	public string Filter = "bilinear";

	public Dictionary<string, float> Floats = new Dictionary<string, float>();

	public Dictionary<string, float[]> Colors = new Dictionary<string, float[]>();

	public List<string> Keywords = new List<string>();
}
