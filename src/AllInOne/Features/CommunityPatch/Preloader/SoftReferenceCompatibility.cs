using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace AllInOne.Preloader;

// BepInEx applies this in memory before resolving older plugins' get_Name calls.
// A Harmony patch in Awake cannot add a missing metadata member.
public static class SoftReferenceCompatibility
{
	public static IEnumerable<string> TargetDLLs => new[] { "SoftReferenceableAssets.dll" };

	public static void Patch(AssemblyDefinition assembly)
	{
		ConsoleInput.DisableQuickEdit();
		var module = assembly.MainModule;
		var type = module.GetType("SoftReferenceableAssets.SoftReference`1");
		if (type == null || type.GenericParameters.Count != 1 ||
			type.Properties.Any(p => p.Name == "Name") || type.Methods.Any(m => m.Name == "get_Name")) return;
		var source = type.Properties.FirstOrDefault(p => p.Name == "name")?.GetMethod;
		if (source == null || !source.HasThis || source.HasParameters || source.ReturnType.MetadataType != MetadataType.String) return;

		var self = new GenericInstanceType(type);
		self.GenericArguments.Add(type.GenericParameters[0]);
		var target = new MethodReference(source.Name, source.ReturnType, self) { HasThis = true };
		var alias = new MethodDefinition("get_Name",
			MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig, source.ReturnType);
		var body = alias.Body.GetILProcessor();
		body.Emit(OpCodes.Ldarg_0);
		body.Emit(OpCodes.Call, target);
		body.Emit(OpCodes.Ret);
		type.Methods.Add(alias);
		type.Properties.Add(new PropertyDefinition("Name", PropertyAttributes.None, source.ReturnType) { GetMethod = alias });
	}
}
