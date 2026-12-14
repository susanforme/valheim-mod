using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public sealed class TamingSkill : BaseSkill
{
	private static TamingSkill instance;
	public static TamingSkill Instance => instance ??= new TamingSkill();

	private TamingSkill() : base(SkillPairs.Taming, "tamingskill", "taming") { }

	private sealed class Receipt
	{
		internal ZDOID Id;
		internal TamingReceipt Progress;
	}

	// The same animal may be unloaded/reloaded while its ZDO survives. Pooled
	// ZDO objects may later be reused for an entirely different creature.
	private static ConditionalWeakTable<ZDO, Receipt> receipts = new();
	internal static void ResetRuntimeState() => receipts = new();

	private static float Range => SkillServices.Settings.Taming.Core
		? SkillServices.Settings.TamingInfluenceRadius.Value : 30f;

	private static bool Active => Settings.Ready && SkillRegistry.IsSkillEnabled(Instance.SkillType) &&
		!MonsterMayhemTamingCompat.OwnsTamingRuntime;

	private static Player Trainer(Tameable animal)
	{
		if (!animal || !animal.m_nview || !animal.m_nview.IsValid() || !animal.m_nview.IsOwner() ||
			animal.IsTamed() || !(animal.m_tamingTime > 0f) || !Active) return null;
		var player = Player.GetClosestPlayer(animal.transform.position, Range);
		return player && !player.IsDead() && player.m_nview && player.m_nview.IsValid() ? player : null;
	}

	private static float Progress(Tameable animal) => animal.IsTamed() ? 1f :
		Mathf.Clamp01(1f - animal.GetRemainingTime() / animal.m_tamingTime);

	// Only the animal owner adjusts the vanilla countdown. Never call
	// DecreaseRemainingTime again from a postfix: that reapplies every modifier.
	[HarmonyPatch(typeof(Tameable), "DecreaseRemainingTime")]
	private static class Speed
	{
		private static void Prefix(Tameable __instance, ref float time, bool __runOriginal)
		{
			if (!__runOriginal || !(time > 0)) return;
			var player = Trainer(__instance);
			if (!player) return;
			var settings = SkillServices.Settings;
			if (settings.Taming.Core)
			{
				float factor = Mathf.Clamp(AnimalTaming.PublishedLevel(player) * .01f * settings.TamingEffectMultiplier.Value, -1, 1);
				time /= Mathf.Clamp(1f - factor * settings.TamingTimeReductionAt100.Value, .1f, 3f);
			}
			else time *= 1f + AnimalTaming.PublishedSkillFactor(player) * (PerkConfig.AnimalTamingSpeedFactor.Value - 1f);
		}
	}

	[HarmonyPatch(typeof(Tameable), "TamingUpdate")]
	private static class Award
	{
		private static void Prefix(Tameable __instance, out (Player player, float before) __state)
		{
			var player = Trainer(__instance);
			__state = (player, player ? Progress(__instance) : 0);
		}

		private static void Postfix(Tameable __instance, (Player player, float before) __state, bool __runOriginal)
		{
			var (player, before) = __state;
			if (!__runOriginal || !player || !player.m_nview || !player.m_nview.IsValid() ||
				!__instance || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
			float after = Progress(__instance);
			if (!(after > before)) return;
			var id = __instance.m_nview.GetZDO().m_uid;
			var recipient = player.m_nview.GetZDO().GetOwner();
			if (player == Player.m_localPlayer)
			{
				Grant(__instance, player, before, after, __instance.IsTamed());
				return;
			}
			// Report the observed interval, never a caller-selected XP amount.
			if (recipient == 0) return;
			var message = NetworkProtocol.CreatePacket();
			message.Write(id);
			message.Write(before);
			message.Write(after);
			message.Write(__instance.IsTamed());
			ZRoutedRpc.instance.InvokeRoutedRPC(recipient, NetworkProtocol.Taming, message);
		}
	}

	[HarmonyPatch(typeof(Game), "Start")]
	private static class Register
	{
		private static void Postfix() => ZRoutedRpc.instance.Register<ZPackage>(NetworkProtocol.Taming, Receive);
	}

	private static void Receive(long sender, ZPackage message)
	{
		if (message == null || message.Size() != 25 || !Player.m_localPlayer || !ZNetScene.instance || !Active) return;
		message.SetPos(0);
		if (!NetworkProtocol.TryReadHeader(message)) return;
		var animal = ZNetScene.instance.FindInstance(message.ReadZDOID())?.GetComponent<Tameable>();
		if (!animal || !animal.m_nview || !animal.m_nview.IsValid() ||
			animal.m_nview.GetZDO().GetOwner() != sender) return;
		Grant(animal, Player.m_localPlayer, message.ReadSingle(), message.ReadSingle(), message.ReadBool());
	}

	private static void Grant(Tameable animal, Player player, float before, float after, bool completed)
	{
		if (!Active || !player.IsOwner() || player.IsDead() || player.IsTeleporting() ||
			!WorldAccess.Within(player.transform.position, animal.transform.position, Range)) return;
		var zdo = animal.m_nview.GetZDO();
		var receipt = receipts.GetOrCreateValue(zdo);
		if (receipt.Progress == null || receipt.Id != zdo.m_uid)
		{
			receipt.Id = zdo.m_uid;
			receipt.Progress = new TamingReceipt();
		}
		if (!receipt.Progress.Accept(before, after, completed)) return;
		if (SkillServices.Settings.Taming.Core)
		{
			var config = SkillServices.Settings;
			float amount = TamingReceipt.Amount(before, after, completed,
				config.TamingProgressXpPerFullTame.Value, config.TamingCompletionXp.Value);
			SkillXpRouter.Raise(player, Instance.SkillType, amount, "Taming progress");
		}
		else AnimalWhisper.Award(player, PerkConfig.AnimalTamingSkillGainRate.Value, "Taming tick");
	}
}
