// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PetTeleport
{
	private static readonly List<ZDOID> Pending = new List<ZDOID>();

	private static ZDOID _ridden = ZDOID.None;

	private static bool _wasTeleporting;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.TeleportPets != null)
			{
				return AllInOnePlugin.TeleportPets.Value;
			}
			return false;
		}
	}

	internal static void Poll()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			_wasTeleporting = false;
			Pending.Clear();
			_ridden = ZDOID.None;
			return;
		}
		bool flag = localPlayer.IsTeleporting();
		if (_wasTeleporting && !flag)
		{
			Arrive(localPlayer);
		}
		_wasTeleporting = flag;
	}

	internal static void Depart(Player player)
	{
		Pending.Clear();
		_ridden = ZDOID.None;
		if ((object)player != Player.m_localPlayer)
		{
			return;
		}
		Character character = RiddenCreature(player);
		if (player.IsAttached())
		{
			player.AttachStop();
		}
		if (!Enabled)
		{
			return;
		}
		float value = AllInOnePlugin.TeleportPetRange.Value;
		float num = value * value;
		Vector3 position = player.transform.position;
		if (character != null && !character.IsDead())
		{
			ZDOID zDOID = character.GetZDOID();
			if (zDOID != ZDOID.None)
			{
				Pending.Add(zDOID);
				_ridden = zDOID;
			}
		}
		List<Character> allCharacters = Character.GetAllCharacters();
		for (int i = 0; i < allCharacters.Count; i++)
		{
			Character character2 = allCharacters[i];
			if (character2 == null || character2 == player || (object)character2 == character || character2.IsDead() || !character2.IsTamed() || (character2.transform.position - position).sqrMagnitude > num || !IsFollowing(character2, player))
			{
				continue;
			}
			ZDOID zDOID2 = character2.GetZDOID();
			if (!(zDOID2 == ZDOID.None))
			{
				Pending.Add(zDOID2);
				if (Pending.Count >= 20)
				{
					break;
				}
			}
		}
		if (Pending.Count > 0)
		{
			AllInOnePlugin.Log.LogInfo("Pets to bring: " + Pending.Count);
		}
	}

	private static void Arrive(Player player)
	{
		ZDOID ridden = _ridden;
		_ridden = ZDOID.None;
		if (Pending.Count == 0)
		{
			return;
		}
		if (!Enabled)
		{
			Pending.Clear();
			return;
		}
		if (player.IsDead())
		{
			Pending.Clear();
			return;
		}
		Vector3 position = player.transform.position;
		int num = 0;
		for (int i = 0; i < Pending.Count; i++)
		{
			Vector3 vector;
			if (Pending[i] == ridden)
			{
				Vector3 forward = player.transform.forward;
				forward.y = 0f;
				if (forward.sqrMagnitude < 0.01f)
				{
					forward = Vector3.forward;
				}
				vector = forward.normalized * 3f + Vector3.up;
			}
			else
			{
				float f = 360f / (float)Mathf.Max(1, Pending.Count) * (float)i * ((float)Math.PI / 180f);
				vector = new Vector3(Mathf.Cos(f), 0.5f, Mathf.Sin(f)) * 2f;
			}
			if (Move(Pending[i], position + vector))
			{
				num++;
			}
		}
		Pending.Clear();
		if (num > 0)
		{
			player.Message(MessageHud.MessageType.TopLeft, Loc.F("pets_followed", "{0} tamed animals came with you", num));
			AllInOnePlugin.Log.LogInfo("Pets brought: " + num);
		}
	}

	private static bool Move(ZDOID id, Vector3 destination)
	{
		if (ZNetScene.instance == null || ZDOMan.instance == null)
		{
			return false;
		}
		GameObject gameObject = ZNetScene.instance.FindInstance(id);
		if (gameObject != null)
		{
			ZNetView component = gameObject.GetComponent<ZNetView>();
			if (component == null || !component.IsValid())
			{
				return false;
			}
			if (!component.IsOwner())
			{
				component.ClaimOwnership();
			}
			gameObject.transform.position = destination;
			Rigidbody component2 = gameObject.GetComponent<Rigidbody>();
			if (component2 != null)
			{
				component2.linearVelocity = Vector3.zero;
			}
			return true;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(id);
		if (zDO == null || !zDO.IsValid())
		{
			return false;
		}
		zDO.SetOwner(ZDOMan.GetSessionID());
		zDO.SetPosition(destination);
		return true;
	}

	internal static Character RiddenCreature(Player player)
	{
		if (player == null || !player.IsAttached())
		{
			return null;
		}
		IDoodadController doodadController = player.GetDoodadController();
		if (doodadController == null)
		{
			return null;
		}
		Component controlledComponent = doodadController.GetControlledComponent();
		if (controlledComponent == null)
		{
			return null;
		}
		return controlledComponent.GetComponentInParent<Character>();
	}

	private static bool IsFollowing(Character pet, Player player)
	{
		MonsterAI component = pet.GetComponent<MonsterAI>();
		if (component != null && (object)component.GetFollowTarget() == player.gameObject)
		{
			return true;
		}
		ZNetView component2 = pet.GetComponent<ZNetView>();
		if (component2 == null || !component2.IsValid())
		{
			return false;
		}
		string text = component2.GetZDO().GetString(ZDOVars.s_follow);
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		return text == player.GetPlayerName();
	}
}

[HarmonyPatch(typeof(TeleportWorldTrigger), "OnTriggerEnter")]
internal static class Patch_TeleportWorldTrigger_Mount
{
	private static readonly AccessTools.FieldRef<TeleportWorldTrigger, TeleportWorld> _portal = AccessTools.FieldRefAccess<TeleportWorldTrigger, TeleportWorld>("m_teleportWorld");

	private static void Postfix(TeleportWorldTrigger __instance, Collider colliderIn)
	{
		if (!PetTeleport.Enabled || colliderIn == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting())
		{
			return;
		}
		Character character = PetTeleport.RiddenCreature(localPlayer);
		if (!(character == null) && (object)colliderIn.GetComponentInParent<Character>() == character)
		{
			TeleportWorld teleportWorld = _portal(__instance);
			if (!(teleportWorld == null))
			{
				teleportWorld.Teleport(localPlayer);
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "TeleportTo")]
internal static class Patch_Player_TeleportTo_Pets
{
	private static void Postfix(Player __instance, bool __result)
	{
		if (__result)
		{
			PetTeleport.Depart(__instance);
		}
	}
}
