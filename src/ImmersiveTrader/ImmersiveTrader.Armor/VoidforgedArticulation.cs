using System;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

[DefaultExecutionOrder(10000)]
internal sealed class VoidforgedArticulation : MonoBehaviour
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
				throw new InvalidOperationException("Voidforged articulated armor requires its verified 55-joint mesh.");
			}
			(armor.GetComponent<VoidforgedArticulation>() ?? armor.AddComponent<VoidforgedArticulation>()).Initialize(wearer, componentsInChildren);
		}
	}

	private void Initialize(SkinnedMeshRenderer wearer, SkinnedMeshRenderer[] skins)
	{
		if (!ready || !(body == wearer))
		{
			if (wearer.bones.Length != 53 || wearer.sharedMesh == null || wearer.sharedMesh.bindposes.Length != 53)
			{
				throw new InvalidOperationException("Voidforged wearer skeleton differs from the validated 53-bone player.");
			}
			body = wearer;
			wearerBones = wearer.bones;
			bodyBind = wearer.sharedMesh.bindposes;
			GameObject gameObject = new GameObject("TDG_VW_ArmorJoints");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			joints = new Transform[2];
			pivots = new Vector3[2];
			for (int i = 0; i < 2; i++)
			{
				joints[i] = new GameObject(VoidforgedArticulationMath.Names[i]).transform;
				joints[i].SetParent(gameObject.transform, worldPositionStays: false);
				pivots[i] = skins[0].sharedMesh.bindposes[53 + i].inverse.MultiplyPoint3x4(Vector3.zero);
			}
			Transform[] bones = wearer.bones.Concat(joints).ToArray();
			foreach (SkinnedMeshRenderer obj in skins)
			{
				obj.rootBone = wearer.rootBone;
				obj.bones = bones;
				obj.quality = wearer.quality;
			}
			ready = true;
			LateUpdate();
		}
	}

	private void LateUpdate()
	{
		if (ready && !(body == null))
		{
			Transform[] array = wearerBones;
			Matrix4x4 worldToLocalMatrix = body.transform.worldToLocalMatrix;
			for (int i = 0; i < joints.Length; i++)
			{
				int num = VoidforgedArticulationMath.From[i];
				int num2 = VoidforgedArticulationMath.To[i];
				Matrix4x4 matrix4x = worldToLocalMatrix * array[num].localToWorldMatrix * bodyBind[num];
				Matrix4x4 to = worldToLocalMatrix * array[num2].localToWorldMatrix * bodyBind[num2];
				Matrix4x4 matrix4x2 = VoidforgedArticulationMath.JointFrame(i, matrix4x, to, pivots[i], Vector3.zero);
				joints[i].SetPositionAndRotation(body.transform.TransformPoint(matrix4x2.GetColumn(3)), body.transform.rotation * matrix4x2.rotation);
				Vector3 lossyScale = body.transform.lossyScale;
				Vector3 lossyScale2 = joints[i].parent.lossyScale;
				joints[i].localScale = new Vector3(lossyScale.x / lossyScale2.x, lossyScale.y / lossyScale2.y, lossyScale.z / lossyScale2.z);
			}
		}
	}
}
