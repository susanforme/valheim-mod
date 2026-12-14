// Adapted from blacks7ar VikingsDoSwim 1.4.2. See Modules.md.
using System;
using HarmonyLib;
using UnityEngine;
using AllInOne.Diving.Functions;
using AllInOne.Diving.Utils;

namespace AllInOne.Diving.Patches
{
	[HarmonyPatch]
	internal class CharacterPatch
	{
		[HarmonyPatch(typeof(Character), "Awake")]
		public class CharacterAwakePatch
		{
			public static void Prefix(Character __instance)
			{
				if (__instance.IsPlayer() && Settings.Ready)
				{
					__instance.m_swimDepth = 1.5f;

				}
			}
		}

		[HarmonyPatch(typeof(Character), "CustomFixedUpdate")]
		public class CharacterFixedUpdatePatch
		{
			public static void Prefix(Character __instance, ref Vector3 ___m_lookDir)
			{
				if (!Settings.Ready || __instance != Player.m_localPlayer || !Helper.IsEnvAllowed())
				{
					return;
				}
				if (!__instance.InWater())
				{
					__instance.m_swimDepth = 1.4f;
				}
				if (!GameplayWindows.AnyOpen && (Input.GetKey(DiveSettings._diveHotkey.Value) || ZInput.GetButton("JoyCrouch")) && __instance.InWater() && !__instance.IsOnGround() && __instance.IsSwimming())
				{
					if (__instance.m_swimDepth > 2.2f)
					{
						Player localPlayer = Player.m_localPlayer;
						localPlayer.m_swimSkillImproveTimer += Time.deltaTime;
						if (localPlayer.m_swimSkillImproveTimer > 1f)
						{
							localPlayer.m_swimSkillImproveTimer = 0f;
							localPlayer.RaiseSkill(Skills.SkillType.Swim);
						}
					}

					DiveSettings._CharacterSwimDepth = __instance.m_swimDepth;
					if ((double)___m_lookDir.y < -0.25)
					{
						DiveSettings._DiveAxis = 1f;
					}
					if ((double)___m_lookDir.y > 0.15)
					{
						DiveSettings._DiveAxis = 0f;
					}
					float num = ___m_lookDir.y * ___m_lookDir.y * 0.25f;
					if (num > 0.025f)
					{
						num = 0.025f;
					}
					float y = ___m_lookDir.y;
					if (y > -0.25f && y < 0.15f)
					{
						num = 0f;
					}
					y = DiveSettings._DiveAxis;
					if (y != 1f)
					{
						if (y == 0f)
						{
							if (__instance.m_swimDepth > 1.5f)
							{
								__instance.m_swimDepth -= num;
							}
							if (__instance.m_swimDepth < 1.5f)
							{
								__instance.m_swimDepth = 1.5f;
							}
						}
					}
					else
					{
						__instance.m_swimDepth += num;
					}
					if (__instance.m_swimDepth > 2.2f)
					{
						__instance.SetMoveDir(___m_lookDir);
					}
				}
				else if ((__instance.IsOnGround() || !DiveSettings._IsDiving) && !DiveSettings._RestInWater)
				{
					__instance.m_swimDepth = 1.5f;
				}
			}
		}

