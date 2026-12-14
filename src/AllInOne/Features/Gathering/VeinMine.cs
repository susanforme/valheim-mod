// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class VeinMine
{
	private class Pending
	{
		public HitData Hit;

		public float Time;

		public bool Ore;
	}

	private class Job
	{
		public MonoBehaviour Rock;

		public HitData Hit;

		public readonly List<int> Areas = new List<int>();

		public int Next;

		public bool Ore;
	}

	private const float HitWindow = 3f;

	private const int PerFrame = 4;

	private static readonly Dictionary<MonoBehaviour, Pending> Hits = new Dictionary<MonoBehaviour, Pending>();

	private static readonly List<Job> Jobs = new List<Job>();

	private static AccessTools.FieldRef<MineRock5, ZNetView> _nview5;

	private static FieldInfo _areas5;

	private static FieldInfo _areaCollider5;

	private static FieldInfo _areaHealth5;

	private static AccessTools.FieldRef<MineRock, ZNetView> _nview1;

	private static AccessTools.FieldRef<MineRock, Collider[]> _areas1;

	private static bool _init;

	private static bool _broken;

	private static readonly List<MonoBehaviour> Dead = new List<MonoBehaviour>();

	private static bool Init()
	{
		if (_init)
		{
			return !_broken;
		}
		_init = true;
		try
		{
			_nview5 = AccessTools.FieldRefAccess<MineRock5, ZNetView>("m_nview");
			_areas5 = AccessTools.Field(typeof(MineRock5), "m_hitAreas");
			Type type = AccessTools.Inner(typeof(MineRock5), "HitArea");
			_areaCollider5 = AccessTools.Field(type, "m_collider");
			_areaHealth5 = AccessTools.Field(type, "m_health");
			_nview1 = AccessTools.FieldRefAccess<MineRock, ZNetView>("m_nview");
			_areas1 = AccessTools.FieldRefAccess<MineRock, Collider[]>("m_hitAreas");
			_broken = _areas5 == null || _areaCollider5 == null || _areaHealth5 == null;
		}
		catch (Exception ex)
		{
			_broken = true;
			AllInOnePlugin.Log.LogWarning("VeinMine: " + ex.Message);
		}
		return !_broken;
	}

	private static bool IsOre(DropTable drops)
	{
		if (drops == null || drops.m_drops == null)
		{
			return false;
		}
		foreach (DropTable.DropData drop in drops.m_drops)
		{
			if (!(drop.m_item == null))
			{
				string name = drop.m_item.name;
				if (name.EndsWith("Ore") || name.EndsWith("Scrap"))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool Enabled(bool ore) => Settings.Ready &&
		(ore ? AllInOnePlugin.VeinMineOre : AllInOnePlugin.VeinMineStone)?.Value == true;

	internal static bool Handles(DropTable drops) => Enabled(IsOre(drops)) && Init();

	internal static void Reset()
	{
		Hits.Clear();
		Jobs.Clear();
		Dead.Clear();
	}

	internal static void OnDamage(MonoBehaviour rock, HitData hit, DropTable drops, int minToolTier)
	{
		if (rock == null || hit == null || Player.m_localPlayer == null || hit.GetAttacker() != Player.m_localPlayer ||
			hit.m_damage.m_pickaxe <= 0f || !hit.CheckToolTier(minToolTier)) return;
		bool ore = IsOre(drops);
		if (Enabled(ore) && Init())
			Hits[rock] = new Pending { Hit = hit.Clone(), Time = Time.time, Ore = ore };
	}

	internal static void OnAreaBroken(MonoBehaviour rock, int index)
	{
		if (rock == null || !Hits.TryGetValue(rock, out var value))
		{
			return;
		}
		Hits.Remove(rock);
		if (!Enabled(value.Ore) || Time.time - value.Time > HitWindow)
		{
			return;
		}
		for (int i = 0; i < Jobs.Count; i++)
		{
			if (Jobs[i].Rock == rock)
			{
				return;
			}
		}
		Collider[] colliders = Colliders(rock);
		if (colliders == null)
		{
			return;
		}
		Vector3 from = ((index >= 0 && index < colliders.Length && colliders[index] != null) ? colliders[index].bounds.center : value.Hit.m_point);
		Job job = new Job
		{
			Rock = rock,
			Hit = value.Hit,
			Ore = value.Ore
		};
		for (int j = 0; j < colliders.Length; j++)
		{
			if (j != index && !(colliders[j] == null) && !(Health(rock, j) <= 0f))
			{
				job.Areas.Add(j);
			}
		}
		if (job.Areas.Count != 0)
		{
			job.Areas.Sort((int a, int b) => (colliders[a].bounds.center - from).sqrMagnitude.CompareTo((colliders[b].bounds.center - from).sqrMagnitude));
			Jobs.Add(job);
		}
	}

	internal static void Poll()
	{
		if (Jobs.Count == 0 && Hits.Count == 0) return;
		if (!Settings.Ready || Player.m_localPlayer == null || Player.m_localPlayer.IsDead())
		{
			Reset();
			return;
		}
		if (Hits.Count != 0) Prune();
		int remaining = PerFrame;
		for (int i = Jobs.Count - 1; i >= 0; --i)
		{
			Job job = Jobs[i];
			// Cancel disabled categories even if another job exhausted this frame's budget.
			if (!Enabled(job.Ore) || job.Rock == null)
			{
				Jobs.RemoveAt(i);
				continue;
			}
			if (remaining == 0) continue;
			var view = NView(job.Rock);
			if (view == null || !view.IsValid())
			{
				Jobs.RemoveAt(i);
				continue;
			}
			var modern = job.Rock as MineRock5;
			var areas = modern != null ? _areas5.GetValue(modern) as IList : _areas1((MineRock)job.Rock);
			while (remaining > 0 && job.Next < job.Areas.Count && view.IsValid() && Enabled(job.Ore))
			{
				int index = job.Areas[job.Next++];
				if (areas == null || index >= areas.Count || areas[index] == null) continue;
				var area = modern != null ? _areaCollider5.GetValue(areas[index]) as Collider : (Collider)areas[index];
				if (area == null) continue;
				float health = Health(job.Rock, index);
				if (health <= 0f) continue;
				var hit = HitFor(job.Rock, job.Hit, health, area);
				if (hit == null) continue;
				view.InvokeRPC(modern != null ? "RPC_Damage" : "Hit", hit, index);
				remaining--;
			}
			if (job.Next >= job.Areas.Count || !view.IsValid() || !Enabled(job.Ore))
				Jobs.RemoveAt(i);
		}
	}

	private static HitData HitFor(MonoBehaviour rock, HitData source, float health, Collider area)
	{
		HitData.DamageModifiers modifiers = ((rock is MineRock5) ? ((MineRock5)rock).m_damageModifiers : ((MineRock)rock).m_damageModifiers);
		HitData hitData = source.Clone();
		hitData.ApplyResistance(modifiers, out var _);
		float totalDamage = hitData.GetTotalDamage();
		if (totalDamage <= 0f)
		{
			return null;
		}
		HitData hitData2 = source.Clone();
		if (totalDamage < health)
		{
			hitData2.m_damage.Modify(health / totalDamage * 1.01f);
		}
		hitData2.m_point = area.bounds.center;
		hitData2.m_hitCollider = area;
		hitData2.m_radius = 0f;
		return hitData2;
	}

	private static ZNetView NView(MonoBehaviour rock)
	{
		if (rock == null)
		{
			return null;
		}
		MineRock5 mineRock = rock as MineRock5;
		if (mineRock != null)
		{
			return _nview5(mineRock);
		}
		MineRock mineRock2 = rock as MineRock;
		if (!(mineRock2 != null))
		{
			return null;
		}
		return _nview1(mineRock2);
	}

	private static Collider[] Colliders(MonoBehaviour rock)
	{
		MineRock5 mineRock = rock as MineRock5;
		if (mineRock != null)
		{
			if (!(_areas5.GetValue(mineRock) is IList list))
			{
				return null;
			}
			Collider[] array = new Collider[list.Count];
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i] != null)
				{
					array[i] = _areaCollider5.GetValue(list[i]) as Collider;
				}
			}
			return array;
		}
		MineRock mineRock2 = rock as MineRock;
		if (!(mineRock2 != null))
		{
			return null;
		}
		return _areas1(mineRock2);
	}

	private static float Health(MonoBehaviour rock, int index)
	{
		MineRock5 mineRock = rock as MineRock5;
		if (mineRock != null)
		{
			if (!(_areas5.GetValue(mineRock) is IList list) || index >= list.Count || list[index] == null)
			{
				return 0f;
			}
			return (float)_areaHealth5.GetValue(list[index]);
		}
		MineRock mineRock2 = rock as MineRock;
		if (mineRock2 == null)
		{
			return 0f;
		}
		ZNetView zNetView = _nview1(mineRock2);
		if (zNetView == null || !zNetView.IsValid())
		{
			return 0f;
		}
		return zNetView.GetZDO().GetFloat("Health" + index, mineRock2.GetHealth());
	}

	private static void Prune()
	{
		float now = Time.time;
		foreach (var hit in Hits)
			if (hit.Key == null || now - hit.Value.Time > HitWindow || !Enabled(hit.Value.Ore))
				Dead.Add(hit.Key);
		foreach (var target in Dead) Hits.Remove(target);
		Dead.Clear();
	}
}

[HarmonyPatch(typeof(MineRock5), "Damage")]
internal static class Patch_MineRock5_Damage_Vein
{
	private static void Prefix(MineRock5 __instance, HitData hit)
	{
		VeinMine.OnDamage(__instance, hit, __instance.m_dropItems, __instance.m_minToolTier);
	}
}

[HarmonyPatch(typeof(MineRock5), "RPC_SetAreaHealth")]
internal static class Patch_MineRock5_SetAreaHealth_Vein
{
	private static void Postfix(MineRock5 __instance, int index, float health)
	{
		if (health <= 0f)
		{
			VeinMine.OnAreaBroken(__instance, index);
		}
	}
}

[HarmonyPatch(typeof(MineRock), "Damage")]
internal static class Patch_MineRock_Damage_Vein
{
	private static void Prefix(MineRock __instance, HitData hit)
	{
		VeinMine.OnDamage(__instance, hit, __instance.m_dropItems, __instance.m_minToolTier);
	}
}

[HarmonyPatch(typeof(MineRock), "RPC_Hide")]
internal static class Patch_MineRock_Hide_Vein
{
	private static void Postfix(MineRock __instance, int index)
	{
		VeinMine.OnAreaBroken(__instance, index);
	}
}
