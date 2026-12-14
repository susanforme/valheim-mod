// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using UnityEngine;

namespace TeleportCreatures;

internal static class PortalTransitionState
{
	internal readonly struct DirectTeleportCapture(bool isValid, Vector3 sourcePosition, PortalContext context)
	{
		public bool IsValid { get; } = isValid;

		public Vector3 SourcePosition { get; } = sourcePosition;

		public PortalContext Context { get; } = context;
	}

	private const float SourceStateLifetimeSeconds = 30f;

	private const float MaximumSourceDistance = 10f;

	private static TeleportWorld? _sourcePortal;

	private static Vector3 _sourcePosition;

	private static float _sourceCapturedAt;

	private static bool _hasSource;

	private static bool _nativePortalTransition;
	private static bool _travel;

	internal static void BeginTravel(Player player)
	{
		Clear();
		_travel = player == Player.m_localPlayer;
	}

	private static bool _directTeleportInProgress;

	public static void ObservePortalEntry(TeleportWorld portal, Player player)
	{
		if (!(portal == null) && !(player == null) && !(player != Player.m_localPlayer))
		{
			_sourcePortal = portal;
			_sourcePosition = player.transform.position;
			_sourceCapturedAt = Time.time;
			_hasSource = true;
			_directTeleportInProgress = false;
		}
	}

	public static void BeginNativePortalTransition()
	{
		_nativePortalTransition = true;
	}

	public static void EndNativePortalTransition()
	{
		_nativePortalTransition = false;
		_directTeleportInProgress = false;
	}

	public static DirectTeleportCapture BeginDirectTeleport(Player player)
	{
		if (_travel)
		{
			_travel = false;
			_directTeleportInProgress = true;
			return new DirectTeleportCapture(true, player.transform.position, new PortalContext("AllInOne", ""));
		}
		if (_nativePortalTransition || _directTeleportInProgress || player == null || player != Player.m_localPlayer || !_hasSource || Time.time - _sourceCapturedAt > 30f || Vector3.Distance(player.transform.position, _sourcePosition) > 10f)
		{
			return default(DirectTeleportCapture);
		}
		if (!TryReadContext(_sourcePortal, out PortalContext context))
		{
			_sourcePortal = null;
			return default(DirectTeleportCapture);
		}
		_directTeleportInProgress = true;
		return new DirectTeleportCapture(isValid: true, _sourcePosition, context);
	}

	public static void EndDirectTeleport()
	{
		_directTeleportInProgress = false;
		ClearSource();
	}

	public static void Clear()
	{
		_nativePortalTransition = false;
		_directTeleportInProgress = false;
		ClearSource();
	}

	private static void ClearSource()
	{
		_sourcePortal = null;
		_sourcePosition = default(Vector3);
		_sourceCapturedAt = 0f;
		_hasSource = false;
		_travel = false;
	}

	private static bool TryReadContext(TeleportWorld? portal, out PortalContext context)
	{
		if (portal != null && PortalContextReader.TryRead(portal, out context))
		{
			return true;
		}
		TeleportWorld[] array = UnityEngine.Object.FindObjectsByType<TeleportWorld>(FindObjectsSortMode.None);
		foreach (TeleportWorld teleportWorld in array)
		{
			if (!(teleportWorld == null) && !(Vector3.Distance(teleportWorld.transform.position, _sourcePosition) > 10f) && PortalContextReader.TryRead(teleportWorld, out context))
			{
				return true;
			}
		}
		context = null;
		return false;
	}
}