		[HarmonyPatch(typeof(Character), "UpdateMotion")]
		public class CharacterUpdateMotionPatch
		{
			public static void Prefix(Character __instance, ref float ___m_lastGroundTouch, ref float ___m_swimTimer)
			{
				if (Settings.Ready && __instance == Player.m_localPlayer && Helper.IsEnvAllowed())
				{
					if (__instance.m_swimDepth > 2.2f)
					{
						DiveSettings._IsDiving = true;
						DiveSettings._RestInWater = false;
						___m_lastGroundTouch = 0.3f;
						___m_swimTimer = 0f;
					}
					else
					{
						DiveSettings._IsDiving = false;
					}

				}
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Character), "UpdateSwimming")]
		public static bool UpdateSwimming_Prefix(float dt, ref Character __instance)
		{
			if (!Settings.Ready || !(__instance is Player player) || player != Player.m_localPlayer)
			{
				return true;
			}
			bool flag = player.IsOnGround();
			Vector3 position = player.transform.position;
			if (Mathf.Max(0f, player.m_maxAirAltitude - position.y) > 0.5f && player.m_onLand != null)
			{
				player.m_onLand(new Vector3(position.x, player.m_waterLevel, position.z));
			}
			player.m_maxAirAltitude = position.y;
			float skillFactor = player.m_skills.GetSkillFactor(Skills.SkillType.Swim);
			float num = (player.m_swimSpeed + (DiveSettings._maxSwimSpeed.Value - 1f) * skillFactor) * player.GetAttackSpeedFactorMovement();
			float num2 = Mathf.Lerp(1f, 1.5f, skillFactor);
			num *= num2;
			if (DiveSettings._SprintKeyHeld && player.HaveStamina() && !__instance.IsEncumbered())
			{
				num *= 2f;
			}
			if (DiveSettings._IsDiving && player.m_swimDepth > 2.2f && !__instance.IsEncumbered())
			{
				num /= 1.4f;
			}
			if (player.IsEncumbered())
			{
				num *= 0.3f;
			}
			if (player.InMinorAction())
			{
				num = 0f;
			}
			player.m_seman.ApplyStatusEffectSpeedMods(ref num, player.m_moveDir);
			Vector3 vector = player.m_moveDir * num;
			if (vector.magnitude > 0f && player.IsOnGround())
			{
				vector = Vector3.ProjectOnPlane(vector, player.m_lastGroundNormal).normalized * vector.magnitude;
			}
			player.m_currentVel = Vector3.Lerp(player.m_currentVel, vector, player.m_swimAcceleration);
			if (vector.magnitude > 0.1f)
			{
				player.AddNoise(15f);
			}
			player.AddPushbackForce(ref player.m_currentVel);
			Vector3 force = player.m_currentVel - player.m_body.linearVelocity;
			force.y = 0f;
			if (force.magnitude > 20f)
			{
				force = force.normalized * 20f;
			}
			player.m_body.AddForce(force, ForceMode.VelocityChange);
			float num3 = player.m_waterLevel - player.m_swimDepth;
			if (player.transform.position.y < num3)
			{
				float t = Mathf.Clamp01((num3 - player.transform.position.y) / 2f);
				float target = Mathf.Lerp(0f, 10f, t);
				Vector3 linearVelocity = player.m_body.linearVelocity;
				linearVelocity.y = Mathf.MoveTowards(linearVelocity.y, target, 50f * dt);
				player.m_body.linearVelocity = linearVelocity;
			}
			else
			{
				float t2 = Mathf.Clamp01((0f - (num3 - player.transform.position.y)) / 1f);
				float num4 = Mathf.Lerp(0f, 10f, t2);
				Vector3 linearVelocity2 = player.m_body.linearVelocity;
				linearVelocity2.y = Mathf.MoveTowards(linearVelocity2.y, 0f - num4, 30f * dt);
				player.m_body.linearVelocity = linearVelocity2;
			}
			float target2 = 0f;
			if (player.m_moveDir.magnitude > 0.1f || player.AlwaysRotateCamera())
			{
				float speed = player.m_swimTurnSpeed;
				player.m_seman.ApplyStatusEffectSpeedMods(ref speed, player.m_moveDir);
				target2 = player.UpdateRotation(speed, dt, smooth: true);
			}
			player.m_body.angularVelocity = Vector3.zero;
			player.UpdateEyeRotation();
			player.m_body.useGravity = true;
			Vector3 forward = player.transform.forward;
			float num5 = Vector3.Dot(player.m_currentVel, forward);
			float value = Vector3.Dot(player.m_currentVel, player.transform.right);
			float num6 = Vector3.Dot(player.m_body.linearVelocity, forward);
			player.m_currentTurnVel = Mathf.SmoothDamp(player.m_currentTurnVel, target2, ref player.m_currentTurnVelChange, 0.5f, 99f);
			player.m_zanim.SetFloat(DiveSettings._forwardSpeed, player.IsPlayer() ? num5 : num6);
			player.m_zanim.SetFloat(DiveSettings._sidewaySpeed, value);
			player.m_zanim.SetFloat(DiveSettings._turnSpeed, player.m_currentTurnVel);
			player.m_zanim.SetBool(DiveSettings._inWater, !flag);
			player.m_zanim.SetBool(DiveSettings._onGround, value: false);
			player.m_zanim.SetBool(DiveSettings._encumbered, value: false);
			player.m_zanim.SetBool(DiveSettings._flying, value: false);
			if (flag)
			{
				return false;
			}
			player.OnSwimming(vector, dt);
			return false;
		}
	}
	[HarmonyPatch]
	public class ObjectDBPatch
	{
		[HarmonyPriority(700)]
		[HarmonyPostfix]
		[HarmonyPatch(typeof(ObjectDB), "Awake")]
		public static void Awake_Postfix(ObjectDB __instance)
		{
			ItemSetup.RegisterToObjectDB();
			ItemSetup.RegisterRecipeToObjectDB();
			__instance.UpdateRegisters();
		}

		[HarmonyPriority(700)]
		[HarmonyPostfix]
		[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
		public static void CopyOtherDB_Postfix(ObjectDB __instance)
		{
			ItemSetup.RegisterToObjectDB();
			ItemSetup.RegisterRecipeToObjectDB();
			__instance.UpdateRegisters();
		}
	}
	[HarmonyPatch]
	internal class PlayerPatch
	{
		[HarmonyPatch(typeof(Player), "OnSwimming")]
		public class OnSwimmingPatch
		{
			public static bool Prefix(Vector3 targetVel, float dt, Player __instance)
			{
				if (!Settings.Ready || __instance != Player.m_localPlayer || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return true;
				float skillFactor = __instance.m_skills.GetSkillFactor(Skills.SkillType.Swim);
				bool diving = DiveSettings._IsDiving && __instance.m_swimDepth > 2.2f;
				bool resting = targetVel.sqrMagnitude <= 0.01f;
				bool oxygen = diving && ItemSetup.HasOxygen(__instance.GetSEMan());
				DiveSettings._RestInWater = false;
				if (resting && !__instance.IsEncumbered() && (!diving || oxygen))
				{
					float maxStamina = __instance.GetMaxStamina();
					float rate = __instance.m_staminaRegen *
						(1f + (1f - __instance.m_stamina / maxStamina) * __instance.m_staminaRegenTimeMultiplier);
					float multiplier = 1f;
					__instance.m_seman.ModifyStaminaRegen(ref multiplier);
					__instance.m_staminaRegenTimer -= dt;
					if (__instance.m_stamina < maxStamina && __instance.m_staminaRegenTimer <= 0f)
					{
						rate *= multiplier * Mathf.Lerp(0.3f, 0.9f, skillFactor);
						__instance.m_stamina = Mathf.Min(maxStamina, __instance.m_stamina + rate * dt);
						__instance.m_nview.GetZDO().Set("stamina", __instance.m_stamina);
					}
					DiveSettings._RestInWater = true;
				}
				else if (resting && diving && !oxygen)
				{
					__instance.UseStamina(dt * (__instance.IsEncumbered() ? 3.5f : 1.5f));
				}
				else if (!resting && !__instance.IsEncumbered())
				{
					float num5 = Mathf.Lerp(__instance.m_swimStaminaDrainMinSkill, __instance.m_swimStaminaDrainMaxSkill, skillFactor);
					if (DiveSettings._SprintKeyHeld)
					{
						num5 *= 3f;
					}
					__instance.UseStamina(dt * num5);
					__instance.m_swimSkillImproveTimer += dt;
					if (__instance.m_swimSkillImproveTimer > 1f)
					{
						__instance.m_swimSkillImproveTimer = 0f;
						__instance.RaiseSkill(Skills.SkillType.Swim);
					}
					DiveSettings._RestInWater = false;
				}
				if (__instance.HaveStamina())
				{
					return false;
				}
				__instance.m_drownDamageTimer += dt;
				if (!(__instance.m_drownDamageTimer > 1f))
				{
					return false;
				}
				__instance.m_drownDamageTimer = 0f;
				float damage = Mathf.Ceil(__instance.GetMaxHealth() / 20f);
				HitData hitData = new HitData();
				hitData.m_damage.m_damage = damage;
				hitData.m_point = __instance.GetCenterPoint();
				hitData.m_dir = Vector3.down;
				hitData.m_pushForce = 10f;
				__instance.Damage(hitData);
				Transform transform = __instance.transform;
				Vector3 position = transform.position;
				position.y = __instance.m_waterLevel;
				__instance.m_drownEffects.Create(position, transform.rotation);
				return false;
			}
		}

		[HarmonyPatch(typeof(Player), "Update")]
		public class PlayerUpdatePatch
		{
			public static void Prefix(Player __instance)
			{
				if (!Settings.Ready || !Player.m_localPlayer || __instance != Player.m_localPlayer)
				{
					return;
				}
				DiveSettings._IsSwimming = __instance.IsSwimming();
				if (!DiveSettings._IsSwimming || GameplayWindows.AnyOpen) return;
				if (Input.GetKeyDown(DiveSettings._diveHotkey.Value) || ZInput.GetButtonDown("JoyCrouch"))
				{
					DiveSettings._IsDiving = true;
					DiveSettings._RestInWater = false;
				}
				if (DiveSettings._IsDiving && (Input.GetKeyDown(DiveSettings._ascendHotkey.Value) || ZInput.GetButtonDown("JoyJump")))
				{
					__instance.SetMoveDir(__instance.transform.forward);
					__instance.m_swimDepth = 1.5f;
				}
			}
		}
	}
	[HarmonyPatch]
	internal class SkillsPatch
	{
		[HarmonyPatch(typeof(Skills), "RaiseSkill")]
		public static class RaiseSkillPatch
		{
			private static void Prefix(ref Skills.SkillType skillType, ref float factor)
			{
				if (Settings.Ready && DiveSettings._enableExpMultiplier.Value == Toggle.On && skillType == Skills.SkillType.Swim)
				{
					factor *= DiveSettings._swimExpMultiplier.Value;
				}
			}

			private static void Postfix(Skills __instance, ref Skills.SkillType skillType)
			{
				if (!Settings.Ready || DiveSettings._enableExpMultiplier.Value != Toggle.On || DiveSettings._displayExpGained.Value != Toggle.On || skillType != Skills.SkillType.Swim)
				{
					return;
				}
				try
				{
					if (__instance.GetSkillLevel(Skills.SkillType.Swim) < 100f)
					{
						Skills.Skill skill = __instance.GetSkill(Skills.SkillType.Swim);
						float value = skill.m_accumulator / (skill.GetNextLevelRequirement() / 100f);
						__instance.m_player.Message(MessageHud.MessageType.TopLeft, Loc.T("DivePatches.Level", new object[5]
						{
							skill.m_level.tFloat(0),
							skill.m_info.m_skill.ToString(),
							skill.m_accumulator.tFloat(2),
							skill.GetNextLevelRequirement().tFloat(2),
							value.tFloat(2)
						}), 0, skill.m_info.m_icon);
					}
					else
					{
						__instance.GetSkillLevel(Skills.SkillType.Swim);
						_ = 100f;
					}
				}
				catch
				{
				}
			}
		}
	}
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	public class ZNetScenePatch
	{
		public static void Postfix()
		{
			ItemSetup.RegisterToZNetScene();
			ItemSetup.Refresh();
		}
	}
}
