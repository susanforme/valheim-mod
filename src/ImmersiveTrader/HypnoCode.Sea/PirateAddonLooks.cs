using System;
using System.Reflection;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class PirateAddonLooks : MonoBehaviour
{
	private static bool resolved;

	private static MethodInfo parse;

	private static MethodInfo build;

	private static MethodInfo remove;

	private object handle;

	private float born;

	private static void Resolve()
	{
		if (resolved)
		{
			return;
		}
		resolved = true;
		try
		{
			Assembly assembly = null;
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly2 in assemblies)
			{
				if (assembly2.GetName().Name == "ImmersiveTrader")
				{
					assembly = assembly2;
					break;
				}
			}
			if (assembly == null)
			{
				SeaLog.Limited("sea.addons.it", "pirate addons: Immersive Trader is not loaded: the ships have no addons.");
				return;
			}
			Type type = assembly.GetType("ImmersiveTrader.ShipUpgrades");
			Type type2 = assembly.GetType("ImmersiveTrader.ShipLooks");
			Type type3 = ((type2 != null) ? type2.GetNestedType("Handle", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null);
			parse = ((type != null) ? type.GetMethod("Parse", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(string) }, null) : null);
			if (type2 != null)
			{
				MethodInfo[] methods = type2.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (MethodInfo methodInfo in methods)
				{
					if (methodInfo.Name == "Build" && methodInfo.IsStatic && methodInfo.GetParameters().Length == 2)
					{
						build = methodInfo;
						break;
					}
				}
			}
			remove = ((type3 != null) ? type3.GetMethod("Remove", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null);
			if (parse == null || build == null)
			{
				SeaLog.Limited("sea.addons.api", "pirate addons: this Immersive Trader has no ship upgrade looks (Parse/Build not found): the ships have no addons.");
			}
		}
		catch (Exception ex)
		{
			parse = (build = (remove = null));
			SeaLog.Limited("sea.addons.resolve", "pirate addons: " + ex.Message);
		}
	}

	private void Start()
	{
		born = Time.time;
		InvokeRepeating("Try", 0.8f, 1f);
	}

	private void Try()
	{
		try
		{
			ZNetView component = GetComponent<ZNetView>();
			if (component == null || !component.IsValid())
			{
				return;
			}
			string text = component.GetZDO().GetString(PirateAddons.Key);
			if (text.Length == 0)
			{
				if (Time.time - born > 8f)
				{
					CancelInvoke("Try");
				}
				return;
			}
			Resolve();
			Ship component2 = GetComponent<Ship>();
			if (parse == null || build == null || component2 == null)
			{
				CancelInvoke("Try");
				return;
			}
			object obj = parse.Invoke(null, new object[1] { text });
			handle = build.Invoke(null, new object[2] { component2, obj });
			CancelInvoke("Try");
			int num = -1;
			try
			{
				FieldInfo fieldInfo = ((handle != null) ? handle.GetType().GetField("Root", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null);
				GameObject gameObject = ((fieldInfo != null) ? (fieldInfo.GetValue(handle) as GameObject) : null);
				if (gameObject != null)
				{
					num = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true).Length;
				}
			}
			catch (Exception)
			{
			}
			SeaLog.Info("pirate addons: " + Utils.GetPrefabName(base.gameObject) + " carries " + text + " (looks only, " + num + " parts built).");
		}
		catch (Exception ex2)
		{
			CancelInvoke("Try");
			SeaLog.Limited("sea.addons.build", "pirate addons: " + ((ex2.InnerException != null) ? ex2.InnerException.Message : ex2.Message));
		}
	}

	private void OnDestroy()
	{
		try
		{
			if (handle != null && remove != null)
			{
				remove.Invoke(handle, null);
			}
		}
		catch (Exception)
		{
		}
	}
}
