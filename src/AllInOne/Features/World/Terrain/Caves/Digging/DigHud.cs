using System.Text;
using BepInEx.Configuration;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Terrain.Caves.Digging;

internal static partial class DigHud
{
	private const float FadeSpeed = 8f;

	private const float ScrollRepeatDelay = 0.05f;

	private const float StatusY = 208f;

	private const float StatusWidth = 900f;

	private const float StatusHeight = 58f;

	private const float BarWidth = 360f;

	private const float BarHeight = 122f;

	private const float BlockGap = 14f;

	private const float BarY = 280f;

	private static DigProjector? _projector;

	private static bool _projectorFailed;

	private static string _projectorSource = Loc.T("cave.preview.unknown");

	private static CanvasGroup? _bar;

	private static CanvasGroup? _status;

	private static Image? _shapeSphere;

	private static Image? _shapeCube;

	private static Image? _modeGradual;

	private static Image? _modeBlast;

	private static Image? _radiusFill;

	private static Image? _radiusBlocked;

	private static TMP_Text? _shapeSphereText;

	private static TMP_Text? _shapeCubeText;

	private static TMP_Text? _modeGradualText;

	private static TMP_Text? _modeBlastText;

	private static TMP_Text? _radiusText;

	private static TMP_Text? _radiusLabel;

	private static TMP_Text? _hintText;

	private static TMP_Text? _statusText;

	private static TMP_Text? _statusHint;

	private static float _pendingScroll;

	private static float _lastScrollStep;

	private static float _barFill = -1f;

	private static float _barBlocked = -1f;

	private static float _radiusCap = float.PositiveInfinity;

	private static float _lastLockedMessage;

	private static float _lastToolCapMessage;

	private static Vector3 _aimPoint;

	private static Vector3 _aimNormal = Vector3.up;

	private static float _statusShownAt = -99f;

	private static bool _wasActive;

	private static string _lastStatus = "";

	private static readonly Color ChipOn = new Color(0.85f, 0.72f, 0.42f, 0.95f);

	private static readonly Color ChipOff = new Color(0.12f, 0.12f, 0.12f, 0.7f);

	private static readonly Color TextOn = new Color(0.1f, 0.09f, 0.07f, 1f);

	private static readonly Color TextOff = new Color(0.82f, 0.8f, 0.75f, 1f);

	private static readonly Color Dim = new Color(0.7f, 0.68f, 0.63f, 0.9f);

	private static readonly Color FillCapped = new Color(0.86f, 0.55f, 0.25f, 1f);

	private static readonly Color Blocked = new Color(0.85f, 0.29f, 0.24f, 0.55f);

	private static readonly Color TrackGroove = new Color(0.04f, 0.04f, 0.04f, 0.9f);

	private static readonly Color TrackFrame = new Color(0.62f, 0.58f, 0.5f, 0.85f);

	private static DigProfile Shown => ToolLimits.Clamp(DigSettings.Current, _radiusCap);

	private static bool ToolCapped
	{
		get
		{
			if (_radiusCap < DigSettings.MaxRadius)
			{
				return Shown.Radius >= _radiusCap - 0.001f;
			}
			return false;
		}
	}

	public static bool WantsScroll { get; private set; }

	public static void ConsumeScroll(float delta)
	{
		_pendingScroll += delta;
	}

	public static void Reset()
	{
		DigSettings.Flush();
		if (_projector != null)
		{
			Object.Destroy(_projector.gameObject);
		}
		if (_bar != null)
		{
			Object.Destroy(_bar.gameObject);
		}
		if (_status != null)
		{
			Object.Destroy(_status.gameObject);
		}
		_projector = null;
		_bar = null;
		_status = null;
		_projectorFailed = false;
		_wasActive = false;
		_barFill = -1f;
		_barBlocked = -1f;
		WantsScroll = false;
		_pendingScroll = 0f;
	}

	public static void Update(Player player)
	{
		if (DigSettings.EquippedDigTool(player) != null && !InputBlocked() && Down(CaveSettings.DigPreviewToggleKey.Value))
		{
			bool flag = !CaveSettings.DigPreview.IsOn();
			CaveSettings.DigPreview.Value = flag.ToToggle();
			player.Message(MessageHud.MessageType.Center, flag ? "$hearthbelow_preview_on" : "$hearthbelow_preview_off");
		}
		ItemDrop.ItemData itemData = ((CaveSettings.DiggingEnabled && CaveSettings.DigPreview.IsOn()) ? DigSettings.EquippedDigTool(player) : null);
		_radiusCap = ToolLimits.Radius(itemData);
		bool active = itemData != null && !player.IsDead() && !player.InPlaceMode() && !InputBlocked() &&
			!(CaveSettings.DigPreviewHideRunning.IsOn() && player.IsRunning());
		bool editing = active && Held(CaveSettings.DigControlsModifier.Value);
		WantsScroll = editing && DigSettings.CustomizationAllowed;
		if (active && !_wasActive) _statusShownAt = Time.time;
		_wasActive = active;
		if (!active)
		{
			_pendingScroll = 0f;
			DigSettings.Flush();
			ShowProjector(show: false);
			Fade(_bar, visible: false);
			Fade(_status, visible: false);
			return;
		}
		if (editing)
		{
			HandleInput();
		}
		else
		{
			_pendingScroll = 0f;
			DigSettings.Flush();
		}
		UpdateProjector(player, itemData, editing);
		EnsureUi();
		RefreshStatus(itemData, editing);
		float value = CaveSettings.DigReadoutTimeout.Value;
		bool visible = editing || value <= 0f || Time.time - _statusShownAt < value;
		Fade(_bar, editing);
		Fade(_status, visible);
		if (editing)
		{
			RefreshBar();
		}
	}

	private static bool InputBlocked()
	{
		if (Menu.IsVisible() || TextInput.IsVisible() || Minimap.IsOpen() || InventoryGui.IsVisible())
		{
			return true;
		}
		if (Chat.instance != null)
		{
			return Chat.instance.HasFocus();
		}
		return false;
	}
}
