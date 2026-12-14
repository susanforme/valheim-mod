// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
namespace AllInOne.Flora;

[System.Serializable]
#pragma warning disable CS0649 // Fields populated by Unity JSON
internal struct ExtraResource
{
	public string prefabName;

	public string resourceName;

	public int resourceCost;

	public bool groundOnly;

	public string pieceName;

	public string pieceDescription;

	internal readonly bool IsValid()
	{
		if (prefabName != null && !prefabName.StartsWith("PE_Fake") && resourceName != null)
		{
			return resourceCost > 0;
		}
		return false;
	}
}
