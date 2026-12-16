using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class PieceShaders
{
	private sealed class MaterialRegistration
	{
		public string OriginalDummyShaderName;

		public MaterialSnapshot OriginalSnapshot;
	}

	private sealed class MaterialSnapshot
	{
		public string MaterialName;

		public string ShaderName;

		public int RenderQueue;

		public bool HadCustomRenderQueue;

		public MaterialGlobalIlluminationFlags GlobalIlluminationFlags;

		public bool DoubleSidedGI;

		public string[] DiagnosticOriginalKeywords;

		public readonly Dictionary<string, PropertySnapshot> Properties = new Dictionary<string, PropertySnapshot>(StringComparer.Ordinal);
	}

	private sealed class PropertySnapshot
	{
		public string Name;

		public ShaderPropertyType Type;

		public Texture TextureValue;

		public Vector2 TextureScale;

		public Vector2 TextureOffset;

		public float FloatValue;

		public Color ColorValue;

		public Vector4 VectorValue;
	}

	private sealed class ShaderEvidence
	{
		public Shader Shader;

		public int MaterialReferenceCount;

		public int LiveRendererReferenceCount;

		public bool ReturnedByShaderFind;

		public bool IsSupported;

		public int PassCount;

		public int PropertyCount;

		public bool HasRuntimeEvidence
		{
			get
			{
				if (MaterialReferenceCount <= 0)
				{
					return LiveRendererReferenceCount > 0;
				}
				return true;
			}
		}

		public long Score
		{
			get
			{
				long num = 0L;
				num += (long)LiveRendererReferenceCount * 1000000000L;
				num += (long)MaterialReferenceCount * 1000000L;
				num += (long)PropertyCount * 100L;
				num += (long)PassCount * 10L;
				if (ReturnedByShaderFind)
				{
					num++;
				}
				return num;
			}
		}
	}

	private sealed class ShaderEvidenceSnapshot
	{
		public readonly Dictionary<string, Dictionary<Shader, ShaderEvidence>> ByName = new Dictionary<string, Dictionary<Shader, ShaderEvidence>>(StringComparer.Ordinal);

		public ShaderEvidence GetOrCreate(string shaderName, Shader shader)
		{
			if (shader == null || string.IsNullOrEmpty(shaderName))
			{
				return null;
			}
			if (!ByName.TryGetValue(shaderName, out var value))
			{
				value = new Dictionary<Shader, ShaderEvidence>(ShaderReferenceComparer.Instance);
				ByName.Add(shaderName, value);
			}
			if (!value.TryGetValue(shader, out var value2))
			{
				value2 = new ShaderEvidence
				{
					Shader = shader,
					IsSupported = SafeGetIsSupported(shader),
					PassCount = SafeGetPassCount(shader),
					PropertyCount = SafeGetPropertyCount(shader)
				};
				value.Add(shader, value2);
			}
			return value2;
		}
	}

	private sealed class MaterialReferenceComparer : IEqualityComparer<Material>
	{
		public static readonly MaterialReferenceComparer Instance = new MaterialReferenceComparer();

		public bool Equals(Material x, Material y)
		{
			return x == y;
		}

		public int GetHashCode(Material obj)
		{
			if (obj == null)
			{
				return 0;
			}
			return RuntimeHelpers.GetHashCode(obj);
		}
	}

	private sealed class ShaderReferenceComparer : IEqualityComparer<Shader>
	{
		public static readonly ShaderReferenceComparer Instance = new ShaderReferenceComparer();

		public bool Equals(Shader x, Shader y)
		{
			return x == y;
		}

		public int GetHashCode(Shader obj)
		{
			if (obj == null)
			{
				return 0;
			}
			return RuntimeHelpers.GetHashCode(obj);
		}
	}

	internal static readonly List<GameObject> prefabsToReplaceShader = new List<GameObject>();

	internal static readonly List<Material> materialsInPrefabs = new List<Material>();

	internal static readonly List<Shader> shaders = new List<Shader>();

	internal static bool debug = false;

	internal static bool debugShaderDifferences = false;

	internal static bool debugTargetOnlyProperties = false;

	internal static bool debugShaderCollisions = false;

	internal static int maxDifferenceLogsPerShaderPair = 20;

	internal static float fallbackCutoff = 0.5f;

	private const float MeaningfulFloatEpsilon = 0.0001f;

	private static readonly Dictionary<string, Shader> ShaderCache = new Dictionary<string, Shader>(StringComparer.Ordinal);

	private static readonly Dictionary<string, Shader> TrustedShaderOverrides = new Dictionary<string, Shader>(StringComparer.Ordinal);

	private static readonly Dictionary<string, List<ShaderEvidence>> LastShaderEvidence = new Dictionary<string, List<ShaderEvidence>>(StringComparer.Ordinal);

	private static readonly HashSet<Material> RegisteredMaterials = new HashSet<Material>(MaterialReferenceComparer.Instance);

	private static readonly Dictionary<Material, MaterialRegistration> MaterialRegistrations = new Dictionary<Material, MaterialRegistration>(MaterialReferenceComparer.Instance);

	private static readonly HashSet<Material> SuccessfullyProcessedMaterials = new HashSet<Material>(MaterialReferenceComparer.Instance);

	private static readonly HashSet<string> AnalysedShaderPairs = new HashSet<string>(StringComparer.Ordinal);

	private static ShaderEvidenceSnapshot CurrentEvidenceSnapshot;

	private static readonly HashSet<string> StrictCutoutShaderNames = new HashSet<string>(StringComparer.Ordinal) { "Custom/Grass", "Custom/Vegetation" };

	private static readonly HashSet<string> ProtectedCutoutStateProperties = new HashSet<string>(StringComparer.Ordinal) { "_Mode", "_Surface", "_Blend", "_SrcBlend", "_DstBlend", "_ZWrite", "_AlphaClip", "_AlphaClipThreshold" };

	internal static void Replace(GameObject gameObject)
	{
		if (!IsDedicatedServer() && !(gameObject == null))
		{
			if (!prefabsToReplaceShader.Contains(gameObject))
			{
				prefabsToReplaceShader.Add(gameObject);
			}
			CollectMaterialsFromPrefab(gameObject);
		}
	}

	internal static void GetMaterialsInPrefab(GameObject gameObject)
	{
		CollectMaterialsFromPrefab(gameObject);
	}

	internal static void ForceEnableGpuInstancing(GameObject gameObject)
	{
		CollectMaterialsFromPrefab(gameObject);
	}

	internal static void LoadShadersFromBundles()
	{
		RefreshShaderCache();
	}

	internal static void getMeShaders()
	{
		LoadShadersFromBundles();
	}

	internal static void RefreshShaderCache()
	{
		ShaderCache.Clear();
		shaders.Clear();
		LastShaderEvidence.Clear();
		foreach (KeyValuePair<string, Shader> trustedShaderOverride in TrustedShaderOverrides)
		{
			if (!(trustedShaderOverride.Value == null))
			{
				ShaderCache[trustedShaderOverride.Key] = trustedShaderOverride.Value;
				AddPublicShaderReference(trustedShaderOverride.Value);
			}
		}
		HashSet<string> hashSet = CollectRegisteredTargetShaderNames();
		CurrentEvidenceSnapshot = BuildEvidenceSnapshot(hashSet);
		foreach (string item in hashSet)
		{
			if (!TrustedShaderOverrides.ContainsKey(item))
			{
				Shader shader = ResolveShaderByEvidence(item, CurrentEvidenceSnapshot, forceDiagnosticLog: false);
				if (!(shader == null))
				{
					ShaderCache[item] = shader;
					AddPublicShaderReference(shader);
				}
			}
		}
		if (debug)
		{
			Debug.Log("[BalrondShaderReplacement] Shader cache rebuilt. targets=" + hashSet.Count + ", resolved=" + ShaderCache.Count + ", trustedOverrides=" + TrustedShaderOverrides.Count);
		}
	}

	internal static void RegisterTrustedShader(Shader shader)
	{
		if (!(shader == null) && !string.IsNullOrWhiteSpace(shader.name))
		{
			RegisterTrustedShader(shader.name, shader);
		}
	}

	internal static void RegisterTrustedShader(string shaderName, Shader shader)
	{
		if (!(shader == null) && !string.IsNullOrWhiteSpace(shaderName))
		{
			string text = shaderName.Trim();
			TrustedShaderOverrides[text] = shader;
			ShaderCache[text] = shader;
			AddPublicShaderReference(shader);
			if (debug)
			{
				Debug.Log("[BalrondShaderReplacement] Explicit trusted shader '" + text + "', instanceID=" + SafeGetInstanceId(shader) + ", passes=" + SafeGetPassCount(shader) + ", properties=" + SafeGetPropertyCount(shader));
			}
		}
	}

	internal static void RemoveTrustedShader(string shaderName)
	{
		if (!string.IsNullOrWhiteSpace(shaderName))
		{
			string key = shaderName.Trim();
			TrustedShaderOverrides.Remove(key);
			ShaderCache.Remove(key);
		}
	}

	internal static Shader GetShaderByName(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string text = name.Trim();
		if (TrustedShaderOverrides.TryGetValue(text, out var value) && value != null)
		{
			return value;
		}
		if (ShaderCache.TryGetValue(text, out var value2) && value2 != null)
		{
			return value2;
		}
		ShaderEvidenceSnapshot snapshot = BuildEvidenceSnapshot(new HashSet<string>(StringComparer.Ordinal) { text });
		Shader shader = ResolveShaderByEvidence(text, snapshot, forceDiagnosticLog: false);
		if (shader != null)
		{
			ShaderCache[text] = shader;
			AddPublicShaderReference(shader);
		}
		return shader;
	}

	internal static Shader findShader(string name)
	{
		return GetShaderByName(name);
	}

	internal static void RunMaterialFix()
	{
		if (IsDedicatedServer())
		{
			return;
		}
		RefreshShaderCache();
		int count = materialsInPrefabs.Count;
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		for (int i = 0; i < count; i++)
		{
			Material material = materialsInPrefabs[i];
			if (material == null)
			{
				num5++;
				continue;
			}
			material.enableInstancing = true;
			Shader targetShader;
			string selectedTargetName;
			bool cutoutRepaired;
			if (!TryGetOrCreateMaterialRegistration(material, out var registration))
			{
				num4++;
			}
			else if (!TryResolveTargetShader(registration.OriginalDummyShaderName, out targetShader, out selectedTargetName))
			{
				SuccessfullyProcessedMaterials.Remove(material);
				num3++;
			}
			else if (material.shader == targetShader)
			{
				if (RepairStrictCutoutState(material, registration.OriginalSnapshot, targetShader))
				{
					num6++;
				}
				material.enableInstancing = true;
				SuccessfullyProcessedMaterials.Add(material);
				num2++;
			}
			else if (TryApplyTargetShader(material, registration, targetShader, selectedTargetName, out cutoutRepaired))
			{
				if (cutoutRepaired)
				{
					num6++;
				}
				SuccessfullyProcessedMaterials.Add(material);
				num++;
			}
			else
			{
				SuccessfullyProcessedMaterials.Remove(material);
				num3++;
			}
		}
		if (debug)
		{
			Debug.Log("[BalrondShaderReplacement] Material fix finished. registered=" + count + ", replaced=" + num + ", alreadyExact=" + num2 + ", cutoutRepairs=" + num6 + ", missingShader=" + num3 + ", unmanaged=" + num4 + ", invalid=" + num5);
		}
	}

	internal static void runMaterialFix()
	{
		RunMaterialFix();
	}

	internal static void ForceRefreshAndRunMaterialFix()
	{
		SuccessfullyProcessedMaterials.Clear();
		AnalysedShaderPairs.Clear();
		ShaderCache.Clear();
		CurrentEvidenceSnapshot = null;
		RunMaterialFix();
	}

	internal static void RepairAllRegisteredMaterials()
	{
		ForceRefreshAndRunMaterialFix();
	}

	internal static void ClearRegisteredMaterials()
	{
		prefabsToReplaceShader.Clear();
		materialsInPrefabs.Clear();
		RegisteredMaterials.Clear();
		MaterialRegistrations.Clear();
		SuccessfullyProcessedMaterials.Clear();
		ShaderCache.Clear();
		LastShaderEvidence.Clear();
		AnalysedShaderPairs.Clear();
		CurrentEvidenceSnapshot = null;
	}

	internal static void ResetProcessedMaterials()
	{
		SuccessfullyProcessedMaterials.Clear();
		AnalysedShaderPairs.Clear();
	}

	internal static void DiagnoseRegisteredShaderCollisions()
	{
		HashSet<string> hashSet = CollectRegisteredTargetShaderNames();
		ShaderEvidenceSnapshot snapshot = BuildEvidenceSnapshot(hashSet);
		foreach (string item in hashSet)
		{
			ResolveShaderByEvidence(item, snapshot, forceDiagnosticLog: true);
		}
	}

	private static void CollectMaterialsFromPrefab(GameObject gameObject)
	{
		if (gameObject == null)
		{
			return;
		}
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		if (componentsInChildren != null)
		{
			Renderer[] array = componentsInChildren;
			foreach (Renderer renderer in array)
			{
				if (renderer == null)
				{
					continue;
				}
				Material[] sharedMaterials = renderer.sharedMaterials;
				if (sharedMaterials != null)
				{
					for (int j = 0; j < sharedMaterials.Length; j++)
					{
						RegisterMaterial(sharedMaterials[j]);
					}
				}
			}
		}
		InstanceRenderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<InstanceRenderer>(includeInactive: true);
		if (componentsInChildren2 == null)
		{
			return;
		}
		InstanceRenderer[] array2 = componentsInChildren2;
		foreach (InstanceRenderer instanceRenderer in array2)
		{
			if (!(instanceRenderer == null))
			{
				RegisterMaterial(instanceRenderer.m_material);
			}
		}
	}

	private static void RegisterMaterial(Material material)
	{
		if (!(material == null))
		{
			material.enableInstancing = true;
			if (RegisteredMaterials.Add(material))
			{
				materialsInPrefabs.Add(material);
			}
			TryGetOrCreateMaterialRegistration(material, out var _);
		}
	}

	private static bool TryGetOrCreateMaterialRegistration(Material material, out MaterialRegistration registration)
	{
		registration = null;
		if (material == null)
		{
			return false;
		}
		if (MaterialRegistrations.TryGetValue(material, out registration) && registration != null && !string.IsNullOrEmpty(registration.OriginalDummyShaderName))
		{
			return true;
		}
		Shader shader = material.shader;
		if (shader == null || !IsDummyShader(shader.name))
		{
			return false;
		}
		registration = new MaterialRegistration
		{
			OriginalDummyShaderName = shader.name,
			OriginalSnapshot = CaptureMaterial(material)
		};
		MaterialRegistrations[material] = registration;
		if (debug)
		{
			float snapshotFloat = GetSnapshotFloat(registration.OriginalSnapshot, "_Cutoff", float.NaN);
			Debug.Log("[BalrondShaderReplacement] Registered material '" + material.name + "', dummy='" + shader.name + "', properties=" + registration.OriginalSnapshot.Properties.Count + ", cutoff=" + (float.IsNaN(snapshotFloat) ? "<missing>" : snapshotFloat.ToString("0.####")) + ", queue=" + registration.OriginalSnapshot.RenderQueue);
		}
		return true;
	}

	private static bool IsDummyShader(string shaderName)
	{
		if (!string.IsNullOrEmpty(shaderName))
		{
			return shaderName.StartsWith("Balrond/", StringComparison.Ordinal);
		}
		return false;
	}

	private static List<string> GetTargetShaderCandidates(string oldShaderName)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(oldShaderName))
		{
			return list;
		}
		string text = oldShaderName;
		if (text.StartsWith("Balrond/", StringComparison.Ordinal))
		{
			text = text.Substring("Balrond/".Length);
		}
		string text2 = RemovePrefix(text, "Particles/");
		if (ContainsOrdinalIgnoreCase(text, "Tess Bumped"))
		{
			AddCandidate(list, "Lux Lit Particles/ Tess Bumped");
			AddCandidate(list, "Lux Lit Particles/Tess Bumped");
			AddCandidate(list, "Lux Lit Particles/" + text2);
		}
		if (ContainsOrdinalIgnoreCase(text, "Bumped"))
		{
			AddCandidate(list, "Lux Lit Particles/ Bumped");
			AddCandidate(list, "Lux Lit Particles/Bumped");
			AddCandidate(list, "Lux Lit Particles/" + text2);
		}
		if (ContainsOrdinalIgnoreCase(text, "Standard Surface"))
		{
			AddCandidate(list, "Particles/Standard Surface");
			AddCandidate(list, "Particles/Standard Surface2");
			string text3 = text2;
			if (ContainsOrdinalIgnoreCase(text3, "Standard Surface2"))
			{
				text3 = ReplaceOrdinalIgnoreCase(text3, "Standard Surface2", "Standard Surface");
			}
			AddCandidate(list, "Particles/" + text3);
		}
		if (ContainsOrdinalIgnoreCase(text, "Standard Unlit"))
		{
			AddCandidate(list, "Particles/Standard Unlit2");
			AddCandidate(list, "Particles/Standard Unlit");
			string text4 = text2;
			if (!ContainsOrdinalIgnoreCase(text4, "Standard Unlit2"))
			{
				text4 = ReplaceOrdinalIgnoreCase(text4, "Standard Unlit", "Standard Unlit2");
			}
			AddCandidate(list, "Particles/" + text4);
		}
		AddCandidate(list, "Custom/" + text);
		return list;
	}

	private static void AddCandidate(List<string> candidates, string shaderName)
	{
		if (!string.IsNullOrWhiteSpace(shaderName))
		{
			string item = shaderName.Trim();
			if (!candidates.Contains(item))
			{
				candidates.Add(item);
			}
		}
	}

	private static bool TryResolveTargetShader(string oldShaderName, out Shader targetShader, out string selectedTargetName)
	{
		targetShader = null;
		selectedTargetName = null;
		List<string> targetShaderCandidates = GetTargetShaderCandidates(oldShaderName);
		for (int i = 0; i < targetShaderCandidates.Count; i++)
		{
			string text = targetShaderCandidates[i];
			Shader shaderByName = GetShaderByName(text);
			if (IsUsableTargetShader(shaderByName, text))
			{
				targetShader = shaderByName;
				selectedTargetName = text;
				return true;
			}
		}
		if (debug)
		{
			Debug.LogWarning("[BalrondShaderReplacement] No target shader for dummy '" + oldShaderName + "'. Checked: " + string.Join(", ", targetShaderCandidates));
		}
		return false;
	}

	private static bool IsUsableTargetShader(Shader shader, string expectedName)
	{
		if (shader == null)
		{
			return false;
		}
		if (!string.Equals(shader.name, expectedName, StringComparison.Ordinal))
		{
			return false;
		}
		if (!SafeGetIsSupported(shader))
		{
			if (debug)
			{
				Debug.LogWarning("[BalrondShaderReplacement] Rejected unsupported shader '" + expectedName + "', instanceID=" + SafeGetInstanceId(shader));
			}
			return false;
		}
		if (SafeGetPassCount(shader) <= 0)
		{
			if (debug)
			{
				Debug.LogWarning("[BalrondShaderReplacement] Rejected zero-pass shader '" + expectedName + "', instanceID=" + SafeGetInstanceId(shader));
			}
			return false;
		}
		return true;
	}

	private static HashSet<string> CollectRegisteredTargetShaderNames()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (KeyValuePair<Material, MaterialRegistration> materialRegistration in MaterialRegistrations)
		{
			MaterialRegistration value = materialRegistration.Value;
			if (value != null && !string.IsNullOrEmpty(value.OriginalDummyShaderName))
			{
				List<string> targetShaderCandidates = GetTargetShaderCandidates(value.OriginalDummyShaderName);
				for (int i = 0; i < targetShaderCandidates.Count; i++)
				{
					hashSet.Add(targetShaderCandidates[i]);
				}
			}
		}
		return hashSet;
	}

	private static ShaderEvidenceSnapshot BuildEvidenceSnapshot(HashSet<string> targetNames)
	{
		ShaderEvidenceSnapshot shaderEvidenceSnapshot = new ShaderEvidenceSnapshot();
		if (targetNames == null || targetNames.Count == 0)
		{
			return shaderEvidenceSnapshot;
		}
		Material[] array = Resources.FindObjectsOfTypeAll<Material>();
		if (array != null)
		{
			Material[] array2 = array;
			foreach (Material material in array2)
			{
				if (material == null || RegisteredMaterials.Contains(material) || material.shader == null)
				{
					continue;
				}
				Shader shader = material.shader;
				string name = shader.name;
				if (!string.IsNullOrEmpty(name) && targetNames.Contains(name))
				{
					ShaderEvidence orCreate = shaderEvidenceSnapshot.GetOrCreate(name, shader);
					if (orCreate != null)
					{
						orCreate.MaterialReferenceCount++;
					}
				}
			}
		}
		Renderer[] array3 = Resources.FindObjectsOfTypeAll<Renderer>();
		if (array3 != null)
		{
			Renderer[] array4 = array3;
			foreach (Renderer renderer in array4)
			{
				if (renderer == null || renderer.gameObject == null || !renderer.gameObject.scene.IsValid() || !renderer.gameObject.scene.isLoaded)
				{
					continue;
				}
				Material[] sharedMaterials = renderer.sharedMaterials;
				if (sharedMaterials == null)
				{
					continue;
				}
				Material[] array2 = sharedMaterials;
				foreach (Material material2 in array2)
				{
					if (material2 == null || RegisteredMaterials.Contains(material2) || material2.shader == null)
					{
						continue;
					}
					Shader shader2 = material2.shader;
					string name2 = shader2.name;
					if (!string.IsNullOrEmpty(name2) && targetNames.Contains(name2))
					{
						ShaderEvidence orCreate2 = shaderEvidenceSnapshot.GetOrCreate(name2, shader2);
						if (orCreate2 != null)
						{
							orCreate2.LiveRendererReferenceCount++;
						}
					}
				}
			}
		}
		Shader[] array5 = Resources.FindObjectsOfTypeAll<Shader>();
		if (array5 != null)
		{
			Shader[] array6 = array5;
			foreach (Shader shader3 in array6)
			{
				if (!(shader3 == null) && !string.IsNullOrEmpty(shader3.name) && targetNames.Contains(shader3.name))
				{
					shaderEvidenceSnapshot.GetOrCreate(shader3.name, shader3);
				}
			}
		}
		foreach (string targetName in targetNames)
		{
			Shader shader4 = null;
			try
			{
				shader4 = Shader.Find(targetName);
			}
			catch (Exception ex)
			{
				if (debug)
				{
					Debug.LogWarning("[BalrondShaderReplacement] Shader.Find failed for '" + targetName + "': " + ex.Message);
				}
			}
			if (!(shader4 == null) && string.Equals(shader4.name, targetName, StringComparison.Ordinal))
			{
				ShaderEvidence orCreate3 = shaderEvidenceSnapshot.GetOrCreate(targetName, shader4);
				if (orCreate3 != null)
				{
					orCreate3.ReturnedByShaderFind = true;
				}
			}
		}
		return shaderEvidenceSnapshot;
	}

	private static Shader ResolveShaderByEvidence(string shaderName, ShaderEvidenceSnapshot snapshot, bool forceDiagnosticLog)
	{
		if (string.IsNullOrWhiteSpace(shaderName))
		{
			return null;
		}
		string text = shaderName.Trim();
		if (TrustedShaderOverrides.TryGetValue(text, out var value) && value != null)
		{
			return value;
		}
		if (snapshot == null || !snapshot.ByName.TryGetValue(text, out var value2))
		{
			if (debug)
			{
				Debug.LogWarning("[BalrondShaderReplacement] No loaded shader candidates for '" + text + "'.");
			}
			return null;
		}
		bool flag = false;
		foreach (ShaderEvidence value3 in value2.Values)
		{
			if (value3 != null && !(value3.Shader == null) && value3.IsSupported && value3.PassCount > 0 && value3.HasRuntimeEvidence)
			{
				flag = true;
				break;
			}
		}
		ShaderEvidence shaderEvidence = null;
		foreach (ShaderEvidence value4 in value2.Values)
		{
			if (value4 != null && !(value4.Shader == null) && value4.IsSupported && value4.PassCount > 0 && (!flag || value4.HasRuntimeEvidence) && (shaderEvidence == null || value4.Score > shaderEvidence.Score))
			{
				shaderEvidence = value4;
			}
		}
		List<ShaderEvidence> list = new List<ShaderEvidence>(value2.Values);
		list.Sort((ShaderEvidence left, ShaderEvidence right) =>
		{
			if (left == right)
			{
				return 0;
			}
			return (left == null) ? 1 : (right?.Score.CompareTo(left.Score) ?? (-1));
		});
		LastShaderEvidence[text] = list;
		bool flag2 = list.Count > 1;
		if (forceDiagnosticLog || (debugShaderCollisions & flag2))
		{
			Debug.LogWarning("[BalrondShaderReplacement] Shader candidates for '" + text + "': count=" + list.Count + ", runtimeEvidenceMode=" + flag + ", selected=" + ((shaderEvidence != null) ? SafeGetInstanceId(shaderEvidence.Shader).ToString() : "<none>"));
			for (int num = 0; num < list.Count; num++)
			{
				ShaderEvidence shaderEvidence2 = list[num];
				if (shaderEvidence2 != null)
				{
					bool flag3 = shaderEvidence != null && shaderEvidence2.Shader == shaderEvidence.Shader;
					Debug.LogWarning("[BalrondShaderReplacement]   " + (flag3 ? "[SELECTED] " : string.Empty) + "instanceID=" + SafeGetInstanceId(shaderEvidence2.Shader) + ", supported=" + shaderEvidence2.IsSupported + ", passes=" + shaderEvidence2.PassCount + ", properties=" + shaderEvidence2.PropertyCount + ", externalMaterialRefs=" + shaderEvidence2.MaterialReferenceCount + ", externalLiveRendererRefs=" + shaderEvidence2.LiveRendererReferenceCount + ", Shader.Find=" + shaderEvidence2.ReturnedByShaderFind + ", score=" + shaderEvidence2.Score);
				}
			}
		}
		return shaderEvidence?.Shader;
	}

	private static bool TryApplyTargetShader(Material material, MaterialRegistration registration, Shader targetShader, string selectedTargetName, out bool cutoutRepaired)
	{
		cutoutRepaired = false;
		if (material == null || registration == null || targetShader == null)
		{
			return false;
		}
		Shader shader = material.shader;
		string text = ((shader != null) ? shader.name : "<null>");
		MaterialSnapshot materialSnapshot = registration.OriginalSnapshot ?? CaptureMaterial(material);
		if (debugShaderDifferences)
		{
			AnalyseShaderDifferences(material, materialSnapshot, targetShader, registration.OriginalDummyShaderName, selectedTargetName);
		}
		string text2 = (debug ? FormatKeywords(material.shaderKeywords) : string.Empty);
		try
		{
			material.shader = targetShader;
			bool flag = IsStrictCutoutTarget(targetShader);
			int num = RestoreCompatibleProperties(material, materialSnapshot, flag);
			if (flag)
			{
				material.renderQueue = -1;
			}
			else if (materialSnapshot != null && materialSnapshot.HadCustomRenderQueue)
			{
				material.renderQueue = materialSnapshot.RenderQueue;
			}
			if (materialSnapshot != null)
			{
				material.globalIlluminationFlags = materialSnapshot.GlobalIlluminationFlags;
				material.doubleSidedGI = materialSnapshot.DoubleSidedGI;
			}
			material.enableInstancing = true;
			cutoutRepaired = RepairStrictCutoutState(material, materialSnapshot, targetShader);
			if (debug)
			{
				float f = (material.HasProperty("_Cutoff") ? material.GetFloat("_Cutoff") : float.NaN);
				string text3 = FormatKeywords(material.shaderKeywords);
				Debug.Log("[BalrondShaderReplacement] Repaired material '" + material.name + "': '" + text + "' [" + SafeGetInstanceId(shader) + "] -> '" + targetShader.name + "' [" + SafeGetInstanceId(targetShader) + "], restoredProperties=" + num + ", queue=" + material.renderQueue + ", cutoff=" + (float.IsNaN(f) ? "<none>" : f.ToString("0.####")) + ", cutoffSafety=" + cutoutRepaired + ", keywordsBefore='" + text2 + "', keywordsAfter='" + text3 + "'");
			}
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError("[BalrondShaderReplacement] Failed replacing shader on material '" + material.name + "'. dummy='" + registration.OriginalDummyShaderName + "', current='" + text + "', target='" + targetShader.name + "'. " + ex);
			return false;
		}
	}

	private static bool IsStrictCutoutTarget(Shader shader)
	{
		if (shader != null)
		{
			return StrictCutoutShaderNames.Contains(shader.name);
		}
		return false;
	}

	private static bool RepairStrictCutoutState(Material material, MaterialSnapshot originalSnapshot, Shader targetShader)
	{
		if (material == null || targetShader == null || !IsStrictCutoutTarget(targetShader))
		{
			return false;
		}
		bool result = false;
		if (material.HasProperty("_Cutoff"))
		{
			float num = material.GetFloat("_Cutoff");
			float snapshotFloat = GetSnapshotFloat(originalSnapshot, "_Cutoff", float.NaN);
			float num2 = ((float.IsNaN(snapshotFloat) || !(snapshotFloat > 0.0001f)) ? Mathf.Clamp01(fallbackCutoff) : Mathf.Clamp01(snapshotFloat));
			if (num2 > 0.0001f && Mathf.Abs(num - num2) > 0.0001f)
			{
				material.SetFloat("_Cutoff", num2);
				result = true;
			}
		}
		if (material.renderQueue != -1)
		{
			material.renderQueue = -1;
			result = true;
		}
		return result;
	}

	private static MaterialSnapshot CaptureMaterial(Material material)
	{
		MaterialSnapshot materialSnapshot = new MaterialSnapshot();
		if (material == null)
		{
			return materialSnapshot;
		}
		Shader shader = material.shader;
		materialSnapshot.MaterialName = material.name;
		materialSnapshot.ShaderName = ((shader != null) ? shader.name : string.Empty);
		materialSnapshot.RenderQueue = material.renderQueue;
		materialSnapshot.HadCustomRenderQueue = shader != null && material.renderQueue != shader.renderQueue;
		materialSnapshot.GlobalIlluminationFlags = material.globalIlluminationFlags;
		materialSnapshot.DoubleSidedGI = material.doubleSidedGI;
		try
		{
			string[] shaderKeywords = material.shaderKeywords;
			materialSnapshot.DiagnosticOriginalKeywords = ((shaderKeywords != null) ? ((string[])shaderKeywords.Clone()) : new string[0]);
		}
		catch
		{
			materialSnapshot.DiagnosticOriginalKeywords = new string[0];
		}
		if (shader == null)
		{
			return materialSnapshot;
		}
		int num = SafeGetPropertyCount(shader);
		for (int i = 0; i < num; i++)
		{
			string propertyName;
			ShaderPropertyType propertyType;
			try
			{
				propertyName = shader.GetPropertyName(i);
				propertyType = shader.GetPropertyType(i);
			}
			catch (Exception ex)
			{
				if (debug)
				{
					Debug.LogWarning("[BalrondShaderReplacement] Could not read shader property metadata from '" + shader.name + "': " + ex.Message);
				}
				continue;
			}
			if (string.IsNullOrEmpty(propertyName) || !material.HasProperty(propertyName))
			{
				continue;
			}
			PropertySnapshot propertySnapshot = new PropertySnapshot
			{
				Name = propertyName,
				Type = propertyType
			};
			try
			{
				switch ((int)propertyType)
				{
				default:
					continue;
				case 4:
					propertySnapshot.TextureValue = material.GetTexture(propertyName);
					propertySnapshot.TextureScale = material.GetTextureScale(propertyName);
					propertySnapshot.TextureOffset = material.GetTextureOffset(propertyName);
					break;
				case 0:
					propertySnapshot.ColorValue = material.GetColor(propertyName);
					break;
				case 1:
					propertySnapshot.VectorValue = material.GetVector(propertyName);
					break;
				case 2:
				case 3:
					propertySnapshot.FloatValue = material.GetFloat(propertyName);
					break;
				}
				materialSnapshot.Properties[propertyName] = propertySnapshot;
			}
			catch (Exception ex2)
			{
				if (debug)
				{
					Debug.LogWarning("[BalrondShaderReplacement] Could not capture property '" + propertyName + "' from material '" + material.name + "': " + ex2.Message);
				}
			}
		}
		return materialSnapshot;
	}

	private static int RestoreCompatibleProperties(Material material, MaterialSnapshot snapshot, bool protectCutoutRenderState)
	{
		if (material == null || material.shader == null || snapshot == null)
		{
			return 0;
		}
		Dictionary<string, ShaderPropertyType> shaderPropertyTypes = GetShaderPropertyTypes(material.shader);
		int num = 0;
		foreach (KeyValuePair<string, PropertySnapshot> property in snapshot.Properties)
		{
			string key = property.Key;
			PropertySnapshot value = property.Value;
			if ((protectCutoutRenderState && ProtectedCutoutStateProperties.Contains(key)) || !shaderPropertyTypes.TryGetValue(key, out var value2) || !ArePropertyTypesCompatible(value.Type, value2) || !material.HasProperty(key))
			{
				continue;
			}
			try
			{
				switch ((int)value2)
				{
				default:
					continue;
				case 4:
					material.SetTexture(key, value.TextureValue);
					material.SetTextureScale(key, value.TextureScale);
					material.SetTextureOffset(key, value.TextureOffset);
					break;
				case 0:
					material.SetColor(key, value.ColorValue);
					break;
				case 1:
					material.SetVector(key, value.VectorValue);
					break;
				case 2:
				case 3:
					material.SetFloat(key, value.FloatValue);
					break;
				}
				num++;
			}
			catch (Exception ex)
			{
				if (debug)
				{
					Debug.LogWarning("[BalrondShaderReplacement] Could not restore property '" + key + "' on material '" + material.name + "': " + ex.Message);
				}
			}
		}
		return num;
	}

	private static Dictionary<string, ShaderPropertyType> GetShaderPropertyTypes(Shader shader)
	{
		Dictionary<string, ShaderPropertyType> dictionary = new Dictionary<string, ShaderPropertyType>(StringComparer.Ordinal);
		if (shader == null)
		{
			return dictionary;
		}
		int num = SafeGetPropertyCount(shader);
		for (int i = 0; i < num; i++)
		{
			try
			{
				string propertyName = shader.GetPropertyName(i);
				ShaderPropertyType propertyType = shader.GetPropertyType(i);
				if (!string.IsNullOrEmpty(propertyName))
				{
					dictionary[propertyName] = propertyType;
				}
			}
			catch
			{
			}
		}
		return dictionary;
	}

	private static bool ArePropertyTypesCompatible(ShaderPropertyType sourceType, ShaderPropertyType targetType)
	{
		if (sourceType == targetType)
		{
			return true;
		}
		bool num = sourceType == ShaderPropertyType.Float || sourceType == ShaderPropertyType.Range;
		bool flag = targetType == ShaderPropertyType.Float || targetType == ShaderPropertyType.Range;
		return num & flag;
	}

	private static float GetSnapshotFloat(MaterialSnapshot snapshot, string propertyName, float fallback)
	{
		if (snapshot == null || string.IsNullOrEmpty(propertyName) || !snapshot.Properties.TryGetValue(propertyName, out var value))
		{
			return fallback;
		}
		if (value.Type != ShaderPropertyType.Float && value.Type != ShaderPropertyType.Range)
		{
			return fallback;
		}
		return value.FloatValue;
	}

	private static void AnalyseShaderDifferences(Material material, MaterialSnapshot sourceSnapshot, Shader targetShader, string oldShaderName, string targetShaderName)
	{
		if (sourceSnapshot == null || targetShader == null)
		{
			return;
		}
		string text = oldShaderName + " -> " + targetShaderName;
		if (!AnalysedShaderPairs.Add(text))
		{
			return;
		}
		Dictionary<string, ShaderPropertyType> shaderPropertyTypes = GetShaderPropertyTypes(targetShader);
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int currentCount = 0;
		foreach (KeyValuePair<string, PropertySnapshot> property in sourceSnapshot.Properties)
		{
			string key = property.Key;
			PropertySnapshot value = property.Value;
			if (!shaderPropertyTypes.TryGetValue(key, out var value2))
			{
				if (IsMeaningfulValue(value))
				{
					num2++;
					if (CanLogAnotherDifference(ref currentCount))
					{
						Debug.LogWarning("[BalrondShaderReplacement] Target '" + targetShaderName + "' is missing source property '" + key + "' (" + value.Type.ToString() + ") from material '" + material.name + "', value=" + FormatPropertyValue(value));
					}
				}
			}
			else if (!ArePropertyTypesCompatible(value.Type, value2))
			{
				num3++;
				if (CanLogAnotherDifference(ref currentCount))
				{
					Debug.LogWarning("[BalrondShaderReplacement] Property type mismatch for '" + text + "', property='" + key + "', dummy=" + value.Type.ToString() + ", target=" + value2);
				}
			}
			else
			{
				num++;
			}
		}
		foreach (string key2 in shaderPropertyTypes.Keys)
		{
			if (!sourceSnapshot.Properties.ContainsKey(key2))
			{
				num4++;
				if (debugTargetOnlyProperties && CanLogAnotherDifference(ref currentCount))
				{
					Debug.Log("[BalrondShaderReplacement] Target-only property for '" + text + "': '" + key2 + "'.");
				}
			}
		}
		Debug.Log("[BalrondShaderReplacement] Shader analysis '" + text + "': dummyProperties=" + sourceSnapshot.Properties.Count + ", targetProperties=" + shaderPropertyTypes.Count + ", compatible=" + num + ", meaningfulMissing=" + num2 + ", typeMismatch=" + num3 + ", targetOnly=" + num4);
	}

	private static bool IsMeaningfulValue(PropertySnapshot property)
	{
		if (property == null)
		{
			return false;
		}
		switch ((int)property.Type)
		{
		case 4:
			return property.TextureValue != null;
		case 2:
		case 3:
			return Mathf.Abs(property.FloatValue) > 0.0001f;
		case 0:
			if (!(Mathf.Abs(property.ColorValue.r) > 0.0001f) && !(Mathf.Abs(property.ColorValue.g) > 0.0001f) && !(Mathf.Abs(property.ColorValue.b) > 0.0001f))
			{
				return Mathf.Abs(property.ColorValue.a) > 0.0001f;
			}
			return true;
		case 1:
			return property.VectorValue.sqrMagnitude > 9.999999E-09f;
		default:
			return false;
		}
	}

	private static string FormatPropertyValue(PropertySnapshot property)
	{
		if (property == null)
		{
			return "null";
		}
		switch ((int)property.Type)
		{
		case 4:
			if (!(property.TextureValue != null))
			{
				return "null";
			}
			return property.TextureValue.name;
		case 2:
		case 3:
			return property.FloatValue.ToString("0.####");
		case 0:
			return ((object)property.ColorValue).ToString();
		case 1:
			return ((object)property.VectorValue).ToString();
		default:
			return "unsupported";
		}
	}

	private static bool CanLogAnotherDifference(ref int currentCount)
	{
		if (maxDifferenceLogsPerShaderPair <= 0 || currentCount >= maxDifferenceLogsPerShaderPair)
		{
			return false;
		}
		currentCount++;
		return true;
	}

	private static void AddPublicShaderReference(Shader shader)
	{
		if (shader == null)
		{
			return;
		}
		for (int i = 0; i < shaders.Count; i++)
		{
			if (shaders[i] == shader)
			{
				return;
			}
		}
		shaders.Add(shader);
	}

	private static string FormatKeywords(string[] keywords)
	{
		if (keywords == null || keywords.Length == 0)
		{
			return string.Empty;
		}
		return string.Join(",", keywords);
	}

	private static int SafeGetPropertyCount(Shader shader)
	{
		if (shader == null)
		{
			return 0;
		}
		try
		{
			return shader.GetPropertyCount();
		}
		catch (Exception ex)
		{
			if (debug)
			{
				Debug.LogWarning("[BalrondShaderReplacement] GetPropertyCount failed for '" + shader.name + "': " + ex.Message);
			}
			return 0;
		}
	}

	private static int SafeGetPassCount(Shader shader)
	{
		if (shader == null)
		{
			return 0;
		}
		try
		{
			return shader.passCount;
		}
		catch (Exception ex)
		{
			if (debug)
			{
				Debug.LogWarning("[BalrondShaderReplacement] passCount failed for '" + shader.name + "': " + ex.Message);
			}
			return 0;
		}
	}

	private static bool SafeGetIsSupported(Shader shader)
	{
		if (shader == null)
		{
			return false;
		}
		try
		{
			return shader.isSupported;
		}
		catch (Exception ex)
		{
			if (debug)
			{
				Debug.LogWarning("[BalrondShaderReplacement] isSupported failed for '" + shader.name + "': " + ex.Message);
			}
			return false;
		}
	}

	private static int SafeGetInstanceId(UnityEngine.Object unityObject)
	{
		if (unityObject == null)
		{
			return 0;
		}
		try
		{
			return unityObject.GetInstanceID();
		}
		catch
		{
			return 0;
		}
	}

	private static bool IsDedicatedServer()
	{
		try
		{
			return ZNet.instance != null && ZNet.instance.IsDedicated();
		}
		catch
		{
			return false;
		}
	}

	private static string RemovePrefix(string value, string prefix)
	{
		if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(prefix))
		{
			return value;
		}
		if (!value.StartsWith(prefix, StringComparison.Ordinal))
		{
			return value;
		}
		return value.Substring(prefix.Length);
	}

	private static bool ContainsOrdinalIgnoreCase(string value, string fragment)
	{
		if (!string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(fragment))
		{
			return value.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}

	private static string ReplaceOrdinalIgnoreCase(string source, string oldValue, string newValue)
	{
		if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(oldValue))
		{
			return source;
		}
		int num = source.IndexOf(oldValue, StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return source;
		}
		return source.Substring(0, num) + newValue + source.Substring(num + oldValue.Length);
	}
}
