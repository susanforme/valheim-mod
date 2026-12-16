using System.Collections.Generic;
using UnityEngine;

namespace Vapok.Common.Tools;

internal static partial class BoneReorder
{
	internal static void ReorderSkins(Transform prefab, List<GameObject> instances, Transform root)
	{
		int next = 0;
		for (int i = 0; i < prefab.childCount; i++)
		{
			var child = prefab.GetChild(i);
			if (child.name != "attach_skin") continue;

			// AttachArmor also returns rigid attachments, and omits missing joints.
			while (next < instances.Count && (!instances[next] ||
				instances[next].name is not ("attach_skin" or "attach_skin(Clone)"))) next++;
			if (next >= instances.Count) return;
			var source = child.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			var target = instances[next++].GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			if (source.Length != target.Length) continue;
			for (int j = 0; j < source.Length; j++)
				SetBones(source[j], target[j], root);
		}
	}

	private static void SetBones(SkinnedMeshRenderer source, SkinnedMeshRenderer target, Transform root)
	{
		if (!source || !target || !source.sharedMesh || source.sharedMesh != target.sharedMesh) return;
		// Vanilla copies the wearer's entire skeleton onto each instance.
		// Leave custom rigs intact unless this is a complete reorder.
		var bones = source.bones;
		if (bones.Length == 0 || bones.Length != target.bones.Length) return;
		var mapped = new Transform[bones.Length];
		for (int i = 0; i < bones.Length; i++)
		{
			if (!bones[i]) return;
			mapped[i] = FindInChildren(root, bones[i].name);
			if (!mapped[i]) return;
		}
		target.bones = mapped;
		target.rootBone = root;
	}

	private static Transform FindInChildren(Transform transform, string name)
	{
		if (transform.name == name)
		{
			return transform;
		}
		for (int i = 0; i < transform.childCount; i++)
		{
			Transform transform2 = FindInChildren(transform.GetChild(i), name);
			if (transform2 != null)
			{
				return transform2;
			}
		}
		return null;
	}
}
