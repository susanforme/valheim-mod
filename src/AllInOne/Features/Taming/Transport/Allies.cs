// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using AllInOne;

namespace TeleportCreatures;

internal static class AllyTransport
{
	private sealed class PendingTransport
	{
		public IReadOnlyList<PendingCreature> Creatures { get; }

		public TransportTransitionKind TransitionKind { get; }

		public PortalContext? PortalContext { get; }

		public Vector3 PlayerSourcePosition { get; }

		public Vector3 RequestedDestination { get; }

		private readonly int metricsSession = PerformanceMetrics.Session;
		private readonly CreatureTransportMetrics? metrics;
		public CreatureTransportMetrics? Metrics => metricsSession == PerformanceMetrics.Session ? metrics : null;

		public double CaptureElapsedMilliseconds { get; }

		public PendingTransport(IReadOnlyList<PendingCreature> creatures, TransportTransitionKind transitionKind, PortalContext? portalContext, Vector3 playerSourcePosition, Vector3 requestedDestination, CreatureTransportMetrics? metrics, double captureElapsedMilliseconds)
		{
			Creatures = creatures;
			TransitionKind = transitionKind;
			PortalContext = portalContext;
			PlayerSourcePosition = playerSourcePosition;
			RequestedDestination = requestedDestination;
			this.metrics = metrics;
			CaptureElapsedMilliseconds = captureElapsedMilliseconds;
		}
	}

	internal sealed class PendingCreature
	{
		public ZDOID Id { get; }

		public string PrefabName { get; }

		public string CustomName { get; }

		public Vector3 SourcePosition { get; }

		public Character SourceInstance { get; }

		public float Radius { get; }

		public float Height { get; }

		public Tameable? Tameable { get; }

		public float OriginalUnsummonDistance { get; }

		public bool IsEnemy { get; }

		public CreatureClearanceCapsule? ClearanceCapsule { get; }

		public PendingCreature(ZDOID id, string prefabName, string customName, Vector3 sourcePosition, Character sourceInstance, float radius, float height, Tameable? tameable, float originalUnsummonDistance, bool isEnemy, CreatureClearanceCapsule? clearanceCapsule)
		{
			Id = id;
			PrefabName = prefabName;
			CustomName = customName;
			SourcePosition = sourcePosition;
			SourceInstance = sourceInstance;
			Radius = radius;
			Height = height;
			Tameable = tameable;
			OriginalUnsummonDistance = originalUnsummonDistance;
			IsEnemy = isEnemy;
			ClearanceCapsule = clearanceCapsule;
		}
	}

	internal readonly struct CreatureClearanceCapsule(CreatureClearanceShape shape, Vector3 endpointAFromRoot, Vector3 endpointBFromRoot)
	{
		public CreatureClearanceShape Shape { get; } = shape;

		public Vector3 EndpointAFromRoot { get; } = endpointAFromRoot;

		public Vector3 EndpointBFromRoot { get; } = endpointBFromRoot;
	}

	private const int PlacementAttemptsPerAnimal = 12;

	private const int PositionsPerRing = 7;

	private const float ForwardHalfAngleDegrees = 75f;

	private const float MaximumSlopeDegrees = 35f;

	private const float GroundClearance = 0.1f;

	private const float WaterClearance = 0.25f;

	private const float MaximumDungeonFloorHeightDifference = 3f;

	private const float SpacingMultiplier = 2.5f;

	private const int ClearanceBufferSize = 32;

	private const float SurfaceProbeMargin = 1f;

	private const int SurfaceHitBufferSize = 32;

	private static readonly RaycastHit[] SurfaceHitBuffer = new RaycastHit[32];

	private static readonly float[] SurfaceHeightBuffer = new float[32];

	private static readonly int CreatureClearanceLayerMask = CreaturePlacementPolicy.FilterClearanceLayerMask(-5, LayerMask.GetMask("Water", "viewblock"));

	private static readonly Dictionary<ZDOID, PendingTransport> PendingByPlayer = new Dictionary<ZDOID, PendingTransport>();

	private static readonly Collider[] ClearanceBuffer = new Collider[32];

	private static readonly TimedContextCache<CreaturePreviewCacheKey, CreaturePreviewCounts> PortalPreviewCache = new TimedContextCache<CreaturePreviewCacheKey, CreaturePreviewCounts>(0.25);

	private static CreaturePreviewCacheKey? _cachedPortalPreviewKey;

	private static readonly int CreatureCarryCarriedHash = "CreatureCarry_Carried".GetStableHashCode();

	private static readonly int CreatureCarryOwnerHash = "CreatureCarry_Owner".GetStableHashCode();

	private const float CarrierProximity = 5f;

