using System;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

[DefaultExecutionOrder(10000)]
internal sealed class MoltenArticulation : MonoBehaviour
{
	private SkinnedMeshRenderer body;

	private Transform[] joints;

	private Transform[] wearerBones;

	private Matrix4x4[] bodyBind;

	private Vector3[] pivots;

	private bool ready;

	internal static void Attach(SkinnedMeshRenderer wearer, GameObject armor)
	{
		if (wearer == null || armor == null)
		{
			return;
		}
		SkinnedMeshRenderer[] componentsInChildren = armor.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		if (componentsInChildren.Length != 0)
		{
			if (componentsInChildren.Any((SkinnedMeshRenderer s) => s.sharedMesh == null || s.sharedMesh.bindposes.Length != 55))
			{
				throw new InvalidOperationException("Molten articulated armor requires its verified 55-joint mesh.");
			}
			(armor.GetComponent<MoltenArticulation>() ?? armor.AddComponent<MoltenArticulation>()).Initialize(wearer, componentsInChildren);
		}
	}

	private void Initialize(SkinnedMeshRenderer wearer, SkinnedMeshRenderer[] skins)
	{
		SkinnedMeshRenderer[] array;
		if (ready && body == wearer)
		{
			wearerBones = wearer.bones;
			bodyBind = wearer.sharedMesh.bindposes;
			Transform[] bones = wearerBones.Concat(joints).ToArray();
			array = skins;
			foreach (SkinnedMeshRenderer obj in array)
			{
				obj.rootBone = wearer.rootBone;
				obj.bones = bones;
				obj.quality = wearer.quality;
			}
			LateUpdate();
			return;
		}
		if (wearer.bones.Length != 53 || wearer.sharedMesh == null || wearer.sharedMesh.bindposes.Length != 53)
		{
			throw new InvalidOperationException("Molten wearer skeleton differs from the validated 53-bone player.");
		}
		body = wearer;
		wearerBones = wearer.bones;
		bodyBind = wearer.sharedMesh.bindposes;
		GameObject gameObject = new GameObject("TDG_MW_ArmorJoints");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		joints = new Transform[2];
		pivots = new Vector3[2];
		for (int j = 0; j < 2; j++)
		{
			joints[j] = new GameObject(MoltenArticulationMath.Names[j]).transform;
			joints[j].SetParent(gameObject.transform, worldPositionStays: false);
			pivots[j] = skins[0].sharedMesh.bindposes[53 + j].inverse.MultiplyPoint3x4(Vector3.zero);
		}
		Transform[] bones2 = wearer.bones.Concat(joints).ToArray();
		array = skins;
		foreach (SkinnedMeshRenderer obj2 in array)
		{
			obj2.rootBone = wearer.rootBone;
			obj2.bones = bones2;
			obj2.quality = wearer.quality;
		}
		ready = true;
		LateUpdate();
	}

	private void LateUpdate()
	{
		if (ready && !(body == null))
		{
			Transform[] array = wearerBones;
			Matrix4x4 worldToLocalMatrix = body.transform.worldToLocalMatrix;
			for (int i = 0; i < joints.Length; i++)
			{
				int num = MoltenArticulationMath.From[i];
				int num2 = MoltenArticulationMath.To[i];
				Matrix4x4 matrix4x = worldToLocalMatrix * array[num].localToWorldMatrix * bodyBind[num];
				Matrix4x4 to = worldToLocalMatrix * array[num2].localToWorldMatrix * bodyBind[num2];
				Matrix4x4 matrix4x2 = MoltenArticulationMath.JointFrame(i, matrix4x, to, pivots[i], Vector3.zero);
				joints[i].SetPositionAndRotation(body.transform.TransformPoint(matrix4x2.GetColumn(3)), body.transform.rotation * matrix4x2.rotation);
				Vector3 lossyScale = body.transform.lossyScale;
				Vector3 lossyScale2 = joints[i].parent.lossyScale;
				joints[i].localScale = new Vector3(lossyScale.x / lossyScale2.x, lossyScale.y / lossyScale2.y, lossyScale.z / lossyScale2.z);
			}
		}
	}
}
