using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class RigKit
{
	internal static readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();

	internal static void Release()
	{
		foreach (UnityEngine.Object item in Owned)
		{
			if (item != null)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
		Owned.Clear();
	}

	internal static void Restore(Transform[] bones, Vector3[] local, float[] lengths, ref Vector3[] last, ref Vector3[] anim, bool[] top = null, float motion = 1f)
	{
		if (bones == null || local == null || lengths == null || lengths.Length != local.Length)
		{
			return;
		}
		if (last == null || last.Length != local.Length)
		{
			last = (Vector3[])local.Clone();
		}
		if (anim == null || anim.Length != local.Length)
		{
			anim = new Vector3[local.Length];
			for (int i = 0; i < local.Length; i++)
			{
				anim[i] = local[i] / Mathf.Max(0.01f, lengths[i]);
			}
		}
		for (int j = 0; j < bones.Length && j < local.Length; j++)
		{
			if (!(bones[j] == null))
			{
				Vector3 localPosition = bones[j].localPosition;
				if ((localPosition - last[j]).sqrMagnitude > 1E-10f)
				{
					anim[j] = localPosition;
				}
				Vector3 vector = anim[j] - local[j] / Mathf.Max(0.01f, lengths[j]);
				if (top != null && j < top.Length && top[j])
				{
					vector *= motion;
				}
				Vector3 vector2 = local[j] + vector;
				bones[j].localPosition = vector2;
				last[j] = vector2;
			}
		}
	}

	internal static DonorRig Apply(GameObject root, string model, Material material, List<UnityEngine.Object> owner)
	{
		SkinData skinData = SkinData.Load(model);
		if (skinData == null || material == null)
		{
			return null;
		}
		Animator componentInChildren = root.GetComponentInChildren<Animator>(includeInactive: true);
		if (componentInChildren == null)
		{
			Host.Log.LogWarning("IT dung rig: " + root.name + " has no Animator.");
			return null;
		}
		try
		{
			LevelEffects[] componentsInChildren = root.GetComponentsInChildren<LevelEffects>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
			}
			LODGroup[] componentsInChildren2 = root.GetComponentsInChildren<LODGroup>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
			}
			Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
			Transform[] componentsInChildren3 = root.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren3)
			{
				if (!dictionary.ContainsKey(transform.name))
				{
					dictionary[transform.name] = transform;
				}
			}
			int num = skinData.Names.Length;
			Transform[] array = new Transform[num];
			for (int j = 0; j < num; j++)
			{
				if (!dictionary.TryGetValue(skinData.Names[j], out array[j]))
				{
					throw new InvalidOperationException("bone " + skinData.Names[j] + " is missing on " + root.name);
				}
			}
			Vector3[] array2 = new Vector3[num];
			float[] array3 = new float[num];
			for (int k = 0; k < num; k++)
			{
				if (skinData.Posture)
				{
					array[k].localRotation = skinData.Sculpt[k];
					if (!skinData.Top[k] && array[k].parent != null)
					{
						array[k].localPosition = skinData.Offset[k] / Mathf.Max(0.0001f, array[k].parent.lossyScale.x);
					}
					array3[k] = 1f;
				}
				else
				{
					if (!skinData.Top[k])
					{
						array[k].localPosition *= skinData.Factor[k];
					}
					array3[k] = (skinData.Top[k] ? 1f : skinData.Factor[k]);
				}
				array2[k] = array[k].localPosition;
			}
			Transform transform2 = componentInChildren.transform;
			int num2 = Array.IndexOf(skinData.Top, value: true);
			Transform transform3 = root.transform;
			Vector3 vector = transform3.InverseTransformPoint(array[num2].position);
			Vector3 vector2 = (skinData.Posture ? skinData.Joint[num2] : skinData.Rest[num2]) - vector;
			transform2.position += transform3.TransformVector(vector2);
			float num3 = 0f;
			string text = "";
			for (int l = 0; l < num; l++)
			{
				float magnitude = (transform3.InverseTransformPoint(array[l].position) - (skinData.Posture ? skinData.Joint[l] : skinData.Rest[l])).magnitude;
				if (magnitude > num3)
				{
					num3 = magnitude;
					text = skinData.Names[l];
				}
			}
			if (num3 > 0.05f)
			{
				Host.Log.LogWarning("IT dung rig " + model + ": a bone is " + num3.ToString("0.00") + " m from where it should be (" + text + ").");
			}
			Matrix4x4[] array4 = new Matrix4x4[num];
			Matrix4x4 localToWorldMatrix = transform3.localToWorldMatrix;
			for (int m = 0; m < num; m++)
			{
				Vector3 vector3 = transform3.InverseTransformPoint(array[m].position);
				array4[m] = (skinData.Posture ? (array[m].worldToLocalMatrix * localToWorldMatrix) : (array[m].worldToLocalMatrix * localToWorldMatrix * Matrix4x4.Translate(vector3) * skinData.Rot[m] * Matrix4x4.Translate(-skinData.Joint[m])));
			}
			Mesh mesh = new Mesh
			{
				name = "IT dung skin " + model
			};
			mesh.vertices = skinData.Pos;
			mesh.normals = skinData.Nrm;
			mesh.uv = skinData.Uv;
			mesh.triangles = skinData.Tris;
			mesh.boneWeights = skinData.Weights;
			mesh.bindposes = array4;
			mesh.RecalculateBounds();
			owner?.Add(mesh);
			GameObject gameObject = new GameObject(Host.Id("TD_SkinBody"));
			gameObject.transform.SetParent(transform3, worldPositionStays: false);
			SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer.sharedMesh = mesh;
			skinnedMeshRenderer.bones = array;
			skinnedMeshRenderer.rootBone = array[num2];
			skinnedMeshRenderer.sharedMaterial = material;
			skinnedMeshRenderer.updateWhenOffscreen = true;
			skinnedMeshRenderer.quality = SkinQuality.Bone4;
			skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.On;
			skinnedMeshRenderer.receiveShadows = true;
			ParticleSystem[] componentsInChildren4 = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem obj in componentsInChildren4)
			{
				ParticleSystemRenderer component = obj.GetComponent<ParticleSystemRenderer>();
				UnityEngine.Object.DestroyImmediate(obj);
				if (component != null)
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
			}
			Renderer[] componentsInChildren5 = root.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren5)
			{
				if (renderer != skinnedMeshRenderer && (renderer is SkinnedMeshRenderer || renderer is MeshRenderer))
				{
					renderer.enabled = false;
				}
			}
			componentInChildren.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			DonorRig donorRig = root.AddComponent<DonorRig>();
			donorRig.Bones = array;
			donorRig.LocalPos = array2;
			donorRig.Lengths = array3;
			donorRig.Node = transform2;
			donorRig.NodePos = transform2.localPosition;
			donorRig.Skin = skinnedMeshRenderer;
			donorRig.Animator = componentInChildren;
			donorRig.Model = model;
			donorRig.Stand = skinData.Stand;
			donorRig.Posture = skinData.Posture;
			donorRig.Sculpt = (skinData.Posture ? skinData.Sculpt : null);
			donorRig.TopBone = (bool[])skinData.Top.Clone();
			List<int> list = new List<int>();
			for (int n = 0; n < num; n++)
			{
				if (skinData.Names[n].EndsWith("Foot", StringComparison.Ordinal) || skinData.Names[n].EndsWith("ToeBase", StringComparison.Ordinal) || skinData.Names[n].StartsWith("Foot", StringComparison.Ordinal))
				{
					list.Add(n);
				}
			}
			donorRig.FootBones = list.ToArray();
			donorRig.FootRest = new float[list.Count];
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				donorRig.FootRest[num4] = (skinData.Posture ? skinData.Joint[list[num4]] : skinData.Rest[list[num4]]).y;
			}
			Host.Log.LogInfo("IT dung rig: " + model + " is on the skeleton of " + root.name + " (" + num + " bones, " + skinData.Pos.Length + " vertices, stands " + skinData.Stand.ToString("0.00") + " m).");
			return donorRig;
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung rig " + model + " failed (the creature keeps the old body): " + ex);
			return null;
		}
	}
}
