// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PassThroughTamed
{
	private const float CheckEvery = 0.5f;

	private static float _next;

	private static readonly AccessTools.FieldRef<Character, CapsuleCollider> _collider = AccessTools.FieldRefAccess<Character, CapsuleCollider>("m_collider");

	private static readonly FieldInfo _vagons = AccessTools.Field(typeof(Vagon), "m_instances");

	private static readonly Dictionary<Character, Collider[]> Bodies = new Dictionary<Character, Collider[]>();

	private static readonly HashSet<Character> Ignored = new HashSet<Character>();

	private static readonly List<Character> Scratch = new List<Character>();

	private static readonly Collider[] None = new Collider[0];

	private static readonly List<Collider> Mine = new List<Collider>();

	private static Collider _capsule;

	private static Vagon _cart;

	internal static void Poll()
	{
		bool num = Settings.Ready && AllInOnePlugin.PassThroughTamed != null && AllInOnePlugin.PassThroughTamed.Value;
		Player localPlayer = Player.m_localPlayer;
		Collider collider = ((localPlayer != null) ? _collider(localPlayer) : null);
		if (!num || collider == null)
		{
			RestoreAll();
			_capsule = null;
			_cart = null;
		}
		else
		{
			if (Time.time < _next && collider == _capsule)
			{
				return;
			}
			_next = Time.time + 0.5f;
			Vagon vagon = PulledCart(localPlayer);
			if (collider != _capsule || vagon != _cart)
			{
				RestoreAll();
				_capsule = collider;
				_cart = vagon;
				Mine.Add(collider);
				if (vagon != null)
				{
					Collider[] componentsInChildren = vagon.GetComponentsInChildren<Collider>(includeInactive: true);
					foreach (Collider collider2 in componentsInChildren)
					{
						if (collider2 != null && !collider2.isTrigger)
						{
							Mine.Add(collider2);
						}
					}
				}
			}
			Scratch.Clear();
			foreach (Character item in Ignored)
			{
				if (item == null || !item.IsTamed())
				{
					Scratch.Add(item);
				}
			}
			for (int j = 0; j < Scratch.Count; j++)
			{
				Set(Scratch[j], ignore: false);
				Ignored.Remove(Scratch[j]);
				if (Scratch[j] == null)
				{
					Bodies.Remove(Scratch[j]);
				}
			}
			List<Character> allCharacters = Character.GetAllCharacters();
			for (int k = 0; k < allCharacters.Count; k++)
			{
				Character character = allCharacters[k];
				if (!(character == null) && !character.IsPlayer() && character.IsTamed() && Set(character, ignore: true))
				{
					Ignored.Add(character);
				}
			}
		}
	}

	private static Vagon PulledCart(Player p)
	{
		List<Vagon> list = ((_vagons != null) ? (_vagons.GetValue(null) as List<Vagon>) : null);
		if (list == null)
		{
			return null;
		}
		for (int i = 0; i < list.Count; i++)
		{
			try
			{
				if (list[i] != null && list[i].IsAttached(p))
				{
					return list[i];
				}
			}
			catch (NullReferenceException)
			{
			}
		}
		return null;
	}

	private static bool Set(Character c, bool ignore)
	{
		if (Mine.Count == 0)
		{
			return false;
		}
		if (!Bodies.TryGetValue(c, out var value))
		{
			if (c == null)
			{
				return false;
			}
			value = None;
			if (c.GetComponent<BaseAI>() != null)
			{
				List<Collider> list = new List<Collider>();
				Collider[] componentsInChildren = c.GetComponentsInChildren<Collider>(includeInactive: true);
				foreach (Collider collider in componentsInChildren)
				{
					if (collider != null && !collider.isTrigger)
					{
						list.Add(collider);
					}
				}
				value = list.ToArray();
			}
			Bodies[c] = value;
		}
		if (value.Length == 0)
		{
			return false;
		}
		for (int j = 0; j < Mine.Count; j++)
		{
			if (Mine[j] == null)
			{
				continue;
			}
			// Read the live pair each pass. Reactivation or another plugin may
			// have restored collisions since the previous check.
			var mine = Mine[j];
			for (int k = 0; k < value.Length; k++)
			{
				var body = value[k];
				if (body && (!ignore || !CommunityPatch.Client.BaseCompatibility.ReadPairs || !Physics.GetIgnoreCollision(mine, body)))
					Physics.IgnoreCollision(mine, body, ignore);
			}
		}
		return true;
	}

	private static void RestoreAll()
	{
		foreach (Character item in Ignored)
		{
			Set(item, ignore: false);
		}
		Ignored.Clear();
		Bodies.Clear();
		Mine.Clear();
	}
}
