// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.Flora;

public static class SeasonsCompatibility
{
	private static bool _isInitialized;

	private static bool _isReady;

	private const string GUID = "shudnal.Seasons";

	private static Assembly _assembly;

	private static FieldInfo _seasonState;

	private static MethodInfo _getSecondsToRespawnPickable;

	private static MethodInfo _getSecondsToGrowPlant;

	public static bool IsReady
	{
		get
		{
			if (!_isInitialized)
			{
				Initialize();
			}
			return _isReady && _seasonState.GetValue(null) != null;
		}
	}

	public static double GetSecondsToRespawnPickable(Pickable pickable)
	{
		return (double)_getSecondsToRespawnPickable.Invoke(_seasonState.GetValue(null), new object[1] { pickable });
	}

	public static double GetSecondsToGrowPlant(Plant plant)
	{
		return (double)_getSecondsToGrowPlant.Invoke(_seasonState.GetValue(null), new object[1] { plant });
	}

	private static void Initialize()
	{
		_isInitialized = true;
		if (Chainloader.PluginInfos.TryGetValue(GUID, out var value) && value.Instance)
		{
			_assembly = Assembly.GetAssembly(value.Instance.GetType());
			if (_assembly != null)
			{
				_seasonState = AccessTools.Field(_assembly.GetType("Seasons.Seasons"), "seasonState");
				if (_seasonState == null || !_seasonState.IsStatic) return;
				_getSecondsToRespawnPickable = AccessTools.Method(_seasonState.FieldType, "GetSecondsToRespawnPickable");
				_getSecondsToGrowPlant = AccessTools.Method(_seasonState.FieldType, "GetSecondsToGrowPlant");
			}
		}
		_isReady = _seasonState != null && _getSecondsToRespawnPickable != null && _getSecondsToGrowPlant != null;
	}
}
