using DataCodec = ValheimCommon.Storage.DataCodec;
using System;
using System.Linq;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftLootDrop : MonoBehaviour
{
	[HarmonyPatch(typeof(ItemDrop), "Awake")]
	private static class NewDrop
	{
		private static void Prefix(ItemDrop __instance, out bool __state)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			__state = (bool)component && component.IsValid() && component.IsOwner() && component.GetZDO().GetLong(ZDOVars.s_spawnTime, 0L) == 0;
		}

		private static void Postfix(ItemDrop __instance, bool __state)
		{
			Attach(__instance, __state);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "DropItem")]
	private static class PlayerDrop
	{
		[HarmonyPriority(800)]
		private static void Prefix(Humanoid __instance, out bool __state)
		{
			__state = __instance.IsPlayer();
			if (__state)
			{
				playerDropDepth++;
			}
		}

		private static Exception Finalizer(Exception __exception, bool __state)
		{
			if (__state)
			{
				playerDropDepth--;
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "Load")]
	private static class LoadedDrop
	{
		private static void Postfix(ItemDrop __instance)
		{
			Attach(__instance);
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "CanPickup")]
	private static class CanPickup
	{
		private static bool Prefix(ItemDrop __instance, ref bool __result)
		{
			if (!Tagged(__instance))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "Pickup")]
	private static class Pickup
	{
		private static bool Prefix(ItemDrop __instance)
		{
			return !Tagged(__instance);
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "AutoStackItems")]
	private static class Stack
	{
		private static bool Prefix(ItemDrop __instance)
		{
			return !Tagged(__instance);
		}
	}

	[ThreadStatic]
	internal static RiftSpawnContext Origin;
	[ThreadStatic]
	private static int playerDropDepth;
	internal const string PlayerDropKey = "dr_player_drop";
	private Collider[] colliders;
	private Rigidbody body;
	private static readonly MethodInfo SaveDrop = AccessTools.Method(typeof(ItemDrop), "Save");
	private ItemDrop drop;
	private ZNetView view;
	private float captureAt;
	internal static bool Tagged(ItemDrop item)
	{
		ZNetView zNetView = (item ? item.GetComponent<ZNetView>() : null);
		if ((bool)zNetView && zNetView.IsValid())
		{
			return zNetView.GetZDO().GetString("dr_loot_id").Length > 0;
		}
		return false;
	}

	internal static void Attach(ItemDrop item, bool environmental = false)
	{
		ZNetView zNetView = (item ? item.GetComponent<ZNetView>() : null);
		if (!zNetView || !zNetView.IsValid())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		if (playerDropDepth > 0 && zNetView.IsOwner())
		{
			zDO.Set("dr_player_drop", value: true);
		}
		if (zDO.GetBool("dr_player_drop") || zDO.GetBool(ZDOVars.s_piece))
		{
			return;
		}
		RiftSpawnContext riftSpawnContext = Origin;
		if (((riftSpawnContext == null) & environmental) && zNetView.IsOwner() && (bool)Plugin.Instance)
		{
			ArenaRuntime arenaRuntime = ArenaRuntime.At(item.transform.position);
			RunState runState = ((arenaRuntime == null) ? null : (Plugin.Instance.Server.FindRun(arenaRuntime.RunId) ?? Plugin.Instance.Client.Run));
			if (runState != null && runState.Id == arenaRuntime.RunId && runState.ArenaId == arenaRuntime.Id && runState.HasCheckpoint && runState.Members.Any((Member m) => m.Present && m.Connected) && arenaRuntime.Geometry.Contains(item.transform.position, 0f))
			{
				riftSpawnContext = new RiftSpawnContext
				{
					RunId = runState.Id,
					ActorId = "environment",
					Stage = runState.Stage,
					Floor = runState.Level,
					Attempt = runState.Attempt
				};
			}
		}
		if (zDO.GetString("dr_loot_id").Length == 0 && riftSpawnContext != null && zNetView.IsOwner())
		{
			zDO.Set("dr_loot_id", Guid.NewGuid().ToString("N"));
			zDO.Set("dr_loot_run", riftSpawnContext.RunId);
			zDO.Set("dr_loot_round", riftSpawnContext.RunId + ":" + riftSpawnContext.Stage + ":" + riftSpawnContext.Floor + ":" + riftSpawnContext.Attempt);
			zDO.Set("dr_loot_actor", riftSpawnContext.ActorId ?? "");
			zDO.Persistent = true;
		}
		if (zDO.GetString("dr_loot_id").Length != 0 && !item.GetComponent<RiftLootDrop>())
		{
			item.gameObject.AddComponent<RiftLootDrop>();
		}
	}

	private void Awake()
	{
		drop = GetComponent<ItemDrop>();
		view = GetComponent<ZNetView>();
		body = GetComponent<Rigidbody>();
		colliders = GetComponentsInChildren<Collider>();
		Collider[] array = colliders;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].enabled = false;
		}
		captureAt = Time.unscaledTime + 0.25f;
	}

	private void LateUpdate()
	{
		if (!drop || !view || !view.IsValid() || Time.unscaledTime < captureAt)
		{
			return;
		}
		drop.CancelInvoke();
		drop.enabled = false;
		if ((bool)body && !body.isKinematic)
		{
			body.linearVelocity = Vector3.zero;
			body.angularVelocity = Vector3.zero;
			body.isKinematic = true;
		}
		if (view.GetZDO().GetString("dr_loot_payload").Length > 0)
		{
			enabled = false;
			return;
		}
		if (!view.IsOwner())
		{
			captureAt = Time.unscaledTime + 0.25f;
			return;
		}
		try
		{
			ItemPayload value = NativeItems.Encode(drop.m_itemData);
			SaveDrop.Invoke(drop, null);
			view.GetZDO().Set("dr_loot_payload", DataCodec.Encode(value));
			enabled = false;
		}
		catch (Exception error)
		{
			captureAt = Time.unscaledTime + 3f;
			Plugin.Instance.Fail(error);
		}
	}
}
