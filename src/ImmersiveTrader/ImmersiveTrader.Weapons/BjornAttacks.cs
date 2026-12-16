using System;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal static class BjornAttacks
{
	private static readonly int Mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv", "vehicle");

	private static readonly int AimMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "vehicle");

	private static readonly RaycastHit[] Hits = new RaycastHit[24];

	private static readonly RaycastHit[] AimHits = new RaycastHit[24];

	private static readonly AccessTools.FieldRef<Character, Rigidbody> Body = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");

	internal static void Do(BjornStaff.Variant v, Humanoid owner, ItemDrop.ItemData weapon)
	{
		BjornPendulum pendulum = BjornPendulum.Of(owner);
		if (v.Kind == "wisp")
		{
			Wisp(owner, weapon);
		}
		else
		{
			Throw(owner, weapon, pendulum);
		}
	}

	private static HitData Hit(Humanoid owner, ItemDrop.ItemData weapon, float push, Func<HitData.DamageTypes, HitData.DamageTypes> pick)
	{
		HitData hitData = new HitData();
		hitData.m_toolTier = (short)weapon.m_shared.m_toolTier;
		hitData.m_backstabBonus = weapon.m_shared.m_backstabBonus;
		hitData.m_skillLevel = owner.GetSkillLevel(weapon.m_shared.m_skillType);
		hitData.m_itemLevel = (short)weapon.m_quality;
		hitData.m_itemWorldLevel = (byte)weapon.m_worldLevel;
		hitData.m_blockable = false;
		hitData.m_dodgeable = false;
		hitData.m_skill = weapon.m_shared.m_skillType;
		hitData.m_skillRaiseAmount = 1f;
		hitData.SetAttacker(owner);
		hitData.m_hitType = (HitData.HitType)((!(owner is Player)) ? 1u : 2u);
		float randomSkillFactor = owner.GetRandomSkillFactor(weapon.m_shared.m_skillType);
		hitData.m_damage = pick(weapon.GetDamage());
		hitData.m_damage.Modify(randomSkillFactor);
		hitData.m_pushForce = push * randomSkillFactor;
		owner.GetSEMan().ModifyAttack(weapon.m_shared.m_skillType, ref hitData);
		return hitData;
	}

	private static Func<HitData.DamageTypes, HitData.DamageTypes> Share(float k)
	{
		return (HitData.DamageTypes d) => new HitData.DamageTypes
		{
			m_spirit = d.m_spirit * k,
			m_poison = d.m_poison * k
		};
	}

	private static Func<HitData.DamageTypes, HitData.DamageTypes> Spirit(float k)
	{
		return (HitData.DamageTypes d) => new HitData.DamageTypes
		{
			m_spirit = d.m_spirit * k,
			m_lightning = d.m_lightning * k
		};
	}

	private static GameObject Spawn(string prefabName, Vector3 at, Quaternion rotation, Humanoid owner, ItemDrop.ItemData weapon, HitData hit)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Bjorn staff: the prefab " + prefabName + " is not in the scene.");
			return null;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, at, rotation);
		gameObject2.GetComponent<IProjectile>()?.Setup(owner, Vector3.zero, 0f, hit, weapon, null);
		return gameObject2;
	}

	private static float GroundY(Vector3 p)
	{
		float height = 0f;
		if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(p, out height))
		{
			return height;
		}
		return p.y;
	}

	internal static void Face(Humanoid owner)
	{
		owner.transform.rotation = owner.GetLookYaw();
		Rigidbody rigidbody = Body(owner);
		if (rigidbody != null)
		{
			rigidbody.rotation = owner.transform.rotation;
		}
	}

	internal static Vector3 AimPoint(Humanoid owner)
	{
		Vector3 lookDir = owner.GetLookDir();
		Vector3 vector = ((GameCamera.instance != null && owner == Player.m_localPlayer) ? GameCamera.instance.transform.position : owner.GetEyePoint());
		int num = Physics.RaycastNonAlloc(vector, lookDir, AimHits, 60f, AimMask, QueryTriggerInteraction.Ignore);
		float num2 = 60f;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = AimHits[i];
			if (!(raycastHit.collider == null) && !raycastHit.collider.transform.IsChildOf(owner.transform) && !(raycastHit.distance < 0.3f) && raycastHit.distance < num2)
			{
				num2 = raycastHit.distance;
			}
		}
		return vector + lookDir * num2;
	}

	internal static Vector3 AimDir(Humanoid owner, Vector3 from)
	{
		Vector3 lookDir = owner.GetLookDir();
		Vector3 vector = AimPoint(owner) - from;
		if (vector.magnitude < 1.5f)
		{
			return lookDir;
		}
		vector.Normalize();
		if (!(Vector3.Dot(vector, lookDir) < 0.6f))
		{
			return vector;
		}
		return lookDir;
	}

	private static Vector3 Muzzle(Humanoid owner)
	{
		Vector3 lookDir = owner.GetLookDir();
		lookDir.y = 0f;
		lookDir = ((lookDir.sqrMagnitude > 0.01f) ? lookDir.normalized : owner.transform.forward);
		return owner.transform.position + Vector3.up * 1.35f + lookDir * 0.7f;
	}

	private static void Wisp(Humanoid owner, ItemDrop.ItemData weapon)
	{
		Vector3 vector = Muzzle(owner);
		Vector3 vector2 = AimDir(owner, vector);
		Launch("IT_BjornWisp", vector, vector2, 9f, owner, weapon, 0, 0.35f);
		Plugin.Log.LogInfo("Wispcaller: a ball leaves for " + ((object)(vector + vector2 * 12f)).ToString() + " (aimed " + vector2.ToString("0.00") + ").");
	}

	private static GameObject Launch(string prefabName, Vector3 at, Vector3 dir, float speed, Humanoid owner, ItemDrop.ItemData weapon, int generation, float directShare)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Wispcaller: the prefab " + prefabName + " is not in the scene.");
			return null;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, at, Quaternion.LookRotation(dir));
		HitData hitData = Hit(owner, weapon, (generation > 0) ? 10f : 18f, Share(directShare));
		BjornWispEnd component = gameObject2.GetComponent<BjornWispEnd>();
		if (component != null)
		{
			component.Owner = owner;
			component.Weapon = weapon;
			component.Generation = generation;
			component.Direction = dir;
		}
		gameObject2.GetComponent<IProjectile>()?.Setup(owner, dir * speed, 0f, hitData, weapon, null);
		return gameObject2;
	}

	private static void Shrink(GameObject go, float size, float seconds)
	{
		if (go == null)
		{
			return;
		}
		Aoe component = go.GetComponent<Aoe>();
		if (component != null)
		{
			component.m_radius *= size;
			if (seconds > 0f)
			{
				component.m_ttl = seconds;
			}
		}
		BjornGroundFx component2 = go.GetComponent<BjornGroundFx>();
		if (component2 != null)
		{
			component2.Scale = size;
		}
	}

	internal static void Bang(Humanoid owner, ItemDrop.ItemData weapon, Vector3 point, int generation, Vector3 incoming, Vector3 normal, bool struckCharacter)
	{
		if (!(owner == null) && weapon != null)
		{
			bool flag = generation > 0;
			float size = (flag ? 0.35f : 1f);
			HitData hitData = Hit(owner, weapon, flag ? 22f : 36f, Share(flag ? 0.3f : 0.5f));
			hitData.m_point = point;
			Shrink(Spawn("IT_BjornWispBang", point, Quaternion.identity, owner, weapon, hitData), size, 0f);
			Plugin.Log.LogInfo("Wispcaller: " + (flag ? "a piece" : "the ball") + " ends at " + point.ToString() + " (spirit " + hitData.m_damage.m_spirit.ToString("0") + ", poison " + hitData.m_damage.m_poison.ToString("0") + ").");
			if (!flag)
			{
				Cloud(owner, weapon, point);
			}
		}
	}

	private static void Cloud(Humanoid owner, ItemDrop.ItemData weapon, Vector3 point)
	{
		Vector3 vector = point;
		vector.y = GroundY(point) + 0.1f;
		HitData hitData = Hit(owner, weapon, 0f, (HitData.DamageTypes d) => new HitData.DamageTypes
		{
			m_poison = d.m_poison * 0.3f
		});
		hitData.m_point = vector;
		Spawn("IT_BjornGreenFire", vector, Quaternion.identity, owner, weapon, hitData);
		Plugin.Log.LogInfo("Wispcaller: the gas cloud settles at " + vector.ToString() + " (poison " + hitData.m_damage.m_poison.ToString("0") + " a second).");
	}

	private static void Split(Humanoid owner, ItemDrop.ItemData weapon, Vector3 point, Vector3 incoming, Vector3 normal, bool struckCharacter)
	{
		float num = UnityEngine.Random.value * (MathF.PI * 2f);
		Vector3 at = point + Vector3.up * 0.35f;
		for (int i = 0; i < 8; i++)
		{
			float num2 = 3f * Mathf.Sqrt(((float)i + 0.5f) / 8f);
			float f = num + (float)i * 2.39996f;
			Vector3 p = new Vector3(point.x + Mathf.Cos(f) * num2, 0f, point.z + Mathf.Sin(f) * num2);
			p.y = GroundY(p);
			float num3 = UnityEngine.Random.Range(0.6f, 0.9f);
			Vector3 vector = new Vector3(p.x - at.x, 0f, p.z - at.z) / num3;
			float num4 = (p.y - at.y + 7f * num3 * num3) / num3;
			Vector3 vector2 = vector + Vector3.up * num4;
			Launch("IT_BjornWispPiece", at, vector2.normalized, vector2.magnitude, owner, weapon, 1, 0.1f);
		}
	}

	private static void Jump(Humanoid owner, ItemDrop.ItemData weapon, Vector3 from, Character struck)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("fx_chainlightning_spread") : null);
		foreach (Character item in (from c in Character.GetAllCharacters()
			where c != null && !c.IsDead() && c != owner && c != struck && BaseAI.IsEnemy(owner, c) && (c.GetCenterPoint() - @from).sqrMagnitude < 49f
			orderby (c.GetCenterPoint() - @from).sqrMagnitude
			select c).Take(2).ToList())
		{
			Vector3 centerPoint = item.GetCenterPoint();
			Vector3 vector = centerPoint - from;
			float magnitude = vector.magnitude;
			HitData hitData = Hit(owner, weapon, 30f, Spirit(0.4f));
			hitData.m_point = centerPoint;
			hitData.m_dir = ((magnitude > 0.01f) ? (vector / magnitude) : owner.transform.forward);
			item.Damage(hitData);
			if (gameObject != null && magnitude > 0.1f)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, from + Vector3.up * 0.2f, Quaternion.LookRotation(hitData.m_dir));
				gameObject2.transform.localScale = Vector3.one * magnitude;
				string[] array = new string[2] { "Lightning/smoke", "Lightning/Sparks" };
				foreach (string n in array)
				{
					Transform transform = gameObject2.transform.Find(n);
					if (transform != null)
					{
						UnityEngine.Object.Destroy(transform.gameObject);
					}
				}
			}
			Plugin.Log.LogInfo("Tethered Storm: the lightning jumps to " + item.name + " (" + magnitude.ToString("0.0") + " m).");
		}
	}

	private static void Throw(Humanoid owner, ItemDrop.ItemData weapon, BjornPendulum pendulum)
	{
		if (pendulum == null || pendulum.Throwing)
		{
			return;
		}
		Vector3 trophyPosition = pendulum.TrophyPosition;
		Vector3 dir = AimDir(owner, trophyPosition);
		bool done = false;
		Action<Vector3, Character, Vector3, Collider> strike = (Vector3 point, Character foe, Vector3 direction, Collider collider) =>
		{
			done = true;
			string text = "";
			if (foe != null)
			{
				HitData hitData = Hit(owner, weapon, 110f, Spirit(0.75f));
				hitData.m_point = point;
				hitData.m_dir = direction;
				hitData.m_hitCollider = collider;
				foe.Damage(hitData);
				text = " (spirit " + hitData.m_damage.m_spirit.ToString("0") + ", lightning " + hitData.m_damage.m_lightning.ToString("0") + ")";
			}
			HitData hitData2 = Hit(owner, weapon, 95f, Spirit(0.5f));
			hitData2.m_point = point;
			Spawn("IT_BjornStormBang", point, Quaternion.identity, owner, weapon, hitData2);
			Jump(owner, weapon, point, foe);
			ManualLogSource manualLogSource = Plugin.Log;
			string[] array = new string[8]
			{
				"Tethered Storm: the skull ends at ",
				(foe != null) ? foe.name : "the ground or the air",
				" at ",
				null,
				null,
				null,
				null,
				null
			};
			array[3] = ((object)point).ToString();
			array[4] = text;
			array[5] = " (explosion spirit ";
			array[6] = hitData2.m_damage.m_spirit.ToString("0") + ", lightning " + hitData2.m_damage.m_lightning.ToString("0");
			array[7] = ").";
			manualLogSource.LogInfo(string.Concat(array));
		};
		pendulum.ThrowStep = (Vector3 a, Vector3 b) =>
		{
			if (done)
			{
				return true;
			}
			Vector3 vector = b - a;
			float magnitude = vector.magnitude;
			if (magnitude < 0.0001f)
			{
				return false;
			}
			int num = Physics.SphereCastNonAlloc(a, 0.4f, vector / magnitude, Hits, magnitude, Mask, QueryTriggerInteraction.Ignore);
			RaycastHit raycastHit = default;
			bool flag = false;
			Character arg = null;
			for (int i = 0; i < num; i++)
			{
				RaycastHit raycastHit2 = Hits[i];
				if (!(raycastHit2.collider == null) && !raycastHit2.collider.transform.IsChildOf(owner.transform))
				{
					GameObject gameObject = Projectile.FindHitObject(raycastHit2.collider);
					if (!(gameObject == null) && !(gameObject == owner.gameObject))
					{
						Character component = gameObject.GetComponent<Character>();
						if ((!(component != null) || BaseAI.IsEnemy(owner, component)) && (!(component == null) || !(raycastHit2.collider.GetComponentInParent<Piece>() != null)) && (!flag || raycastHit2.distance < raycastHit.distance))
						{
							raycastHit = raycastHit2;
							flag = true;
							arg = component;
						}
					}
				}
			}
			if (!flag)
			{
				return false;
			}
			Vector3 arg2 = ((raycastHit.point == Vector3.zero) ? b : raycastHit.point);
			strike(arg2, arg, vector / magnitude, raycastHit.collider);
			return true;
		};
		pendulum.ThrowBack = (Vector3 end) =>
		{
			if (!done)
			{
				strike(end, null, dir, null);
			}
		};
		pendulum.Throw(dir, 14f);
	}
}
