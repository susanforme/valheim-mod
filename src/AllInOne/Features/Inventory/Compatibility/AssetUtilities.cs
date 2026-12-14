using UnityEngine;

namespace AllInOne.InventoryFeatures.Compatibility;

public static class Utilities
{
	public static AssetBundle LoadAssetBundle(string assetBundleFileName, string folderName)
	{
		return AllInOne.CommunityPatch.PackAssets.BackpackBundle(assetBundleFileName, folderName);
	}
}
