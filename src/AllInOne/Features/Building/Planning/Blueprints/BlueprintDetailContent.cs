using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class BlueprintDetailContent
{
	public GameObject ContentHolder { get; set; }

	public string ID { get; set; }

	public string Name { get; set; }

	public string Category { get; set; }

	public string Creator { get; set; }

	public string Count { get; set; }

	public string SnapPoints { get; set; }

	public string TerrainMods { get; set; }

	public string Description { get; set; }

	public Text Text { get; set; }

	public Sprite Icon { get; set; }

	public Button Button { get; set; }

	public int AdditionalRotation { get; set; }
}
