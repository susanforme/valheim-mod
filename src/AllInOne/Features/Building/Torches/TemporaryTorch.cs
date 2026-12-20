using System.Collections.Generic;
using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AllInOne;

internal static class TemporaryTorch
{
	internal const string Name = "aio_temporary_torch";
	internal static readonly int Hash = Name.GetStableHashCode();
	internal static Piece Recipe { get; private set; }
	private static ConfigEntry<int> minutes;
	internal static int Minutes => Settings.Ready && !ServerSync.ConfigSync.ProcessingServerUpdate ? minutes.Value : 0;
	private static int shown = -1, language = -1;

	internal static void Initialize()
	{
		minutes = Settings.Bind("19. Building", "TemporaryTorchMinutes", 10, Loc.T("building.torch.minutes"),
			Loc.T("building.torch.help"), new AcceptableValueRange<int>(0, 60));
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	private static void Register()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		var custom = new CustomPiece(Name, "piece_groundtorch_wood", new PieceConfig
		{
			Name = "$aio_temporary_torch", Category = "Misc", PieceTable = "Hammer",
			Usage = new[] { PieceUsages.Misc, PieceUsages.Lighting },
			Requirements = new[]
			{
				new RequirementConfig { Item = "Wood", Amount = 1, Recover = false },
				new RequirementConfig { Item = "Resin", Amount = 1, Recover = false }
			}
		});
		var prefab = custom.PiecePrefab;
		if (!prefab || !custom.Piece || !prefab.TryGetComponent(out Fireplace fire) ||
			!prefab.TryGetComponent(out ZNetView view) || !fire.m_enabledObject)
		{
			AllInOnePlugin.Log.LogError("Temporary torch registration failed. Incompatible standing wood torch prefab.");
			return;
		}
		view.m_persistent = view.m_distant = false;
		var piece = custom.Piece;
		piece.m_craftingStation = null;
		piece.m_groundOnly = true;
		piece.m_allowedInDungeons = piece.m_randomTarget = piece.m_primaryTarget = false;
		piece.m_comfort = 0;
		piece.m_canBeRemoved = true;
		if (prefab.TryGetComponent(out WearNTear wear)) Object.DestroyImmediate(wear);
		foreach (var area in prefab.GetComponentsInChildren<EffectArea>(true))
			if ((area.m_type & EffectArea.Type.PlayerBase) != 0) Object.DestroyImmediate(area.gameObject);

		// Keep the dry, fully lit variant. No Fireplace, fuel RPC, automatic
		// refilling, smoke checks, or structural updates on the clone.
		if (fire.m_enabledObjectHigh) fire.m_enabledObjectHigh.SetActive(true);
		if (fire.m_enabledObjectLow) fire.m_enabledObjectLow.SetActive(false);
		if (fire.m_fullObject) fire.m_fullObject.SetActive(true);
		if (fire.m_halfObject) fire.m_halfObject.SetActive(false);
		if (fire.m_emptyObject) fire.m_emptyObject.SetActive(false);
		foreach (var light in prefab.GetComponentsInChildren<Light>(true)) light.shadows = LightShadows.None;
		var visual = prefab.AddComponent<TorchView>();
		visual.Flame = fire.m_enabledObject;
		visual.Flame.SetActive(false);
		Object.DestroyImmediate(fire);
		if (!PieceManager.Instance.AddPiece(custom))
		{
			AllInOnePlugin.Log.LogError("Could not register temporary torch on the hammer.");
			return;
		}
		Recipe = piece;
		AllInOnePlugin.Log.LogInfo("Temporary torch registered on the hammer.");
		Refresh();
	}

	private static void Refresh()
	{
		int duration = Minutes;
		if (shown == duration && language == Loc.Revision || !Recipe) return;
		bool changed = Recipe.m_enabled != (duration > 0);
		shown = duration;
		language = Loc.Revision;
		Recipe.m_enabled = duration > 0;
		Recipe.m_description = Loc.T("building.torch.description", duration);
		if (changed) BuildingCatalog.TablesChanged();
	}

	internal static void Tick()
	{
		Refresh();
		if (!PeerSession.Current || !ZNetScene.instance || !Settings.Ready || !Recipe) return;
		TorchAuthority.Tick();
		if (!Settings.Dedicated) TorchView.Tick();
	}

	internal static void Reset()
	{
		shown = -1;
		TorchAuthority.Reset();
		TorchView.ResetViews();
	}

	internal static void Shutdown()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		Reset();
	}
}

internal sealed class TorchView : MonoBehaviour, Hoverable
{
	public GameObject Flame;
	private static readonly HashSet<TorchView> Views = new();
	private static float next;
	private ZNetView view;
	private long until;
	private int seconds = -1, language = -1;
	private string hover;

	private void Start()
	{
		if (Settings.Dedicated) return;
		view = GetComponent<ZNetView>();
		if (!view || !view.IsValid()) return; // hammer preview
		until = view.GetZDO().GetLong(SaveKeys.TorchUntil);
		if (until <= 0) return;
		Views.Add(this);
		next = 0;
	}

	private void OnDestroy() => Views.Remove(this);

	internal static void ResetViews()
	{
		Views.Clear();
		next = 0;
	}

	internal static void Tick()
	{
		if (Views.Count == 0 || Time.unscaledTime < next || !Player.m_localPlayer) return;
		next = Time.unscaledTime + .25f;
		var origin = Player.m_localPlayer.transform.position;
		long now = ZNet.instance.GetTime().Ticks;
		foreach (var torch in Views)
		{
			if (!torch || !torch.Flame) continue;
			bool lit = now < torch.until && (torch.transform.position - origin).sqrMagnitude <= 30f * 30f;
			if (torch.Flame.activeSelf != lit) torch.Flame.SetActive(lit);
		}
	}

	public string GetHoverName() => Loc.T("token.aio_temporary_torch");
	public float GetHoverOffset() => 0f;
	public string GetHoverText()
	{
		if (!view || !view.IsValid() || !ZNet.instance) return "";
		int left = TorchLifetime<ZDOID>.SecondsLeft(until, ZNet.instance.GetTime().Ticks);
		if (left != seconds || language != Loc.Revision)
		{
			seconds = left;
			language = Loc.Revision;
			string time = $"{left / 60:00}:{left % 60:00}";
			hover = GetHoverName() + "\n" + Loc.T("building.torch.remaining",
				left < 60 ? $"<color=orange>{time}</color>" : time);
		}
		return hover;
	}
}