	public static int CountEligibleAllies(Player player, PortalContext portalContext)
	{
		if (!TransportModule.IsEnabled || !player.IsOwner() || !portalContext.IsUsable)
		{
			return 0;
		}
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		if (!policy.ShouldScanAlliesFor(TransportTransitionKind.Portal, TransportModule.BasementsInstalled))
		{
			return 0;
		}
		float allySearchRadius = policy.GetAllySearchRadius();
		float allySearchHeightRadius = policy.GetAllySearchHeightRadius();
		float num = allySearchRadius * allySearchRadius;
		int num2 = 0;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && allCharacter.IsTamed() && !(allCharacter.m_nview == null) && allCharacter.m_nview.IsValid() && !MountTransport.IsHandledAsMount(allCharacter) && !IsCarriedByPlayer(allCharacter) && !IsClaimedByAnotherPlayer(allCharacter, player) && !(HorizontalDistanceSquared(allCharacter.transform.position, player.transform.position) > num) && !(Mathf.Abs(allCharacter.transform.position.y - player.transform.position.y) > allySearchHeightRadius))
			{
				Tameable component = allCharacter.GetComponent<Tameable>();
				bool isFollowingPlayer = allCharacter.GetComponent<MonsterAI>()?.GetFollowTarget() == player.gameObject;
				bool hasCustomName = component != null && !string.IsNullOrWhiteSpace(component.GetText());
				if (policy.IsAllowed(allCharacter.m_nview.GetPrefabName(), isTamed: true, isFollowingPlayer, hasCustomName, portalContext))
				{
					num2++;
				}
			}
		}
		return num2;
	}

	public static CreaturePreviewCounts GetPortalPreviewCounts(Player player, TeleportWorld portal, PortalContext portalContext)
	{
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		AllyTransportMessageMode allyTransportMessageMode = TransportModule.AllyTransportMessageMode;
		AllyTransportMessageMode enemyTransportMessageMode = TransportModule.EnemyTransportMessageMode;
		bool flag = allyTransportMessageMode != AllyTransportMessageMode.NoMessages && policy.ShouldScanAlliesFor(TransportTransitionKind.Portal, TransportModule.BasementsInstalled);
		bool flag2 = enemyTransportMessageMode != AllyTransportMessageMode.NoMessages && policy.ShouldScanEnemiesFor(TransportTransitionKind.Portal, TransportModule.BasementsInstalled);
		if (!TransportModule.IsEnabled || player == null || !player.IsOwner() || portal == null || !portalContext.IsUsable)
		{
			ClearPortalPreviewCache();
			return default(CreaturePreviewCounts);
		}
		if (!flag && !flag2)
		{
			ClearPortalPreviewCache();
			return default(CreaturePreviewCounts);
		}
		CreaturePreviewCacheKey creaturePreviewCacheKey = new CreaturePreviewCacheKey(player, ZNet.instance, portal, policy, portalContext.PrefabName, portalContext.Tag, flag, allyTransportMessageMode, policy.PlayerPreferences.Allies.Mode, flag2, enemyTransportMessageMode, policy.ServerPolicy.Enemies.Mode);
		double now = Time.time;
		if (PortalPreviewCache.TryGet(creaturePreviewCacheKey, now, out var value))
		{
			return value;
		}
		float allyRadiusSquared = policy.GetAllySearchRadius() * policy.GetAllySearchRadius();
		float allyHeightRadius = policy.GetAllySearchHeightRadius();
		float enemyRadiusSquared = policy.GetEnemySearchRadius() * policy.GetEnemySearchRadius();
		float enemyHeightRadius = policy.GetEnemySearchHeightRadius();
		Vector3 playerPosition = player.transform.position;
		CreaturePreviewCounts creaturePreviewCounts = CreaturePreviewCountCalculator.Count(Character.GetAllCharacters(), flag, flag2, (Character character) => IsEligibleAllyPreviewCandidate(character, player, playerPosition, policy, portalContext, allyRadiusSquared, allyHeightRadius), (Character character) => IsEligibleEnemyPreviewCandidate(character, player, playerPosition, policy, portalContext, enemyRadiusSquared, enemyHeightRadius));
		PortalPreviewCache.Store(creaturePreviewCacheKey, now, creaturePreviewCounts);
		_cachedPortalPreviewKey = creaturePreviewCacheKey;
		return creaturePreviewCounts;
	}

	public static void InvalidatePortalPreviewCounts(TeleportWorld? portal = null)
	{
		if (portal != null)
		{
			CreaturePreviewCacheKey? cachedPortalPreviewKey = _cachedPortalPreviewKey;
			if (cachedPortalPreviewKey.HasValue && !cachedPortalPreviewKey.GetValueOrDefault().IsForPortal(portal))
			{
				return;
			}
		}
		ClearPortalPreviewCache();
	}

	private static void ClearPortalPreviewCache()
	{
		PortalPreviewCache.Clear();
		_cachedPortalPreviewKey = null;
	}

	private static bool IsEligibleAllyPreviewCandidate(Character character, Player player, Vector3 playerPosition, EffectiveCreaturePolicy policy, PortalContext portalContext, float horizontalRadiusSquared, float verticalRadius)
	{
		if (character == null || !character.IsTamed() || character.m_nview == null || !character.m_nview.IsValid())
		{
			return false;
		}
		Vector3 position = character.transform.position;
		if (HorizontalDistanceSquared(position, playerPosition) > horizontalRadiusSquared || Mathf.Abs(position.y - playerPosition.y) > verticalRadius)
		{
			return false;
		}
		if (MountTransport.IsHandledAsMount(character) || IsCarriedByPlayer(character) || IsClaimedByAnotherPlayer(character, player)) return false;
		Tameable component = character.GetComponent<Tameable>();
		bool isFollowingPlayer = character.GetComponent<MonsterAI>()?.GetFollowTarget() == player.gameObject;
		bool hasCustomName = component != null && !string.IsNullOrWhiteSpace(component.GetText());
		return policy.IsAllowed(character.m_nview.GetPrefabName(), isTamed: true, isFollowingPlayer, hasCustomName, portalContext);
	}

	private static bool IsEligibleEnemyPreviewCandidate(Character character, Player player, Vector3 playerPosition, EffectiveCreaturePolicy policy, PortalContext portalContext, float horizontalRadiusSquared, float verticalRadius)
	{
		if (character == null || character.m_nview == null || !character.m_nview.IsValid() || !IsEligibleEnemy(character, player) || !policy.IsEnemyAllowed(character.m_nview.GetPrefabName(), portalContext))
		{
			return false;
		}
		Vector3 position = character.transform.position;
		if (HorizontalDistanceSquared(position, playerPosition) <= horizontalRadiusSquared)
		{
			return Mathf.Abs(position.y - playerPosition.y) <= verticalRadius;
		}
		return false;
	}

	public static int CountEligibleEnemies(Player player, PortalContext portalContext)
	{
		return CountEligibleEnemies(player, portalContext, requirePortalTransportEnabled: true);
	}

	public static int CountEligibleEnemies(Player player, PortalContext portalContext, bool requirePortalTransportEnabled)
	{
		if (!TransportModule.IsEnabled || !player.IsOwner() || !portalContext.IsUsable)
		{
			return 0;
		}
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		if (!policy.ShouldCountEnemiesForPortal(requirePortalTransportEnabled, TransportModule.BasementsInstalled))
		{
			return 0;
		}
		float num = policy.GetEnemySearchRadius() * policy.GetEnemySearchRadius();
		float enemySearchHeightRadius = policy.GetEnemySearchHeightRadius();
		int num2 = 0;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && !(allCharacter.m_nview == null) && allCharacter.m_nview.IsValid() && IsEligibleEnemy(allCharacter, player) && policy.IsEnemyAllowed(allCharacter.m_nview.GetPrefabName(), portalContext) && !(HorizontalDistanceSquared(allCharacter.transform.position, player.transform.position) > num) && !(Mathf.Abs(allCharacter.transform.position.y - player.transform.position.y) > enemySearchHeightRadius))
			{
				num2++;
			}
		}
		return num2;
	}

	public static void CaptureEligibleAllies(Player player, TransportTransitionKind transitionKind, PortalContext? portalContext = null)
	{
		if (!TransportModule.IsEnabled || !player.IsOwner())
		{
			ClearPendingTransport(player.GetZDOID());
			return;
		}
		if (transitionKind == TransportTransitionKind.Portal && (portalContext == null || !portalContext.IsUsable))
		{
			TransportModule.Diagnostics?.Write("Skipped creature portal transport because the source portal context was unavailable.");
			ClearPendingTransport(player.GetZDOID());
			return;
		}
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		bool flag = policy.ShouldScanAlliesFor(transitionKind, TransportModule.BasementsInstalled);
		bool flag2 = policy.ShouldScanEnemiesFor(transitionKind, TransportModule.BasementsInstalled);
		ZDOID zDOID = player.GetZDOID();
		if (!flag && !flag2)
		{
			ClearPendingTransport(zDOID);
			return;
		}
		using var capture = FrameTrace.Measure(Phase.TransportCapture);
		var creatureTransportMetrics = capture.Timer.Active ? new CreatureTransportMetrics() : null;
		_ = policy.ServerPolicy;
		List<PendingCreature> list = new List<PendingCreature>();
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int transitionDisabledAllies = 0;
		int transitionDisabledEnemies = 0;
		int num5 = 0;
		int num6 = 0;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			creatureTransportMetrics?.RecordCharacterScanned();
			if (allCharacter == null || allCharacter.m_nview == null || !allCharacter.m_nview.IsValid() || MountTransport.IsHandledAsMount(allCharacter) || IsCarriedByPlayer(allCharacter))
			{
				continue;
			}
			bool flag3 = flag && allCharacter.IsTamed();
			if (flag3 && IsClaimedByAnotherPlayer(allCharacter, player))
			{
				continue;
			}
			string prefabName = allCharacter.m_nview.GetPrefabName();
			Tameable tameable = (flag3 ? allCharacter.GetComponent<Tameable>() : null);
			bool isFollowingPlayer = flag3 && allCharacter.GetComponent<MonsterAI>()?.GetFollowTarget() == player.gameObject;
			bool hasCustomName = tameable != null && !string.IsNullOrWhiteSpace(tameable.GetText());
			bool flag4 = flag2 && IsEligibleEnemy(allCharacter, player) && policy.IsEnemyAllowed(prefabName, portalContext);
			bool flag5 = flag3 && policy.IsAllowed(prefabName, isTamed: true, isFollowingPlayer, hasCustomName, portalContext);
			if (!flag5 && !flag4)
			{
				if (creatureTransportMetrics != null)
				{
					if (flag && flag3) num5++;
					else if (flag2 && !flag3) num6++;
				}
				continue;
			}
			if (creatureTransportMetrics != null)
			{
				if (flag4) num2++;
				else num++;
			}
			float num7 = (flag4 ? policy.GetEnemySearchRadius() : policy.GetAllySearchRadius());
			float num8 = (flag4 ? policy.GetEnemySearchHeightRadius() : policy.GetAllySearchHeightRadius());
			if (HorizontalDistance(allCharacter.transform.position, player.transform.position) > num7 || Mathf.Abs(allCharacter.transform.position.y - player.transform.position.y) > num8)
			{
				if (creatureTransportMetrics != null)
				{
					if (flag4) num4++;
					else num3++;
				}
				continue;
			}
			float originalUnsummonDistance = ((tameable != null) ? tameable.m_unsummonDistance : 0f);
			if (tameable != null && flag5)
			{
				tameable.m_unsummonDistance = 0f;
			}
			list.Add(new PendingCreature(allCharacter.GetZDOID(), prefabName, GetCustomName(tameable), allCharacter.transform.position, allCharacter, allCharacter.GetRadius(), allCharacter.GetHeight(), tameable, originalUnsummonDistance, flag4, CaptureClearanceCapsule(allCharacter)));
		}
		if (creatureTransportMetrics != null) TransportModule.Skipped?.Write(CreatureTeleportDiagnostics.FormatFiltered(transitionKind, player.GetPlayerName(), num, num2, num3, num4, transitionDisabledAllies, transitionDisabledEnemies, num5, num6));
		if (list.Count == 0)
		{
			ClearPendingTransport(zDOID);
			return;
		}
		if (PendingByPlayer.TryGetValue(zDOID, out PendingTransport value))
		{
			RestoreUnsummonDistances(value);
		}
		TransportAuthority.Request(list, transitionKind, portalContext, mount: false);
		PendingByPlayer[zDOID] = new PendingTransport(list, transitionKind, portalContext, player.transform.position, player.m_teleportTargetPos, creatureTransportMetrics, creatureTransportMetrics == null ? 0 : capture.Timer.ElapsedMilliseconds);
		if (creatureTransportMetrics != null) TransportModule.Diagnostics?.Write(CreatureTeleportDiagnostics.FormatCapture(transitionKind, player.GetPlayerName(), FormatPosition(player.transform.position), FormatPosition(player.m_teleportTargetPos), CountCreatures(list, isEnemy: false), CountCreatures(list, isEnemy: true)) + FormatPortalRule(policy, portalContext));
	}

	public static void CompleteAfterNativeArrival(Player player)
	{
		ZDOID zDOID = player.GetZDOID();
		if (!PendingByPlayer.TryGetValue(zDOID, out PendingTransport value))
		{
			return;
		}
		PendingByPlayer.Remove(zDOID);
		if (!TransportModule.IsEnabled || !player.IsOwner())
		{
			RestoreUnsummonDistances(value);
			TransportModule.Diagnostics?.Write("Discarded pending creature transport because the local player is no longer the owner.");
			return;
		}
		using var arrival = FrameTrace.Measure(Phase.TransportArrival);
		var metrics = value.Metrics;
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		CreatureConfig serverPolicy = policy.ServerPolicy;
		List<Vector3> list = new List<Vector3>(MountTransport.ReservedPlacements);
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int skippedAllies = 0;
		int skippedEnemies = 0;
		foreach (PendingCreature creature in value.Creatures)
		{
			if (!TransportAuthority.Consume(creature.Id))
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, "server did not grant this transport");
				RestoreUnsummonDistance(creature);
				continue;
			}
			Character character = ResolveCharacter(creature);
			ZDO zDO = ((!(character == null)) ? null : ZDOMan.instance?.GetZDO(creature.Id));
			CreatureArrivalAction creatureArrivalAction = CreatureArrivalDecision.Select(character != null, zDO != null, zDO?.IsOwner() ?? false);
			if (creature.IsEnemy && character == null)
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, "enemy eligibility could not be revalidated after arrival");
				RestoreUnsummonDistance(creature);
				continue;
			}
			if (creatureArrivalAction == CreatureArrivalAction.Skip)
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, "no locally-owned network state was available after arrival");
				RestoreUnsummonDistance(creature);
				continue;
			}
			if (character != null && !StillEligible(player, character, creature.IsEnemy, value, policy))
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, "it is no longer eligible after arrival");
				RestoreUnsummonDistance(creature);
				continue;
			}
			if (!TryFindSafePlacement(player, creature, serverPolicy, value.TransitionKind, list, num + skippedAllies + skippedEnemies, metrics, out Vector3 placement, out string failureReason))
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, failureReason);
				RestoreUnsummonDistance(creature);
				continue;
			}
			if (!CreatureArrivalDecision.ShouldPersistNetworkRecord(creatureArrivalAction))
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, "no persistable network state was available after arrival");
				RestoreUnsummonDistance(creature);
				continue;
			}
			if (!TryApplyPlacement(player, character, zDO, creatureArrivalAction, placement, !creature.IsEnemy, out string method, out string failureReason2))
			{
				RecordSkipped(creature, ref skippedAllies, ref skippedEnemies);
				LogSkipped(value, creature, failureReason2);
				RestoreUnsummonDistance(creature);
				continue;
			}
			list.Add(placement);
			num++;
			if (creature.IsEnemy)
			{
				num3++;
			}
			else
			{
				num2++;
			}
			LogMovement(value, creature, placement, method);
			RestoreUnsummonDistance(creature);
		}
		if (metrics != null) TransportModule.Diagnostics?.Write(CreatureTeleportDiagnostics.FormatCompletion(value.TransitionKind, player.GetPlayerName(), FormatPosition(value.PlayerSourcePosition), FormatPosition(player.transform.position), num2, num3, skippedAllies, skippedEnemies));
		if (value.TransitionKind == TransportTransitionKind.Portal)
		{
			PortalAllyDisplay.ShowCompletionMessage(num2);
			PortalAllyDisplay.ShowEnemyCompletionMessage(num3);
		}
		if (metrics != null && arrival.Timer.Active)
		{
			TransportModule.Diagnostics?.Write(string.Format("TransportProfile: transition={0} scanned={1} eligible={2} candidates={3} clearanceChecks={4} captureMs={5:0.00} arrivalMs={6:0.00}", new object[7]
			{
				value.TransitionKind,
				metrics.CharactersScanned,
				value.Creatures.Count,
				metrics.CandidatesEvaluated,
				metrics.ClearanceChecks,
				value.CaptureElapsedMilliseconds,
				arrival.Timer.ElapsedMilliseconds
			}));
		}
	}

	private static bool StillEligible(Player player, Character character, bool enemy, PendingTransport pending, EffectiveCreaturePolicy policy)
	{
		string prefab = character.m_nview.GetPrefabName();
		if (enemy)
			return IsEligibleEnemy(character, player) && policy.IsEnemyAllowed(prefab, pending.PortalContext)
				&& policy.ShouldScanEnemiesFor(pending.TransitionKind, TransportModule.BasementsInstalled);
		if (!character.IsTamed() || IsClaimedByAnotherPlayer(character, player) || IsCarriedByPlayer(character)) return false;
		bool following = character.GetComponent<MonsterAI>()?.GetFollowTarget() == player.gameObject;
		bool named = !string.IsNullOrWhiteSpace(character.GetComponent<Tameable>()?.GetText());
		return policy.IsTransitionEnabled(pending.TransitionKind, TransportModule.BasementsInstalled)
			&& policy.IsAllowed(prefab, true, following, named, pending.PortalContext);
	}

	internal static bool TryApplyPlacement(Player player, Character? creature, ZDO? record, CreatureArrivalAction action, Vector3 placement, bool setFollowTarget, out string method, out string failureReason)
	{
		failureReason = string.Empty;
		if (action == CreatureArrivalAction.MoveOwnedRecord)
		{
			method = "owned-zdo";
			if (record == null || !record.IsValid() || !record.IsOwner() || !record.GetBool(ZDOVars.s_tamed))
			{
				failureReason = "creature state or ownership changed";
				return false;
			}
			record.SetPosition(placement);
			record.SetRotation(player.transform.rotation);
			return true;
		}
		method = "live-instance";
		if (creature == null || !creature.m_nview || !creature.m_nview.IsValid() || !creature.IsOwner())
		{
			failureReason = "could not retain network ownership";
			return false;
		}
		ZDO zDO = creature.m_nview.GetZDO();
		zDO.SetPosition(placement);
		zDO.SetRotation(player.transform.rotation);
		creature.transform.SetPositionAndRotation(placement, player.transform.rotation);
		creature.m_body.linearVelocity = Vector3.zero;
		creature.InvalidateCachedLiquidDepth();
		if (setFollowTarget)
		{
			creature.GetComponent<MonsterAI>()?.SetFollowTarget(player.gameObject);
		}
		return true;
	}

	public static void CancelPendingTransports()
	{
		MountTransport.Cancel();
		ClearPortalPreviewCache();
		foreach (PendingTransport value in PendingByPlayer.Values)
		{
			RestoreUnsummonDistances(value);
		}
		PendingByPlayer.Clear();
		PortalTransitionState.Clear();
	}

	internal static bool IsCarriedByPlayer(Character character)
	{
		Transform parent = character.transform.parent;
		if (parent != null && parent.GetComponentInParent<Player>() != null)
		{
			return true;
		}
		ZDO zDO = ((character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
		if (zDO == null || !zDO.GetBool(CreatureCarryCarriedHash))
		{
			return false;
		}
		long num = zDO.GetLong(CreatureCarryOwnerHash, 0L);
		if (num == 0L)
		{
			return false;
		}
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer != null && allPlayer.GetPlayerID() == num)
			{
				return Vector3.Distance(allPlayer.transform.position, character.transform.position) <= 5f;
			}
		}
		return false;
	}

	internal static bool IsClaimedByAnotherPlayer(Character character, Player player)
	{
		GameObject gameObject = character.GetComponent<MonsterAI>()?.GetFollowTarget();
		bool followsOtherPlayer = gameObject != null && gameObject != player.gameObject && gameObject.GetComponent<Player>() != null;
		Sadle componentInChildren = character.GetComponentInChildren<Sadle>();
		bool riddenByOtherPlayer = componentInChildren != null && componentInChildren.HaveValidUser() && !componentInChildren.IsLocalUser();
		return AllyClaimPolicy.IsClaimedByAnotherPlayer(followsOtherPlayer, riddenByOtherPlayer);
	}

	internal static bool IsPendingCreature(ZDOID creatureId)
	{
		foreach (PendingTransport value in PendingByPlayer.Values)
		{
			foreach (PendingCreature creature in value.Creatures)
			{
				if (creature.Id == creatureId)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static Character? ResolveCharacter(PendingCreature pendingCreature)
	{
		if (pendingCreature.SourceInstance != null && pendingCreature.SourceInstance.m_nview != null && pendingCreature.SourceInstance.m_nview.IsValid())
		{
			return pendingCreature.SourceInstance;
		}
		GameObject gameObject = ZNetScene.instance?.FindInstance(pendingCreature.Id);
		if (!(gameObject != null))
		{
			return null;
		}
		return gameObject.GetComponent<Character>();
	}

	private static void RestoreUnsummonDistance(PendingCreature pendingCreature)
	{
		if (!pendingCreature.IsEnemy && pendingCreature.Tameable != null)
		{
			pendingCreature.Tameable.m_unsummonDistance = pendingCreature.OriginalUnsummonDistance;
		}
	}

	private static void RestoreUnsummonDistances(PendingTransport pending)
	{
		foreach (PendingCreature creature in pending.Creatures)
		{
			RestoreUnsummonDistance(creature);
		}
	}

	private static void ClearPendingTransport(ZDOID playerId)
	{
		if (PendingByPlayer.TryGetValue(playerId, out PendingTransport value))
		{
			RestoreUnsummonDistances(value);
			PendingByPlayer.Remove(playerId);
		}
	}

	private static void LogMovement(PendingTransport pending, PendingCreature creature, Vector3 destination, string method)
	{
		TransportModule.Diagnostics?.Write(CreatureTeleportDiagnostics.FormatMovement(creature.IsEnemy, pending.TransitionKind, creature.PrefabName, creature.CustomName, creature.Id.ToString(), FormatPosition(creature.SourcePosition), FormatPosition(destination), method));
	}

	private static void LogSkipped(TransportTransitionKind transitionKind, Character creature, string prefabName, Tameable? tameable, bool isEnemy, string reason)
	{
		TransportModule.Skipped?.Write(CreatureTeleportDiagnostics.FormatSkip(isEnemy, transitionKind, prefabName, GetCustomName(tameable), creature.GetZDOID().ToString(), FormatPosition(creature.transform.position), reason));
	}

	private static int CountCreatures(IReadOnlyList<PendingCreature> creatures, bool isEnemy)
	{
		int num = 0;
		foreach (PendingCreature creature in creatures)
		{
			if (creature.IsEnemy == isEnemy)
			{
				num++;
			}
		}
		return num;
	}

	private static void RecordSkipped(PendingCreature creature, ref int skippedAllies, ref int skippedEnemies)
	{
		if (creature.IsEnemy)
		{
			skippedEnemies++;
		}
		else
		{
			skippedAllies++;
		}
	}

	private static void LogSkipped(PendingTransport pending, PendingCreature creature, string reason)
	{
		TransportModule.Skipped?.Write(CreatureTeleportDiagnostics.FormatSkip(creature.IsEnemy, pending.TransitionKind, creature.PrefabName, creature.CustomName, creature.Id.ToString(), FormatPosition(creature.SourcePosition), reason));
	}

	internal static string GetCustomName(Tameable? tameable)
	{
		if (!(tameable != null) || string.IsNullOrWhiteSpace(tameable.GetText()))
		{
			return "-";
		}
		return tameable.GetText();
	}

	internal static string FormatPosition(Vector3 position)
	{
		return CreatureTeleportDiagnostics.FormatPosition(position.x, position.y, position.z);
	}

	private static bool IsEligibleEnemy(Character character, Player player)
	{
		if (!character.IsTamed())
		{
			MonsterAI component = character.GetComponent<MonsterAI>();
			if ((object)component != null && component.IsAlerted())
			{
				return BaseAI.IsEnemy(player, character);
			}
		}
		return false;
	}

	private static bool TryFindSafePlacement(Player player, PendingCreature creature, CreatureConfig config, TransportTransitionKind transitionKind, IReadOnlyCollection<Vector3> reservedPlacements, int animalIndex, CreatureTransportMetrics? metrics, out Vector3 placement, out string failureReason)
	{
		CreaturePlacementConfig creaturePlacementConfig = (creature.IsEnemy ? config.Enemies.Placement : config.Allies.Placement);
		float num = transitionKind switch
		{
			TransportTransitionKind.Portal => creaturePlacementConfig.Radius,
			TransportTransitionKind.Basement => creaturePlacementConfig.Basements.Radius,
			_ => creaturePlacementConfig.Dungeons.Radius,
		};
		float creatureEffectiveRadius = GetCreatureEffectiveRadius(creature);
		float num2 = creatureEffectiveRadius * 2.5f;
		int num3 = Mathf.Max(1, Mathf.FloorToInt((num - creaturePlacementConfig.DistanceFromPlayer + 0.001f) / num2) + 1);
		int num4 = Mathf.Max(12, num3 * 7);
		CreaturePlacementProbe creaturePlacementProbe = default(CreaturePlacementProbe);
		bool captureEvidence = metrics != null && TransportModule.Diagnostics.HasValue;
		for (int i = 0; i < num4; i++)
		{
			metrics?.RecordCandidateEvaluated();
			Vector3 vector = CreateCandidate(player.transform.position, player.transform.rotation, creaturePlacementConfig, num2, animalIndex, i);
			if (HorizontalDistance(vector, player.transform.position) > num)
			{
				if (captureEvidence) creaturePlacementProbe.RecordFailure(CreaturePlacementFailure.SearchRadius, vector.x, vector.y, vector.z);
				continue;
			}
			if (!TryGetGround(vector, transitionKind, creaturePlacementConfig.MaximumHeightDifference, out var groundPosition, out var solidHeight, out var failureReason2))
			{
				if (captureEvidence) creaturePlacementProbe.RecordFailure(failureReason2, vector.x, vector.y, vector.z, (failureReason2 == CreaturePlacementFailure.HeightDifference && !float.IsNaN(solidHeight)) ? new float?(solidHeight) : ((float?)null));
				continue;
			}
			Vector3 groundPosition2 = groundPosition;
			CreatureClearanceCapsule? clearanceCapsule = creature.ClearanceCapsule;
			if (clearanceCapsule.HasValue)
			{
				CreatureClearanceCapsule valueOrDefault = clearanceCapsule.GetValueOrDefault();
				Vector3 vector2 = player.transform.rotation * valueOrDefault.EndpointAFromRoot;
				Vector3 vector3 = player.transform.rotation * valueOrDefault.EndpointBFromRoot;
				groundPosition.y = valueOrDefault.Shape.RootYForFloor(solidHeight, 0.1f, vector2.y, vector3.y);
			}
			if (transitionKind == TransportTransitionKind.DungeonExit && creaturePlacementConfig.Dungeons.RequireNaturalGroundOnExit && !CreaturePlacementPolicy.IsNaturalGround(ZoneSystem.instance.GetGroundHeight(vector), solidHeight, 0.5f))
			{
				if (captureEvidence) creaturePlacementProbe.RecordFailure(CreaturePlacementFailure.NaturalGround, vector.x, vector.y, vector.z, solidHeight);
				continue;
			}
			if ((transitionKind != TransportTransitionKind.Basement || creaturePlacementConfig.Basements.RequireClearance) && !HasCreatureClearance(creature, groundPosition, player.transform.rotation, metrics, captureEvidence, out Collider firstBlocker, out float capsuleRadius, out float capsuleHeight))
			{
				if (captureEvidence) creaturePlacementProbe.RecordClearanceFailure(vector.x, vector.y, vector.z, solidHeight, capsuleRadius, capsuleHeight, firstBlocker);
				continue;
			}
			if (!MatchesWaterPolicy(groundPosition2, creaturePlacementConfig.Water))
			{
				if (captureEvidence) creaturePlacementProbe.RecordFailure(CreaturePlacementFailure.WaterPolicy, vector.x, vector.y, vector.z, solidHeight);
				continue;
			}
			bool flag2 = false;
			foreach (Vector3 reservedPlacement in reservedPlacements)
			{
				if (HorizontalDistance(groundPosition, reservedPlacement) < creaturePlacementConfig.Spacing)
				{
					flag2 = true;
					break;
				}
			}
			if (flag2)
			{
				if (captureEvidence) creaturePlacementProbe.RecordFailure(CreaturePlacementFailure.Spacing, vector.x, vector.y, vector.z, solidHeight);
				continue;
			}
			placement = groundPosition;
			failureReason = string.Empty;
			return true;
		}
		placement = default(Vector3);
		if (captureEvidence)
		{
			string text = creaturePlacementProbe.FormatSummary();
			if (creaturePlacementProbe.FirstClearanceBlocker is Collider collider && collider != null)
			{
				text = text + "; firstClearanceBlocker=" + FormatClearanceBlocker(collider);
			}
			failureReason = string.Format("{0}; clearanceShape={1}, configuredRadius={2:0.##}, creatureRadius={3:0.##}, creatureSpacing={4:0.##}, maxHeightDifference={5:0.##}, water={6}", new object[7]
			{
				text,
				creature.ClearanceCapsule.HasValue ? "physical" : "legacy-fallback",
				num,
				creatureEffectiveRadius,
				num2,
				creaturePlacementConfig.MaximumHeightDifference,
				creaturePlacementConfig.Water
			});
		}
		else
		{
			failureReason = "no safe landing location was found";
		}
		return false;
	}

	private static Vector3 CreateCandidate(Vector3 playerPosition, Quaternion rotation, CreaturePlacementConfig config, float creatureSpacing, int animalIndex, int attempt)
	{
		int candidateSlot = CreaturePlacementPolicy.GetCandidateSlot(animalIndex, attempt, 7);
		int num = candidateSlot / 7 + 1;
		float num2 = config.DistanceFromPlayer + (float)(num - 1) * creatureSpacing;
		float forwardSearchAngle = CreaturePlacementPolicy.GetForwardSearchAngle(candidateSlot, 7, 75f);
		Vector3 vector = rotation * (Quaternion.Euler(0f, forwardSearchAngle, 0f) * Vector3.forward * num2);
		return playerPosition + vector;
	}

	private static float GetCreatureEffectiveRadius(PendingCreature creature)
	{
		return creature.ClearanceCapsule?.Shape.Radius ?? Mathf.Max(0.2f, creature.Radius * 0.9f);
	}

	private static bool TryGetGround(Vector3 candidate, TransportTransitionKind transitionKind, float maximumHeightDifference, out Vector3 groundPosition, out float solidHeight, out CreaturePlacementFailure failureReason)
	{
		if (CreaturePlacementPolicy.UsesNativePlayerLevel(transitionKind == TransportTransitionKind.Basement))
		{
			groundPosition = new Vector3(candidate.x, candidate.y + 0.1f, candidate.z);
			solidHeight = candidate.y;
			failureReason = CreaturePlacementFailure.SearchRadius;
			return true;
		}
		if (ZoneSystem.instance == null)
		{
			groundPosition = default(Vector3);
			solidHeight = 0f;
			failureReason = CreaturePlacementFailure.TerrainUnavailable;
			return false;
		}
		if (transitionKind == TransportTransitionKind.DungeonEntry && ZoneSystem.instance.FindFloor(candidate, out var height))
		{
			if (!CreaturePlacementPolicy.IsOnPlayerLevel(candidate.y, height, 3f))
			{
				groundPosition = default(Vector3);
				solidHeight = 0f;
				failureReason = CreaturePlacementFailure.DungeonFloorLevel;
				return false;
			}
			solidHeight = CreaturePlacementPolicy.SelectLandingHeight(hasInteriorFloor: true, height, 0f);
			groundPosition = new Vector3(candidate.x, solidHeight + 0.1f, candidate.z);
			failureReason = CreaturePlacementFailure.SearchRadius;
			return true;
		}
		if ((transitionKind == TransportTransitionKind.Portal || transitionKind == TransportTransitionKind.DungeonExit) ? true : false)
		{
			return TryGetPlayerLevelGround(candidate, maximumHeightDifference, out groundPosition, out solidHeight, out failureReason);
		}
		if (!ZoneSystem.instance.GetSolidHeight(candidate, out var height2, out var normal, out var _))
		{
			groundPosition = default(Vector3);
			solidHeight = 0f;
			failureReason = CreaturePlacementFailure.TerrainUnavailable;
			return false;
		}
		if (transitionKind == TransportTransitionKind.Basement && !CreaturePlacementPolicy.IsOnPlayerLevel(candidate.y, height2, 3f))
		{
			groundPosition = default(Vector3);
			solidHeight = 0f;
			failureReason = CreaturePlacementFailure.BasementLevel;
			return false;
		}
		if (transitionKind == TransportTransitionKind.DungeonEntry && !CreaturePlacementPolicy.CanUseDungeonFallbackHeight(candidate.y, height2, 3f))
		{
			groundPosition = default(Vector3);
			solidHeight = 0f;
			failureReason = CreaturePlacementFailure.DungeonFallbackLevel;
			return false;
		}
		if (Vector3.Angle(normal, Vector3.up) > 35f)
		{
			groundPosition = default(Vector3);
			solidHeight = 0f;
			failureReason = CreaturePlacementFailure.SlopeTooSteep;
			return false;
		}
		groundPosition = new Vector3(candidate.x, height2 + 0.1f, candidate.z);
		solidHeight = CreaturePlacementPolicy.SelectLandingHeight(hasInteriorFloor: false, 0f, height2);
		failureReason = CreaturePlacementFailure.SearchRadius;
		return true;
	}

	private static bool TryGetPlayerLevelGround(Vector3 candidate, float maximumHeightDifference, out Vector3 groundPosition, out float solidHeight, out CreaturePlacementFailure failureReason)
	{
		float num = Mathf.Max(0f, maximumHeightDifference);
		int num2 = Physics.RaycastNonAlloc(new Vector3(candidate.x, candidate.y + num + 1f, candidate.z), Vector3.down, SurfaceHitBuffer, 2f * (num + 1f), ZoneSystem.instance.m_solidRayMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num2; i++)
		{
			SurfaceHeightBuffer[i] = SurfaceHitBuffer[i].point.y;
		}
		int num3 = CreaturePlacementPolicy.FindNearestSurface(candidate.y, SurfaceHeightBuffer, num2);
		if (num3 < 0)
		{
			groundPosition = default(Vector3);
			if (ZoneSystem.instance.GetSolidHeight(candidate, out var height, out var _, out var _))
			{
				solidHeight = height;
				failureReason = CreaturePlacementFailure.HeightDifference;
			}
			else
			{
				solidHeight = float.NaN;
				failureReason = CreaturePlacementFailure.TerrainUnavailable;
			}
			return false;
		}
		float num4 = SurfaceHeightBuffer[num3];
		if (!CreaturePlacementPolicy.IsOnPlayerLevel(candidate.y, num4, num))
		{
			groundPosition = default(Vector3);
			solidHeight = num4;
			failureReason = CreaturePlacementFailure.HeightDifference;
			return false;
		}
		if (Vector3.Angle(SurfaceHitBuffer[num3].normal, Vector3.up) > 35f)
		{
			groundPosition = default(Vector3);
			solidHeight = num4;
			failureReason = CreaturePlacementFailure.SlopeTooSteep;
			return false;
		}
		groundPosition = new Vector3(candidate.x, num4 + 0.1f, candidate.z);
		solidHeight = num4;
		failureReason = CreaturePlacementFailure.SearchRadius;
		return true;
	}

	private static bool HasCreatureClearance(PendingCreature creature, Vector3 groundPosition, Quaternion destinationRotation, CreatureTransportMetrics? metrics, bool captureEvidence, out Collider? firstBlocker, out float capsuleRadius, out float capsuleHeight)
	{
		metrics?.RecordClearanceCheck();
		CreatureClearanceCapsule? clearanceCapsule = creature.ClearanceCapsule;
		Vector3 point;
		Vector3 point2;
		if (clearanceCapsule.HasValue)
		{
			CreatureClearanceCapsule valueOrDefault = clearanceCapsule.GetValueOrDefault();
			capsuleRadius = valueOrDefault.Shape.Radius;
			capsuleHeight = valueOrDefault.Shape.Height;
			point = groundPosition + destinationRotation * valueOrDefault.EndpointAFromRoot;
			point2 = groundPosition + destinationRotation * valueOrDefault.EndpointBFromRoot;
		}
		else
		{
			capsuleRadius = Mathf.Max(0.2f, creature.Radius * 0.9f);
			capsuleHeight = Mathf.Max(capsuleRadius * 2f, creature.Height * 0.9f);
			point = groundPosition + Vector3.up * capsuleRadius;
			point2 = groundPosition + Vector3.up * (capsuleHeight - capsuleRadius);
		}
		int num = Physics.OverlapCapsuleNonAlloc(point, point2, capsuleRadius, ClearanceBuffer, CreatureClearanceLayerMask, QueryTriggerInteraction.Ignore);
		firstBlocker = ((captureEvidence && num > 0 && num < ClearanceBuffer.Length) ? ClearanceBuffer[0] : null);
		return CreaturePlacementPolicy.IsClearanceFree(num, ClearanceBuffer.Length);
	}

	internal static CreatureClearanceCapsule? CaptureClearanceCapsule(Character character)
	{
		CapsuleCollider collider = character.m_collider;
		if ((object)collider == null)
		{
			return null;
		}
		Transform transform = collider.transform;
		Vector3 lossyScale = transform.lossyScale;
		if (!CreatureClearanceShape.TryCreate(collider.radius, collider.height, lossyScale.x, lossyScale.y, lossyScale.z, out var shape))
		{
			return null;
		}
		Vector3 vector = collider.direction switch
		{
			0 => Vector3.right,
			1 => Vector3.up,
			2 => Vector3.forward,
			_ => Vector3.zero,
		};
		if (vector == Vector3.zero)
		{
			return null;
		}
		Vector3 vector2 = transform.TransformPoint(collider.center);
		Quaternion quaternion = Quaternion.Inverse(character.transform.rotation);
		Vector3 vector3 = quaternion * (vector2 - character.transform.position);
		Vector3 vector4 = transform.rotation * (vector * shape.HalfSegment);
		Vector3 vector5 = quaternion * vector4;
		Vector3 vector6 = vector3 - vector5;
		Vector3 vector7 = vector3 + vector5;
		if (!WorldRange.Finite(vector6.x, vector6.y, vector6.z) || !WorldRange.Finite(vector7.x, vector7.y, vector7.z))
		{
			return null;
		}
		return new CreatureClearanceCapsule(shape, vector6, vector7);
	}

	private static string FormatClearanceBlocker(Collider blocker)
	{
		GameObject gameObject = blocker.gameObject;
		Transform parent = gameObject.transform.parent;
		Transform root = gameObject.transform.root;
		int layer = gameObject.layer;
		return "name=" + BoundDiagnosticName(gameObject.name) + ", parent=" + BoundDiagnosticName((parent != null) ? parent.name : "-") + ", root=" + BoundDiagnosticName(root.name) + ", type=" + blocker.GetType().Name + ", " + $"layer={BoundDiagnosticName(LayerMask.LayerToName(layer))}({layer})";
	}

	private static string BoundDiagnosticName(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "-";
		}
		string text = value.Replace('\r', ' ').Replace('\n', ' ');
		if (text.Length > 64)
		{
			return text.Substring(0, 64);
		}
		return text;
	}

	private static bool MatchesWaterPolicy(Vector3 groundPosition, WaterPolicy policy)
	{
		bool flag = false;
		foreach (WaterVolume instance in WaterVolume.Instances)
		{
			if (instance != null && instance.GetWaterSurface(groundPosition, Time.time) > groundPosition.y + 0.25f)
			{
				flag = true;
				break;
			}
		}
		return policy switch
		{
			WaterPolicy.Allow => true,
			WaterPolicy.Require => flag,
			_ => !flag,
		};
	}

	private static float HorizontalDistance(Vector3 first, Vector3 second)
	{
		first.y = 0f;
		second.y = 0f;
		return Vector3.Distance(first, second);
	}

	private static float HorizontalDistanceSquared(Vector3 first, Vector3 second)
	{
		first.y = 0f;
		second.y = 0f;
		return (first - second).sqrMagnitude;
	}

	private static string FormatPortalRule(EffectiveCreaturePolicy policy, PortalContext? context)
	{
		if (context == null)
		{
			return string.Empty;
		}
		PortalRuleConfig portalRuleConfig = PortalRuleResolver.Select(policy.ServerPolicy.Allies.Teleport.Portals, context);
		PortalRuleConfig portalRuleConfig2 = PortalRuleResolver.Select(policy.PlayerPreferences.Allies.Teleport.Portals, context);
		return ", portalPrefab=" + context.PrefabName + ", portalTag=" + context.Tag + ", serverPortalRule=" + (portalRuleConfig?.Id ?? "default") + ", playerPortalRule=" + (portalRuleConfig2?.Id ?? "default");
	}
}
