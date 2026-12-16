using System;
using UnityEngine;
using Vapok.Common.Tools;

internal static class BoneChecks
{
	internal static void Run()
	{
		var spine = new Transform("Spine");
		var hips = new Transform("Hips", spine);
		var oldRoot = new Transform("OtherRig");
		var mesh = new Mesh();
		SkinnedMeshRenderer Equipped() => new(mesh, hips, spine) { rootBone = oldRoot };
		var original = new SkinnedMeshRenderer(mesh, new Transform("Spine"), new Transform("Hips"));
		var rigid = Equipped();
		var mismatched = Equipped();
		var previous = mismatched.bones;
		var invalid = new SkinnedMeshRenderer[]
		{
			new(mesh), new(mesh, hips), new(mesh, hips, spine, spine),
			new(mesh, spine, null), new(mesh, spine, new Transform("Missing")), new(new Mesh(), spine, hips)
		};
		foreach (var bad in invalid)
		{
			var first = new Transform("attach_skin") { Renderers = [bad, original] };
			var second = new Transform("attach_skin") { Renderers = [original] };
			var prefab = new Transform("Armor", first, second);
			var good = Equipped();
			var instance = new GameObject("attach_skin(Clone)") { Renderers = [mismatched, good] };
			var accessory = new GameObject("attach_Hips(Clone)") { Renderers = [rigid] };
			BoneReorder.ReorderSkins(prefab, [accessory, null, instance], hips);
			if (mismatched.bones != previous || mismatched.rootBone != oldRoot || rigid.rootBone != oldRoot)
				throw new Exception("Incompatible equipment or rigid attachment was rebound.");
			if (good.bones[0] != spine || good.bones[1] != hips || good.rootBone != hips)
				throw new Exception("Valid mesh following an incompatible rig was not rebound.");
			instance.Renderers = [mismatched];
			BoneReorder.ReorderSkins(prefab, [instance], hips);
			if (mismatched.bones != previous) throw new Exception("Mismatched renderer count changed the rig.");
		}
		Console.WriteLine("Equipment bones: partial rigs, missing attachments, renderer mismatch and valid reorder passed.");
	}
}

namespace UnityEngine
{
	internal class Object
	{
		public static implicit operator bool(Object value) => value != null;
	}
	internal class Mesh : Object { }
	internal class GameObject(string label) : Object
	{
		public string name = label;
		public SkinnedMeshRenderer[] Renderers = [];
		public T[] GetComponentsInChildren<T>(bool includeInactive) => (T[])(object)Renderers;
	}
	internal class Transform(string name, params Transform[] children) : GameObject(name)
	{
		public int childCount => children.Length;
		public Transform GetChild(int i) => children[i];
	}
	internal class SkinnedMeshRenderer(Mesh mesh, params Transform[] rig) : Object
	{
		public Mesh sharedMesh = mesh;
		public Transform[] bones = rig;
		public Transform rootBone;
	}
}
