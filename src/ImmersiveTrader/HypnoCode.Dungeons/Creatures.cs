using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Creatures
{
	internal static readonly Dictionary<string, CreatureEntry> Registered = new Dictionary<string, CreatureEntry>();

	internal static readonly List<GameObject> ItemPrefabs = new List<GameObject>();

	private static readonly Dictionary<string, AssetBundle> bundles = new Dictionary<string, AssetBundle>();

	private const string EmbeddedPrefix = "ImmersiveTrader.Dungeons.assets.cr_";

	private static readonly HashSet<AssetBundle> owned = new HashSet<AssetBundle>();

	private static readonly Dictionary<string, AssetBundle> embedded = new Dictionary<string, AssetBundle>();

	internal static string ExternalDir => Host.CreaturesWhere;

	private static AssetBundle AlreadyLoaded(string name)
	{
		foreach (AssetBundle allLoadedAssetBundle in AssetBundle.GetAllLoadedAssetBundles())
		{
			if (allLoadedAssetBundle != null && string.Equals(allLoadedAssetBundle.name, name, StringComparison.OrdinalIgnoreCase))
			{
				return allLoadedAssetBundle;
			}
		}
		return null;
	}

	internal static AssetBundle Load(string name)
	{
		if (embedded.TryGetValue(name, out var value) && value != null)
		{
			return value;
		}
		using (Stream stream = typeof(Creatures).Assembly.GetManifestResourceStream("ImmersiveTrader.Dungeons.assets." + name + ".bundle"))
		{
			if (stream == null)
			{
				return null;
			}
			MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			value = AlreadyLoaded(name) ?? AssetBundle.LoadFromMemory(memoryStream.ToArray());
		}
		embedded[name] = value;
		return value;
	}

	private static IEnumerable<KeyValuePair<string, Func<AssetBundle>>> Sources()
	{
		HashSet<string> seen = new HashSet<string>();
		string externalDir = ExternalDir;
		string[] files;
		if (externalDir != null && Directory.Exists(externalDir))
		{
			files = Directory.GetFiles(externalDir, "cr_*.bundle");
			foreach (string text in files)
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text);
				string path = text;
				seen.Add(fileNameWithoutExtension);
				yield return new KeyValuePair<string, Func<AssetBundle>>(fileNameWithoutExtension + " (loose file)", () => AssetBundle.LoadFromFile(path));
			}
		}
		Assembly asm = typeof(Creatures).Assembly;
		files = asm.GetManifestResourceNames();
		foreach (string text2 in files)
		{
			if (!text2.StartsWith("ImmersiveTrader.Dungeons.assets.cr_", StringComparison.Ordinal) || !text2.EndsWith(".bundle", StringComparison.Ordinal))
			{
				continue;
			}
			string name = text2.Substring("ImmersiveTrader.Dungeons.assets.".Length, text2.Length - "ImmersiveTrader.Dungeons.assets.".Length - ".bundle".Length);
			if (seen.Contains(name))
			{
				continue;
			}
			string r = text2;
			yield return new KeyValuePair<string, Func<AssetBundle>>(name + " (in the DLL)", () =>
			{
				using Stream stream = asm.GetManifestResourceStream(r);
				MemoryStream memoryStream = new MemoryStream();
				stream.CopyTo(memoryStream);
				return AlreadyLoaded(name) ?? AssetBundle.LoadFromMemory(memoryStream.ToArray());
			});
		}
	}

	internal static void RegisterAll(ZNetScene scene, GameObject storage)
	{
		foreach (CreatureEntry value in Registered.Values)
		{
			if (value.Prefab != null)
			{
				scene.m_prefabs.Remove(value.Prefab);
				UnityEngine.Object.Destroy(value.Prefab);
			}
		}
		Registered.Clear();
		ItemPrefabs.Clear();
		foreach (AssetBundle value2 in bundles.Values)
		{
			if (value2 != null && owned.Contains(value2))
			{
				value2.Unload(unloadAllLoadedObjects: false);
			}
		}
		owned.Clear();
		bundles.Clear();
		int num = 0;
		foreach (KeyValuePair<string, Func<AssetBundle>> item in Sources())
		{
			CreatureEntry creatureEntry = new CreatureEntry
			{
				Source = item.Key
			};
			try
			{
				HashSet<AssetBundle> hashSet = new HashSet<AssetBundle>(AssetBundle.GetAllLoadedAssetBundles());
				AssetBundle assetBundle = item.Value();
				if (assetBundle != null && !hashSet.Contains(assetBundle))
				{
					owned.Add(assetBundle);
				}
				if (assetBundle == null)
				{
					Host.Log.LogError("IT dung creatures: " + item.Key + " did not load.");
					continue;
				}
				bundles[item.Key] = assetBundle;
				creatureEntry = Build(scene, storage, assetBundle, item.Key);
			}
			catch (Exception ex)
			{
				Host.Log.LogError("IT dung creatures: " + item.Key + ": " + ex);
				continue;
			}
			if (creatureEntry != null)
			{
				Registered[(creatureEntry.Def != null) ? creatureEntry.Def.ID : item.Key] = creatureEntry;
				if (creatureEntry.Prefab != null)
				{
					num++;
				}
			}
		}
		Items.AddCog(ObjectDB.instance);
		Host.Log.LogInfo("IT dung creatures: " + num + " registered (" + string.Join(", ", (from x in Registered.Values
			where x.Prefab != null
			select x.Def.ID).ToArray()) + "), " + Enumerable.Count(Registered.Values, (CreatureEntry x) => x.Prefab == null) + " blocked by the validator.");
	}

	private static CreatureEntry Build(ZNetScene scene, GameObject storage, AssetBundle bundle, string source)
	{
		CreatureEntry creatureEntry = new CreatureEntry
		{
			Source = source
		};
		TextAsset[] source2 = bundle.LoadAllAssets<TextAsset>();
		TextAsset textAsset = source2.FirstOrDefault((TextAsset t) => t.name == "creature");
		if (textAsset == null)
		{
			Host.Log.LogError("IT dung creatures: " + source + " has no creature data.");
			return null;
		}
		CreatureDef creatureDef = JsonConvert.DeserializeObject<CreatureDef>(textAsset.text);
		string bundleId = creatureDef.ID;
		creatureDef.ID = Host.Id(creatureDef.ID);
		creatureEntry.Def = creatureDef;
		Host.Log.LogInfo("IT dung creatures: " + source + " data read: " + creatureDef.ID + ", Body " + ((creatureDef.Body != null) ? (creatureDef.Body.Height + " x " + creatureDef.Body.Radius) : "NULL") + ", Stats " + ((creatureDef.Stats != null) ? ("HP " + creatureDef.Stats.Health) : "NULL") + ", AI " + ((creatureDef.AI != null) ? ("view " + creatureDef.AI.ViewRange) : "NULL") + ", Visual " + ((creatureDef.Visual != null) ? ("scale " + creatureDef.Visual.Scale) : "NULL") + ", " + ((creatureDef.Attacks != null) ? creatureDef.Attacks.Length : (-1)) + " attack(s), " + ((creatureDef.Drops != null) ? creatureDef.Drops.Length : (-1)) + " drop(s). Text: " + textAsset.text.Substring(0, Mathf.Min(120, textAsset.text.Length)).Replace("\r", " ").Replace("\n", " "));
		foreach (TextAsset item in source2.Where((TextAsset t) => t.name.StartsWith("attack.", StringComparison.Ordinal)))
		{
			creatureEntry.Attacks.Add(JsonConvert.DeserializeObject<AttackDef>(item.text));
		}
		bool flag = creatureDef.Rig != null && creatureDef.Rig.Mode == "DonorSkeleton";
		GameObject gameObject = (flag ? null : bundle.LoadAllAssets<GameObject>().FirstOrDefault((GameObject g) => g.name == bundleId + "_Visual"));
		List<string> problems = creatureEntry.Problems;
		GameObject prefab = scene.GetPrefab(creatureDef.Template);
		if (gameObject == null && !flag)
		{
			problems.Add("Missing visual prefab ('" + creatureDef.ID + "_Visual') in the bundle");
		}
		GameObject gameObject2 = bundle.LoadAllAssets<GameObject>().FirstOrDefault((GameObject g) => g.name == bundleId + "_Ragdoll");
		if (gameObject2 == null)
		{
			problems.Add("Missing ragdoll prefab ('" + creatureDef.ID + "_Ragdoll') in the bundle");
		}
		if (prefab == null)
		{
			problems.Add("Missing donor prefab '" + creatureDef.Template + "'");
		}
		else
		{
			if (prefab.GetComponent<Character>() == null)
			{
				problems.Add("Missing Character on the donor");
			}
			if (prefab.GetComponent<MonsterAI>() == null)
			{
				problems.Add("Missing AI: the donor has no MonsterAI");
			}
			if (prefab.GetComponent<Humanoid>() == null)
			{
				problems.Add("Missing Humanoid on the donor (attacks are items)");
			}
			if (prefab.GetComponent<ZNetView>() == null)
			{
				problems.Add("Missing ZNetView on the donor");
			}
			if (prefab.GetComponent<CapsuleCollider>() == null)
			{
				problems.Add("Missing collider on the donor");
			}
		}
		if (creatureDef.Attacks != null && creatureEntry.Attacks.Count != creatureDef.Attacks.Length)
		{
			problems.Add("the bundle holds " + creatureEntry.Attacks.Count + " attack definitions, the creature names " + creatureDef.Attacks.Length);
		}
		if (flag)
		{
			if (SkinData.Load(creatureDef.Rig.Skin) == null)
			{
				problems.Add("Missing skin: " + creatureDef.Rig.Skin + ".skin is not in the DLL (the model is not fitted to the donor's skeleton)");
			}
			if (creatureDef.Animations == null || creatureDef.Animations.Source != "Donor")
			{
				problems.Add("Animations.Source must be Donor for a Rig of Mode DonorSkeleton");
			}
			foreach (KeyValuePair<string, string> item2 in (creatureDef.Animations != null && creatureDef.Animations.Overrides != null) ? creatureDef.Animations.Overrides : new Dictionary<string, string>())
			{
				if (bundle.LoadAsset<AnimationClip>(item2.Value) == null)
				{
					problems.Add("Missing animation: the bundle has no clip '" + item2.Value + "' (it replaces the donor's '" + item2.Key + "')");
				}
			}
			foreach (AttackDef attack in creatureEntry.Attacks)
			{
				if (!(attack.Source == "Donor"))
				{
					AnimationClip animationClip = bundle.LoadAsset<AnimationClip>(attack.Clip);
					if (animationClip == null)
					{
						problems.Add("Missing attack animation: the bundle has no clip '" + attack.Clip + "' (attack " + attack.Name + ")");
					}
					else if (NeedsEvent(attack.Type) && !animationClip.events.Any((AnimationEvent e) => e.functionName == "OnAttackTrigger"))
					{
						problems.Add("Missing animation event: OnAttackTrigger in clip '" + attack.Clip + "' (attack " + attack.Name + ")");
					}
					else if (IsSkill(attack.Type) && !animationClip.events.Any((AnimationEvent e) => e.functionName == "TdSkill"))
					{
						problems.Add("Missing animation event: TdSkill in clip '" + attack.Clip + "' (skill " + attack.Name + ")");
					}
					if (IsSkill(attack.Type) && !string.IsNullOrEmpty(attack.ClipIn) && bundle.LoadAsset<AnimationClip>(attack.ClipIn) == null)
					{
						problems.Add("Missing attack animation: the bundle has no clip '" + attack.ClipIn + "' (skill " + attack.Name + ")");
					}
				}
			}
		}
		if (!flag && creatureEntry.Attacks.Any((AttackDef attackDef) => IsSkill(attackDef.Type) && attackDef.Type != "Ram" && attackDef.Type != "Storm" && attackDef.Type != "Shards"))
		{
			problems.Add("Leap, Charge and Combo are played through a donor skeleton's states: they need a Rig of Mode DonorSkeleton (a Ram, a Storm and Shards have a state of their own)");
		}
		if (problems.Count > 0)
		{
			return Blocked(creatureEntry);
		}
		GameObject gameObject3 = (flag ? null : UnityEngine.Object.Instantiate(gameObject));
		if (gameObject3 != null)
		{
			try
			{
				Animator component = gameObject3.GetComponent<Animator>();
				if (component == null)
				{
					problems.Add("Missing Animator");
				}
				else if (component.runtimeAnimatorController == null)
				{
					problems.Add("Missing Controller");
				}
				else
				{
					HashSet<string> hashSet = new HashSet<string>(from p in component.parameters
						where p.type == AnimatorControllerParameterType.Trigger
						select p.name);
					AnimationClip[] animationClips = component.runtimeAnimatorController.animationClips;
					if (animationClips.Any((AnimationClip c) => c == null))
					{
						problems.Add("Missing animation: the controller refers to a clip that is not in the bundle");
					}
					foreach (AttackDef a in creatureEntry.Attacks)
					{
						if (!hashSet.Contains(a.Animation))
						{
							problems.Add("Missing attack animation: the Animator has no trigger '" + a.Animation + "' (attack " + a.Name + ")");
						}
						AnimationClip animationClip2 = animationClips.FirstOrDefault((AnimationClip c) => c != null && c.name == a.Clip);
						if (animationClip2 == null)
						{
							problems.Add("Missing attack animation: no clip '" + a.Clip + "' (attack " + a.Name + ")");
						}
						else if (NeedsEvent(a.Type) && !animationClip2.events.Any((AnimationEvent e) => e.functionName == "OnAttackTrigger"))
						{
							problems.Add("Missing animation event: OnAttackTrigger in clip '" + a.Clip + "' (attack " + a.Name + ")");
						}
						else if (IsSkill(a.Type) && !animationClip2.events.Any((AnimationEvent e) => e.functionName == "TdSkill"))
						{
							problems.Add("Missing animation event: TdSkill in clip '" + a.Clip + "' (skill " + a.Name + ")");
						}
					}
				}
				if (gameObject3.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).Length == 0)
				{
					problems.Add("Missing skinned mesh");
				}
				Renderer[] componentsInChildren = gameObject3.GetComponentsInChildren<Renderer>(includeInactive: true);
				foreach (Renderer renderer in componentsInChildren)
				{
					Material[] sharedMaterials = renderer.sharedMaterials;
					foreach (Material material in sharedMaterials)
					{
						if (material == null)
						{
							problems.Add("Missing material on " + renderer.name);
						}
						else if (material.mainTexture == null)
						{
							problems.Add("Missing texture on " + material.name);
						}
					}
				}
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(gameObject3);
			}
		}
		if (problems.Count > 0)
		{
			return Blocked(creatureEntry);
		}
		GameObject gameObject4 = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject4.name = creatureDef.ID;
		Material material2 = null;
		if (flag)
		{
			material2 = BrotherLook.NewMaterial(string.IsNullOrEmpty(creatureDef.Rig.Texture) ? creatureDef.Rig.Model : creatureDef.Rig.Texture);
			DonorRig donorRig = RigKit.Apply(gameObject4, creatureDef.Rig.Skin, material2, RigKit.Owned);
			if (donorRig != null)
			{
				donorRig.MotionScale = creatureDef.Rig.Scale;
				donorRig.GroundLock = true;
			}
			Animator componentInChildren = gameObject4.GetComponentInChildren<Animator>(includeInactive: true);
			if (donorRig == null || componentInChildren == null || componentInChildren.runtimeAnimatorController == null)
			{
				problems.Add("The model could not be put on the donor's skeleton (see the log: TestDung rig)");
			}
			else
			{
				RuntimeAnimatorController runtimeAnimatorController = componentInChildren.runtimeAnimatorController;
				foreach (AttackDef a2 in creatureEntry.Attacks)
				{
					if (a2.Source == "Donor")
					{
						AnimationClip animationClip3 = runtimeAnimatorController.animationClips.FirstOrDefault((AnimationClip c) => c.name == a2.Clip);
						if (animationClip3 == null)
						{
							problems.Add("Missing attack animation: the donor's controller has no clip '" + a2.Clip + "' (attack " + a2.Name + ")");
						}
						else if (!animationClip3.events.Any((AnimationEvent e) => e.functionName == "Hit" || e.functionName == "OnAttackTrigger"))
						{
							problems.Add("Missing animation event: the donor's clip '" + a2.Clip + "' has no Hit / OnAttackTrigger event (attack " + a2.Name + ")");
						}
					}
				}
				HashSet<string> hashSet2 = new HashSet<string>(runtimeAnimatorController.animationClips.Select((AnimationClip c) => c.name));
				foreach (AttackDef attack2 in creatureEntry.Attacks)
				{
					if (attack2.Replaces == null)
					{
						continue;
					}
					foreach (KeyValuePair<string, string> replace in attack2.Replaces)
					{
						AnimationClip animationClip4 = bundle.LoadAsset<AnimationClip>(replace.Value);
						if (!hashSet2.Contains(replace.Key))
						{
							problems.Add("Missing donor clip: '" + replace.Key + "' is not in the donor's controller (skill " + attack2.Name + ")");
						}
						else if (animationClip4 == null)
						{
							problems.Add("Missing animation: the bundle has no clip '" + replace.Value + "' (skill " + attack2.Name + ")");
						}
						else
						{
							creatureEntry.Clips[replace.Value] = animationClip4;
						}
					}
				}
				componentInChildren.runtimeAnimatorController = Overridden(runtimeAnimatorController, (creatureDef.Animations != null && creatureDef.Animations.Overrides != null) ? creatureDef.Animations.Overrides : new Dictionary<string, string>(), bundle, problems, creatureDef.ID);
			}
		}
		else
		{
			Transform transform = gameObject4.transform.Find("Visual");
			if (transform != null)
			{
				Renderer[] componentsInChildren = transform.GetComponentsInChildren<Renderer>(includeInactive: true);
				foreach (Renderer renderer2 in componentsInChildren)
				{
					if (renderer2 is ParticleSystemRenderer || renderer2 is LineRenderer || material2 != null)
					{
						continue;
					}
					Material[] sharedMaterials = renderer2.sharedMaterials;
					foreach (Material material3 in sharedMaterials)
					{
						if (material3 != null && material3.shader != null && material3.HasProperty("_MainTex"))
						{
							material2 = material3;
							break;
						}
					}
				}
			}
			if (transform != null)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
			GameObject gameObject5 = UnityEngine.Object.Instantiate(gameObject, gameObject4.transform, worldPositionStays: false);
			gameObject5.name = "Visual";
			gameObject5.transform.localPosition = Vector3.zero;
			gameObject5.transform.localRotation = Quaternion.identity;
			if (creatureDef.Visual != null && creatureDef.Visual.Scale > 0f)
			{
				gameObject5.transform.localScale = Vector3.one * creatureDef.Visual.Scale;
			}
			SkinnedMeshRenderer[] componentsInChildren2 = gameObject5.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren2)
			{
				Material[] sharedMaterials2 = skinnedMeshRenderer.sharedMaterials;
				for (int num3 = 0; num3 < sharedMaterials2.Length; num3++)
				{
					sharedMaterials2[num3] = GameMaterial(material2, sharedMaterials2[num3]);
				}
				skinnedMeshRenderer.sharedMaterials = sharedMaterials2;
			}
			gameObject5.AddComponent<CharacterAnimEvent>();
			if (creatureDef.HandVfx != null && creatureDef.HandVfx.Bones != null && creatureDef.HandVfx.Bones.Length != 0)
			{
				gameObject5.AddComponent<HandFlames>();
			}
		}
		List<string> list = new List<string>();
		Type[] array = new Type[3]
		{
			typeof(Procreation),
			typeof(Tameable),
			typeof(VisEquipment)
		};
		foreach (Type type in array)
		{
			Component component2 = gameObject4.GetComponent(type);
			if (component2 != null)
			{
				UnityEngine.Object.DestroyImmediate(component2);
				list.Add(type.Name);
			}
		}
		FootStep component3 = gameObject4.GetComponent<FootStep>();
		if (component3 != null && !flag)
		{
			component3.m_feet = Array.Empty<Transform>();
			component3.m_footlessFootsteps = true;
		}
		CapsuleCollider component4 = gameObject4.GetComponent<CapsuleCollider>();
		if (component4 == null)
		{
			Host.Log.LogError("IT dung creatures: " + creatureDef.ID + ": no CapsuleCollider on the copy of " + creatureDef.Template + ". Copy: " + string.Join(", ", (from x in gameObject4.GetComponents<Component>()
				select (!(x == null)) ? x.GetType().Name : "null").ToArray()) + "; donor: " + string.Join(", ", (from x in prefab.GetComponents<Component>()
				select (!(x == null)) ? x.GetType().Name : "null").ToArray()) + "; colliders in the donor's tree: " + string.Join(", ", (from x in prefab.GetComponentsInChildren<Collider>(includeInactive: true)
				select x.GetType().Name + "@" + x.name).ToArray()));
			problems.Add("Missing collider on the copy of the donor");
			UnityEngine.Object.Destroy(gameObject4);
			return Blocked(creatureEntry);
		}
		float num4 = Mathf.Max(0.01f, gameObject4.transform.lossyScale.y);
		float num5 = (flag ? creatureDef.Rig.Scale : 1f);
		if (creatureDef.Body == null)
		{
			problems.Add("Missing Body in the creature data");
			UnityEngine.Object.Destroy(gameObject4);
			return Blocked(creatureEntry);
		}
		try
		{
			component4.direction = 1;
			component4.height = creatureDef.Body.Height * num5 / num4;
			component4.radius = creatureDef.Body.Radius * num5 / num4;
			component4.center = new Vector3(0f, creatureDef.Body.Height * num5 / num4 / 2f, 0f);
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung creatures: " + creatureDef.ID + ": the capsule of the copy cannot be set (" + ex.GetType().Name + "): collider " + component4.name + " on " + component4.gameObject.name + ", enabled " + component4.enabled + ", copy active " + gameObject4.activeInHierarchy + ", own scale " + num4 + "\n" + ex);
			problems.Add("The capsule of the copy of the donor cannot be set");
			UnityEngine.Object.Destroy(gameObject4);
			return Blocked(creatureEntry);
		}
		Character component5 = gameObject4.GetComponent<Character>();
		component5.m_name = Host.T(creatureDef.Name);
		component5.m_health = creatureDef.Stats.Health;
		if (!flag)
		{
			component5.m_speed = (component5.m_walkSpeed = creatureDef.Stats.WalkSpeed);
			component5.m_runSpeed = creatureDef.Stats.RunSpeed;
		}
		else
		{
			float num6 = Mathf.Pow(num5, creatureDef.Rig.SpeedExponent);
			component5.m_speed *= num6;
			component5.m_walkSpeed *= num6;
			component5.m_runSpeed *= num6;
			Transform transform2 = gameObject4.transform.Find("EyePos");
			if (transform2 != null)
			{
				transform2.localPosition *= num5 / num4;
			}
			Host.Log.LogInfo("IT dung creatures: " + creatureDef.ID + " is " + creatureDef.Rig.Stand.ToString("0.00") + " m (the donor's body " + creatureDef.Rig.DonorStand.ToString("0.00") + " m, x" + num5.ToString("0.00") + "): capsule " + (creatureDef.Body.Height * num5).ToString("0.00") + " x " + (creatureDef.Body.Radius * num5).ToString("0.00") + " m, speeds x" + num6.ToString("0.00") + " (jog " + component5.m_speed.ToString("0.0") + ", run " + component5.m_runSpeed.ToString("0.0") + " m/s).");
		}
		try
		{
			component5.m_faction = (Character.Faction)Enum.Parse(typeof(Character.Faction), creatureDef.Stats.Faction);
		}
		catch
		{
			problems.Add("Faction '" + creatureDef.Stats.Faction + "' is not a faction of the game");
		}
		if (creatureDef.DamageMods != null)
		{
			HitData.DamageModifiers damageModifiers = default;
			foreach (KeyValuePair<string, string> damageMod in creatureDef.DamageMods)
			{
				HitData.DamageModifier damageModifier;
				try
				{
					damageModifier = (HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), damageMod.Value, ignoreCase: true);
				}
				catch
				{
					problems.Add("DamageMods " + damageMod.Key + ": '" + damageMod.Value + "' is not a damage modifier of the game");
					continue;
				}
				switch (damageMod.Key.ToLowerInvariant())
				{
				case "blunt":
					damageModifiers.m_blunt = damageModifier;
					break;
				case "slash":
					damageModifiers.m_slash = damageModifier;
					break;
				case "pierce":
					damageModifiers.m_pierce = damageModifier;
					break;
				case "chop":
					damageModifiers.m_chop = damageModifier;
					break;
				case "pickaxe":
					damageModifiers.m_pickaxe = damageModifier;
					break;
				case "fire":
					damageModifiers.m_fire = damageModifier;
					break;
				case "frost":
					damageModifiers.m_frost = damageModifier;
					break;
				case "lightning":
					damageModifiers.m_lightning = damageModifier;
					break;
				case "poison":
					damageModifiers.m_poison = damageModifier;
					break;
				case "spirit":
					damageModifiers.m_spirit = damageModifier;
					break;
				default:
					problems.Add("DamageMods: '" + damageMod.Key + "' is not a damage type");
					break;
				}
			}
			component5.m_damageModifiers = damageModifiers;
		}
		component5.m_boss = false;
		component5.m_bossEvent = "";
		component5.m_defeatSetGlobalKey = "";
		GameObject rag = null;
		EffectList.EffectData[] source3 = ((component5.m_deathEffects != null && component5.m_deathEffects.m_effectPrefabs != null) ? component5.m_deathEffects.m_effectPrefabs : new EffectList.EffectData[0]);
		EffectList.EffectData effectData = source3.FirstOrDefault((EffectList.EffectData e) => e != null && e.m_prefab != null && e.m_prefab.GetComponent<Ragdoll>() != null);
		GameObject gameObject6 = ((!string.IsNullOrEmpty(creatureDef.RagdollTemplate)) ? scene.GetPrefab(creatureDef.RagdollTemplate) : null);
		bool flag2 = gameObject6 != null && gameObject6.GetComponent<Ragdoll>() != null;
		if (!string.IsNullOrEmpty(creatureDef.RagdollTemplate) && !flag2)
		{
			problems.Add("Missing ragdoll: RagdollTemplate '" + creatureDef.RagdollTemplate + "' is not a ragdoll");
		}
		else if (!flag2 && effectData == null)
		{
			problems.Add("Missing ragdoll: the donor has no ragdoll among its death effects and creature.json names no RagdollTemplate");
		}
		else
		{
			GameObject gameObject7 = (flag2 ? gameObject6 : effectData.m_prefab);
			CharacterJoint componentInChildren2 = gameObject7.GetComponentInChildren<CharacterJoint>(includeInactive: true);
			int layer = ((componentInChildren2 != null) ? componentInChildren2.gameObject.layer : gameObject7.layer);
			rag = UnityEngine.Object.Instantiate(gameObject7, storage.transform, worldPositionStays: false);
			rag.name = creatureDef.ID + "_ragdoll";
			foreach (Transform item3 in rag.transform.Cast<Transform>().ToList())
			{
				UnityEngine.Object.DestroyImmediate(item3.gameObject);
			}
			foreach (Component item4 in rag.GetComponents<Component>().ToList())
			{
				if (item4 != null && !(item4 is Transform) && !(item4 is ZNetView) && !(item4 is Ragdoll))
				{
					UnityEngine.Object.DestroyImmediate(item4);
				}
			}
			GameObject gameObject8 = UnityEngine.Object.Instantiate(gameObject2, rag.transform, worldPositionStays: false);
			gameObject8.name = "Visual";
			gameObject8.transform.localPosition = Vector3.zero;
			gameObject8.transform.localRotation = Quaternion.identity;
			if (creatureDef.Visual != null && creatureDef.Visual.Scale > 0f)
			{
				gameObject8.transform.localScale = Vector3.one * creatureDef.Visual.Scale;
			}
			Collider[] componentsInChildren3 = gameObject8.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int num = 0; num < componentsInChildren3.Length; num++)
			{
				componentsInChildren3[num].gameObject.layer = layer;
			}
			SkinnedMeshRenderer[] componentsInChildren2 = gameObject8.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in componentsInChildren2)
			{
				Material[] sharedMaterials3 = skinnedMeshRenderer2.sharedMaterials;
				for (int num7 = 0; num7 < sharedMaterials3.Length; num7++)
				{
					sharedMaterials3[num7] = GameMaterial(material2, sharedMaterials3[num7]);
				}
				skinnedMeshRenderer2.sharedMaterials = sharedMaterials3;
			}
			rag.GetComponent<Ragdoll>().m_mainModel = gameObject8.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true);
			MethodInfo copy = AccessTools.Method(typeof(object), "MemberwiseClone");
			bool keepDonorEntry = effectData != null && !flag2;
			List<EffectList.EffectData> list2 = (from e in source3.Where((EffectList.EffectData e) => e != null && e.m_prefab != null).Select((EffectList.EffectData e) =>
				{
					if (e.m_prefab.GetComponent<Ragdoll>() == null)
					{
						return e;
					}
					if (keepDonorEntry)
					{
						EffectList.EffectData effectData2 = (EffectList.EffectData)copy.Invoke(e, null);
						effectData2.m_prefab = rag;
						effectData2.m_enabled = true;
						return effectData2;
					}
					return (EffectList.EffectData)null;
				})
				where e != null
				select e).ToList();
			if (creatureDef.Effects != null && creatureDef.Effects.Death != null && creatureDef.Effects.Death.Length != 0)
			{
				list2 = Effects(scene, creatureDef.Effects.Death, problems, "Effects.Death").m_effectPrefabs.ToList();
				keepDonorEntry = false;
			}
			if (!keepDonorEntry)
			{
				list2.Add(new EffectList.EffectData
				{
					m_prefab = rag,
					m_enabled = true,
					m_variant = -1
				});
			}
			component5.m_deathEffects = new EffectList
			{
				m_effectPrefabs = list2.ToArray()
			};
		}
		MonsterAI component6 = gameObject4.GetComponent<MonsterAI>();
		component6.m_viewRange = creatureDef.AI.ViewRange;
		component6.m_hearRange = creatureDef.AI.HearingRange;
		component6.m_alertRange = creatureDef.AI.AlertRange;
		if (creatureDef.AI.Aggressive)
		{
			component6.m_fleeIfNotAlerted = false;
			component6.m_enableHuntPlayer = true;
		}
		component6.m_sleeping = false;
		if (creatureDef.Effects != null)
		{
			if (creatureDef.Effects.Hit != null && creatureDef.Effects.Hit.Length != 0)
			{
				component5.m_hitEffects = Effects(scene, creatureDef.Effects.Hit, problems, "Effects.Hit");
			}
			if (creatureDef.Effects.Alerted != null && creatureDef.Effects.Alerted.Length != 0)
			{
				component6.m_alertedEffects = Effects(scene, creatureDef.Effects.Alerted, problems, "Effects.Alerted");
			}
			if (creatureDef.Effects.Idle != null && creatureDef.Effects.Idle.Length != 0)
			{
				component6.m_idleSound = Effects(scene, creatureDef.Effects.Idle, problems, "Effects.Idle");
			}
		}
		CharacterDrop characterDrop = gameObject4.GetComponent<CharacterDrop>();
		if (characterDrop == null)
		{
			characterDrop = gameObject4.AddComponent<CharacterDrop>();
		}
		characterDrop.m_drops = new List<CharacterDrop.Drop>();
		CrDrop[] array2 = creatureDef.Drops ?? new CrDrop[0];
		foreach (CrDrop crDrop in array2)
		{
			GameObject gameObject9 = ItemPrefab(scene, crDrop.Item);
			if (gameObject9 == null)
			{
				problems.Add("Missing drop item '" + crDrop.Item + "'");
				continue;
			}
			characterDrop.m_drops.Add(new CharacterDrop.Drop
			{
				m_prefab = gameObject9,
				m_chance = crDrop.Chance,
				m_amountMin = crDrop.Min,
				m_amountMax = crDrop.Max,
				m_levelMultiplier = true
			});
		}
		Humanoid component7 = gameObject4.GetComponent<Humanoid>();
		List<GameObject> list3 = new List<GameObject>();
		GameObject donorItem;
		if (component7.m_defaultItems != null && component7.m_defaultItems.Length != 0)
		{
			donorItem = component7.m_defaultItems[0];
		}
		else
		{
			donorItem = ((component7.m_randomWeapon != null && component7.m_randomWeapon.Length != 0) ? component7.m_randomWeapon[0] : null);
		}
		foreach (AttackDef attack3 in creatureEntry.Attacks)
		{
			if (!IsSkill(attack3.Type))
			{
				GameObject gameObject10 = MakeAttack(scene, storage, creatureDef, attack3, donorItem, problems, num5);
				if (gameObject10 != null)
				{
					list3.Add(gameObject10);
				}
			}
		}
		component7.m_defaultItems = list3.ToArray();
		component7.m_randomWeapon = new GameObject[0];
		component7.m_randomShield = new GameObject[0];
		component7.m_randomArmor = new GameObject[0];
		component7.m_randomSets = new Humanoid.ItemSet[0];
		component7.m_randomItems = new Humanoid.RandomItem[0];
		if (gameObject4.GetComponent<Character>() == null)
		{
			problems.Add("Missing Character");
		}
		if (gameObject4.GetComponent<MonsterAI>() == null)
		{
			problems.Add("Missing AI");
		}
		if (gameObject4.GetComponent<ZNetView>() == null)
		{
			problems.Add("Missing ZNetView");
		}
		if (gameObject4.GetComponent<Rigidbody>() == null)
		{
			problems.Add("Missing Rigidbody");
		}
		if (gameObject4.GetComponent<CapsuleCollider>() == null)
		{
			problems.Add("Missing collider");
		}
		if (gameObject4.transform.Find("EyePos") == null)
		{
			problems.Add("Missing EyePos");
		}
		Animator componentInChildren3 = gameObject4.GetComponentInChildren<Animator>(includeInactive: true);
		if (componentInChildren3 == null || componentInChildren3.runtimeAnimatorController == null)
		{
			problems.Add("Missing Animator or Controller");
		}
		else if (componentInChildren3.GetComponent<CharacterAnimEvent>() == null)
		{
			problems.Add("Missing CharacterAnimEvent");
		}
		if (problems.Count > 0)
		{
			UnityEngine.Object.Destroy(gameObject4);
			if (rag != null)
			{
				UnityEngine.Object.Destroy(rag);
			}
			foreach (GameObject item5 in list3)
			{
				ItemPrefabs.Remove(item5);
				UnityEngine.Object.Destroy(item5);
			}
			return Blocked(creatureEntry);
		}
		if (creatureEntry.Attacks.Any((AttackDef attackDef) => IsSkill(attackDef.Type)))
		{
			gameObject4.AddComponent<CreatureSkills>();
			Animator componentInChildren4 = gameObject4.GetComponentInChildren<Animator>(includeInactive: true);
			if (componentInChildren4 != null)
			{
				componentInChildren4.gameObject.AddComponent<SkillEvents>();
			}
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		dictionary[creatureDef.ID.GetStableHashCode()] = gameObject4;
		if (!scene.m_prefabs.Contains(gameObject4))
		{
			scene.m_prefabs.Add(gameObject4);
		}
		dictionary[rag.name.GetStableHashCode()] = rag;
		if (!scene.m_prefabs.Contains(rag))
		{
			scene.m_prefabs.Add(rag);
		}
		creatureEntry.Prefab = gameObject4;
		Host.Log.LogInfo("IT dung creatures: " + creatureDef.ID + " donor " + creatureDef.Template + ": kept " + string.Join(", ", (from x in gameObject4.GetComponents<Component>()
			select x.GetType().Name into x
			where x != "Transform"
			select x).ToArray()) + "; Visual replaced by ours; removed " + ((list.Count > 0) ? string.Join(", ", list.ToArray()) : "nothing else") + ".");
		Host.Log.LogInfo("IT dung creatures: " + creatureDef.ID + " registered from " + source + ": donor " + creatureDef.Template + ", " + creatureEntry.Attacks.Count + " attack(s): " + string.Join(", ", creatureEntry.Attacks.Select((AttackDef attackDef) => attackDef.Name + " (" + attackDef.Type + ")").ToArray()) + ".");
		return creatureEntry;
	}

	private static RuntimeAnimatorController Overridden(RuntimeAnimatorController donorController, Dictionary<string, string> map, AssetBundle bundle, List<string> problems, string id)
	{
		AnimatorOverrideController animatorOverrideController = new AnimatorOverrideController(donorController)
		{
			name = "IT dung " + id
		};
		List<KeyValuePair<AnimationClip, AnimationClip>> list = new List<KeyValuePair<AnimationClip, AnimationClip>>();
		animatorOverrideController.GetOverrides(list);
		List<KeyValuePair<AnimationClip, AnimationClip>> list2 = new List<KeyValuePair<AnimationClip, AnimationClip>>();
		HashSet<string> hashSet = new HashSet<string>();
		foreach (KeyValuePair<AnimationClip, AnimationClip> item in list)
		{
			if (item.Key != null && map.TryGetValue(item.Key.name, out var value))
			{
				AnimationClip animationClip = bundle.LoadAsset<AnimationClip>(value);
				if (animationClip != null)
				{
					list2.Add(new KeyValuePair<AnimationClip, AnimationClip>(item.Key, animationClip));
					hashSet.Add(item.Key.name);
					continue;
				}
			}
			list2.Add(item);
		}
		animatorOverrideController.ApplyOverrides(list2);
		foreach (string key in map.Keys)
		{
			if (!hashSet.Contains(key))
			{
				problems.Add("Missing donor clip: '" + key + "' is not in the donor's controller. Its clips: " + string.Join(", ", list.Select((KeyValuePair<AnimationClip, AnimationClip> x) => (!(x.Key != null)) ? "-" : x.Key.name).Distinct().ToArray()));
			}
		}
		return animatorOverrideController;
	}

	private static CreatureEntry Blocked(CreatureEntry entry)
	{
		foreach (string problem in entry.Problems)
		{
			Host.Log.LogError("IT dung creature " + ((entry.Def != null) ? entry.Def.ID : entry.Source) + ": CRITICAL: " + problem);
		}
		Host.Log.LogError("IT dung creature " + ((entry.Def != null) ? entry.Def.ID : entry.Source) + " is NOT registered.");
		return entry;
	}

	private static GameObject ItemPrefab(ZNetScene scene, string name)
	{
		ObjectDB instance = ObjectDB.instance;
		GameObject gameObject = ((instance != null) ? instance.GetItemPrefab(name) : null);
		if (gameObject == null && instance != null && instance.m_items != null)
		{
			gameObject = instance.m_items.FirstOrDefault((GameObject i) => i != null && i.name == name);
		}
		if (!(gameObject != null))
		{
			return scene.GetPrefab(name);
		}
		return gameObject;
	}

	private static bool IsSkill(string type)
	{
		switch (type)
		{
		default:
			return type == "Shards";
		case "Leap":
		case "Charge":
		case "Combo":
		case "Ram":
		case "Storm":
			return true;
		}
	}

	private static bool NeedsEvent(string type)
	{
		switch (type)
		{
		default:
			return type == "AOE";
		case "Melee":
		case "HeavyMelee":
		case "Projectile":
			return true;
		}
	}

	private static Material GameMaterial(Material template, Material ours)
	{
		if (template == null)
		{
			return ours;
		}
		Material material = new Material(template)
		{
			name = "IT dung " + ((ours != null) ? ours.name : "creature")
		};
		string[] array = new string[10] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_SkinBumpMap", "_ChestTex", "_LegsTex", "_ChestBumpMap", "_LegsBumpMap", "_ChestMetal", "_LegsMetal" };
		foreach (string name in array)
		{
			if (material.HasProperty(name))
			{
				material.SetTexture(name, null);
			}
		}
		array = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
		foreach (string keyword in array)
		{
			material.DisableKeyword(keyword);
		}
		if (material.HasProperty("_Color"))
		{
			material.SetColor("_Color", Color.white);
		}
		if (ours != null && ours.mainTexture != null)
		{
			material.mainTexture = ours.mainTexture;
		}
		return material;
	}

	private static EffectList Effects(ZNetScene scene, string[] names, List<string> problems, string what)
	{
		List<EffectList.EffectData> list = new List<EffectList.EffectData>();
		string[] array = names ?? new string[0];
		foreach (string text in array)
		{
			GameObject prefab = scene.GetPrefab(text);
			if (prefab == null)
			{
				problems.Add("Missing effect prefab '" + text + "' (" + what + ")");
			}
			else
			{
				list.Add(new EffectList.EffectData
				{
					m_prefab = prefab,
					m_enabled = true,
					m_variant = -1
				});
			}
		}
		return new EffectList
		{
			m_effectPrefabs = list.ToArray()
		};
	}

	private static GameObject MakeAttack(ZNetScene scene, GameObject storage, CreatureDef def, AttackDef a, GameObject donorItem, List<string> problems, float size = 1f)
	{
		GameObject gameObject = ((!string.IsNullOrEmpty(a.BaseItem)) ? ItemPrefab(scene, a.BaseItem) : donorItem);
		if (gameObject == null && donorItem != null && donorItem.name == a.BaseItem)
		{
			gameObject = donorItem;
		}
		if (gameObject == null || gameObject.GetComponent<ItemDrop>() == null)
		{
			ObjectDB instance = ObjectDB.instance;
			problems.Add("Missing base item for attack " + a.Name + " ('" + a.BaseItem + "'); ObjectDB " + ((instance == null) ? "not there yet" : (((instance.m_items != null) ? instance.m_items.Count : (-1)) + " items")) + ", the donor's first attack item: " + ((donorItem != null) ? donorItem.name : "none"));
			return null;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, storage.transform, worldPositionStays: false);
		gameObject2.name = def.ID + "_" + a.Name;
		ItemDrop component = gameObject2.GetComponent<ItemDrop>();
		ItemDrop component2 = gameObject.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_name = a.Name;
		HitData.DamageTypes damages = default;
		switch (a.DamageType)
		{
		case "Blunt":
			damages.m_blunt = a.Damage;
			break;
		case "Slash":
			damages.m_slash = a.Damage;
			break;
		case "Pierce":
			damages.m_pierce = a.Damage;
			break;
		case "Chop":
			damages.m_chop = a.Damage;
			break;
		case "Pickaxe":
			damages.m_pickaxe = a.Damage;
			break;
		case "Fire":
			damages.m_fire = a.Damage;
			break;
		case "Frost":
			damages.m_frost = a.Damage;
			break;
		case "Lightning":
			damages.m_lightning = a.Damage;
			break;
		case "Poison":
			damages.m_poison = a.Damage;
			break;
		case "Spirit":
			damages.m_spirit = a.Damage;
			break;
		default:
			problems.Add("attack " + a.Name + ": unknown DamageType '" + a.DamageType + "'");
			break;
		}
		sharedData.m_damages = damages;
		sharedData.m_damagesPerLevel = default;
		sharedData.m_attackStatusEffect = null;
		sharedData.m_attackStatusEffectChance = 1f;
		if (!string.IsNullOrEmpty(a.Status))
		{
			StatusEffect statusEffect = ((ObjectDB.instance != null) ? ObjectDB.instance.GetStatusEffect(a.Status.GetStableHashCode()) : null);
			if (statusEffect == null)
			{
				problems.Add("Missing status effect '" + a.Status + "' (attack " + a.Name + ")");
			}
			else
			{
				sharedData.m_attackStatusEffect = statusEffect;
				sharedData.m_attackStatusEffectChance = ((a.StatusChance > 0f) ? a.StatusChance : 1f);
			}
		}
		Attack attack = sharedData.m_attack.Clone();
		attack.m_attackAnimation = a.Animation;
		attack.m_attackRange = a.Range * size;
		attack.m_attackAngle = a.AttackAngle;
		attack.m_attackHeight = a.AttackHeight * size;
		attack.m_attackHeightChar1 = 0f;
		attack.m_attackHeightChar2 = 0f;
		attack.m_attackStamina = a.Stamina;
		attack.m_attackEitr = a.Eitr;
		attack.m_staggerMultiplier = a.Stagger;
		attack.m_attackRayWidth = Mathf.Max(attack.m_attackRayWidth, 0.3f) * size;
		attack.m_attackRandomAnimations = 0;
		attack.m_attackChainLevels = 0;
		switch (a.Type)
		{
		case "Melee":
			attack.m_attackType = Attack.AttackType.Horizontal;
			break;
		case "HeavyMelee":
			attack.m_attackType = Attack.AttackType.Vertical;
			attack.m_forceMultiplier = Mathf.Max(attack.m_forceMultiplier, 2f);
			break;
		case "Projectile":
		case "AOE":
		{
			GameObject prefab = scene.GetPrefab(Host.Id(a.Projectile));
			if (prefab == null)
			{
				problems.Add("Missing projectile/AOE prefab '" + a.Projectile + "' (attack " + a.Name + ")");
			}
			else if (a.Type == "Projectile")
			{
				attack.m_attackType = Attack.AttackType.Projectile;
				attack.m_attackProjectile = prefab;
			}
			else
			{
				attack.m_attackType = Attack.AttackType.Area;
				attack.m_spawnOnTrigger = prefab;
			}
			break;
		}
		default:
			problems.Add("attack " + a.Name + ": type '" + a.Type + "' has no implementation yet");
			break;
		}
		attack.m_forceMultiplier *= a.Push;
		sharedData.m_attack = attack;
		sharedData.m_aiAttackInterval = a.Cooldown;
		sharedData.m_aiAttackRange = ((a.AIRange > 0f) ? a.AIRange : (a.Range * 0.9f)) * size;
		sharedData.m_aiAttackRangeMin = 0f;
		if (a.Effects != null && a.Effects.Length != 0)
		{
			sharedData.m_triggerEffect = Effects(scene, a.Effects, problems, "Effects of " + a.Name);
		}
		if (a.HitEffects != null && a.HitEffects.Length != 0)
		{
			sharedData.m_hitEffect = Effects(scene, a.HitEffects, problems, "HitEffects of " + a.Name);
		}
		if (!string.IsNullOrEmpty(a.Sound))
		{
			sharedData.m_startEffect = Effects(scene, new string[1] { a.Sound }, problems, "Sound of " + a.Name);
		}
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject2;
		((Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene))[gameObject2.name.GetStableHashCode()] = gameObject2;
		if (!scene.m_prefabs.Contains(gameObject2))
		{
			scene.m_prefabs.Add(gameObject2);
		}
		ItemPrefabs.Add(gameObject2);
		return gameObject2;
	}

	internal static string SpawnAhead(Player player, string id, int level, bool boss)
	{
		if (player == null || ZNetScene.instance == null)
		{
			return "Enter a world first.";
		}
		if (!Registered.TryGetValue(id, out var value))
		{
			return id + " is not a creature of the pipeline.";
		}
		if (value.Prefab == null)
		{
			return id + " is blocked: " + string.Join("; ", value.Problems.ToArray());
		}
		Vector3 vector = player.transform.position + player.transform.forward * 16f;
		if (Physics.Raycast(vector + Vector3.up * 20f, Vector3.down, out var hitInfo, 60f, LayerMask.GetMask("Default", "static_solid", "terrain", "piece")))
		{
			vector.y = hitInfo.point.y + 0.2f;
		}
		Spawn(id, vector, Quaternion.LookRotation(-player.transform.forward), Mathf.Max(1, level), boss);
		return Host.T(value.Def.Name) + (boss ? (" (a boss of run level " + Mathf.Clamp(level, 1, 4) + ")") : (" (level " + Mathf.Max(1, level) + ")")) + " is 16 m ahead.";
	}

	internal static Character Spawn(string id, Vector3 at, Quaternion rotation, int level = 1, bool boss = false)
	{
		if (!Registered.TryGetValue(id, out var value) || value.Prefab == null || ZNetScene.instance == null)
		{
			return null;
		}
		Character component = UnityEngine.Object.Instantiate(value.Prefab, at, rotation).GetComponent<Character>();
		if ((component != null) & boss)
		{
			int level2 = Mathf.Clamp(level, 1, 4);
			int num = Difficulty.BossStars(level2);
			if (num > 0)
			{
				component.SetLevel(num + 1);
			}
			Difficulty.Empower(component, Difficulty.BossPower(level2));
		}
		else if (component != null && level > 1)
		{
			component.SetLevel(level);
		}
		return component;
	}
}
