namespace PlanBuild.Blueprints;

internal class BlueprintTab
{
	public BlueprintTabElements TabElements { get; set; } = new BlueprintTabElements();

	public BlueprintListDisplay ListDisplay { get; set; } = new BlueprintListDisplay();

	public BlueprintDetailDisplay DetailDisplay { get; set; } = new BlueprintDetailDisplay();
}
