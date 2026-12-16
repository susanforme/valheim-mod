using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Dungeons;

internal static class Difficulty
{
	[HarmonyPatch(typeof(EnemyHud), "UpdateHuds")]
	internal static class BossStarsPatch
	{
		private static readonly FieldInfo huds = AccessTools.Field(typeof(EnemyHud), "m_huds");

		private const string ThirdStar = "td_third_star";

		private static void Postfix(EnemyHud __instance)
		{
			try
			{
				IDictionary dictionary = ((huds != null) ? (huds.GetValue(__instance) as IDictionary) : null);
				if (dictionary == null)
				{
					return;
				}
				foreach (DictionaryEntry item in dictionary)
				{
					Character character = item.Key as Character;
					if (character == null)
					{
						continue;
					}
					Color[] array = NameColours(character);
					if (array != null && array.Length > 1)
					{
						TextMeshProUGUI textMeshProUGUI = AccessTools.Field(item.Value.GetType(), "m_name").GetValue(item.Value) as TextMeshProUGUI;
						if (textMeshProUGUI != null)
						{
							textMeshProUGUI.color = Color.white;
							textMeshProUGUI.text = Painted(Localization.instance.Localize(character.GetHoverName()), array, Pulse());
						}
					}
					if (character.GetLevel() < 4 || !IsPowered(character))
					{
						continue;
					}
					GameObject gameObject = AccessTools.Field(item.Value.GetType(), "m_gui").GetValue(item.Value) as GameObject;
					RectTransform rectTransform = ((gameObject != null) ? (gameObject.transform.Find("level_3") as RectTransform) : null);
					if (!(rectTransform == null))
					{
						rectTransform.gameObject.SetActive(value: true);
						if (rectTransform.Find("td_third_star") == null)
						{
							AddThird(rectTransform);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung boss stars: " + ex.Message);
			}
		}

		private static void AddThird(RectTransform row)
		{
			List<RectTransform> list = new List<RectTransform>();
			foreach (Transform item in row)
			{
				RectTransform rectTransform = item as RectTransform;
				if (rectTransform != null && rectTransform.GetComponent<Graphic>() != null)
				{
					list.Add(rectTransform);
				}
			}
			if (list.Count < 2)
			{
				return;
			}
			RectTransform rectTransform2 = list[list.Count - 1];
			Vector2 vector = rectTransform2.anchoredPosition - list[list.Count - 2].anchoredPosition;
			RectTransform rectTransform3 = UnityEngine.Object.Instantiate(rectTransform2, row, worldPositionStays: false);
			rectTransform3.name = "td_third_star";
			rectTransform3.anchoredPosition = rectTransform2.anchoredPosition + vector;
			list.Add(rectTransform3);
			if (!(Mathf.Abs((list[0].anchoredPosition.x + list[list.Count - 2].anchoredPosition.x) * 0.5f) < Mathf.Abs(vector.x) * 0.25f))
			{
				return;
			}
			foreach (RectTransform item2 in list)
			{
				item2.anchoredPosition -= vector * 0.5f;
			}
		}
	}

	[HarmonyPatch(typeof(EnemyHud), "ShowHud")]
	internal static class ColossusHudPatch
	{
		private static readonly FieldInfo huds = AccessTools.Field(typeof(EnemyHud), "m_huds");

		private static bool told;

		private static void Postfix(EnemyHud __instance, Character c)
		{
			try
			{
				if (c == null || huds == null || NameColours(c) == null || !(huds.GetValue(__instance) is IDictionary dictionary) || !dictionary.Contains(c))
				{
					return;
				}
				object obj = dictionary[c];
				GameObject gameObject = AccessTools.Field(obj.GetType(), "m_gui").GetValue(obj) as GameObject;
				if (!(gameObject == null) && !(gameObject.transform.Find("HC_BossHud") != null))
				{
					GameObject gameObject2 = new GameObject("HC_BossHud", typeof(RectTransform));
					gameObject2.layer = gameObject.layer;
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
					((RectTransform)gameObject2.transform).sizeDelta = Vector2.zero;
					gameObject2.AddComponent<BossHud>().Boss = c;
					if (!told)
					{
						told = true;
						Host.Log.LogInfo("IT dung: a boss's enemy bar has its name coloured.");
					}
				}
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung boss bar: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "GetLevelDamageFactor")]
	internal static class StarDamagePatch
	{
		private static readonly FieldInfo owner = AccessTools.Field(typeof(Attack), "m_character");

		private static void Postfix(Attack __instance, ref float __result)
		{
			if (owner != null && IsPowered(owner.GetValue(__instance) as Character))
			{
				__result = 1f;
			}
		}
	}

	[HarmonyPatch(typeof(Character), "SetupMaxHealth")]
	internal static class HealthPatch
	{
		private static void Postfix(Character __instance)
		{
			try
			{
				if (IsPowered(__instance))
				{
					__instance.SetMaxHealth(__instance.GetMaxHealthBase() * PowerOf(__instance));
				}
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung difficulty: " + ex.Message);
			}
		}
	}

	internal const string LevelKey = "tdr_level";

	internal const string PowerKey = "td_power";

	internal static readonly string Boss = Host.Id("TD_CryptWarden");

	internal static readonly string SeaBoss = Host.Id("TD_SeaBoss");

	internal static readonly string[] Names = new string[4]
	{
		Host.N("Easy"),
		Host.N("Medium"),
		Host.N("Hard"),
		Host.N("Overwhelming")
	};

	internal const float MireBlows = 1.6f;

	internal const float WraithBlows = 1.2f;

	internal const float WardenBlows = 0.8f;

	private static readonly Color Red = new Color(1f, 0.18f, 0.15f);

	private static readonly Color Green = new Color(0.3f, 1f, 0.38f);

	private static readonly Color Blue = new Color(0.3f, 0.72f, 1f);

	private static readonly Color Navy = new Color(0.22f, 0.32f, 1f);

	private static readonly Color Purple = new Color(0.72f, 0.25f, 1f);

	internal static readonly Color[] SwampBossColours = new Color[5]
	{
		new Color(0.1f, 0.32f, 0.08f),
		new Color(0.45f, 0.85f, 0.15f),
		new Color(0.45f, 0.85f, 0.15f),
		new Color(0.45f, 0.85f, 0.15f),
		new Color(0.88f, 1f, 0.35f)
	};

	internal static readonly Color[] MountainBossColours = new Color[5]
	{
		new Color(0.1f, 0.3f, 0.75f),
		new Color(0.4f, 0.8f, 1f),
		new Color(0.4f, 0.8f, 1f),
		new Color(0.4f, 0.8f, 1f),
		new Color(0.95f, 1f, 1f)
	};

	internal static readonly Color[] PlainsBossColours = new Color[5]
	{
		new Color(0.75f, 0.3f, 0.02f),
		new Color(1f, 0.7f, 0.1f),
		new Color(1f, 0.7f, 0.1f),
		new Color(1f, 0.7f, 0.1f),
		new Color(1f, 1f, 0.75f)
	};

	internal static readonly Color[] MistBossColours = new Color[5]
	{
		new Color(0.3f, 0.08f, 0.55f),
		new Color(0.65f, 0.35f, 1f),
		new Color(0.65f, 0.35f, 1f),
		new Color(0.65f, 0.35f, 1f),
		new Color(0.92f, 0.85f, 1f)
	};

	internal static readonly Color[] WardenColours = new Color[5]
	{
		new Color(0.55f, 0.05f, 0.05f),
		Red,
		Red,
		Red,
		new Color(1f, 0.5f, 0.1f)
	};

	internal static readonly Color[] ColossusColours = new Color[5]
	{
		new Color(0.08f, 0.5f, 0.15f),
		Green,
		Green,
		Green,
		new Color(0.75f, 1f, 0.3f)
	};

	internal static readonly Color[] IsvardColours = new Color[5]
	{
		new Color(0.1f, 0.3f, 0.9f),
		Blue,
		Blue,
		Blue,
		new Color(0.8f, 0.95f, 1f)
	};

	internal static readonly Color[] Gradient = new Color[5] { Navy, Red, Red, Red, Purple };

	internal static int Stars(int level, int stars)
	{
		return level switch
		{
			1 => 0,
			3 => Mathf.Min(stars + 1, 2),
			4 => 2,
			_ => stars,
		};
	}

	internal static int BossStars(int level)
	{
		return Mathf.Clamp(level, 1, 4) - 1;
	}

	internal static bool IsWraith(Character character)
	{
		if (character != null)
		{
			return character.name.StartsWith(Items.Wraith, StringComparison.Ordinal);
		}
		return false;
	}

	internal static bool IsWarden(Character character)
	{
		if (character != null)
		{
			return character.name.Replace("(Clone)", "").Trim() == Items.Warden;
		}
		return false;
	}

	internal static bool IsMire(Character character)
	{
		if (character != null)
		{
			return character.name.StartsWith(Items.Mire, StringComparison.Ordinal);
		}
		return false;
	}

	internal static float BossPower(int level)
	{
		if (level > 1)
		{
			return level switch
			{
				3 => 1.3f,
				2 => 1.15f,
				_ => 1.5f,
			};
		}
		return 1f;
	}

	internal static bool BossName(string name)
	{
		if (name == null)
		{
			return false;
		}
		if (!name.StartsWith(Boss, StringComparison.Ordinal) && !name.StartsWith(SeaBoss, StringComparison.Ordinal) && !name.StartsWith(Items.Mire, StringComparison.Ordinal) && !name.StartsWith(Items.Wraith, StringComparison.Ordinal) && !name.StartsWith(Items.Warrior, StringComparison.Ordinal) && !name.StartsWith(Items.BroSeer, StringComparison.Ordinal) && !name.StartsWith(Items.BroGhoul, StringComparison.Ordinal))
		{
			return name.StartsWith(Items.BroDelver, StringComparison.Ordinal);
		}
		return true;
	}

	internal static bool IsBoss(Character character)
	{
		if (character != null)
		{
			return BossName(character.name);
		}
		return false;
	}

	internal static bool IsPowered(Character character)
	{
		if (IsBoss(character))
		{
			return true;
		}
		if (character == null)
		{
			return false;
		}
		ZNetView component = character.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && component.GetZDO().GetFloat("td_power") > 0f)
		{
			return Creatures.Registered.ContainsKey(character.name.Replace("(Clone)", ""));
		}
		return false;
	}

	internal static float TrapScale(int level)
	{
		return (float)Mathf.Clamp(level, 1, 4) / 2f;
	}

	internal static Color[] NameColours(Character character)
	{
		if (character == null)
		{
			return null;
		}
		string text = character.name.Replace("(Clone)", "");
		if (IsMire(character))
		{
			return ColossusColours;
		}
		if (text == Boss)
		{
			return WardenColours;
		}
		if (text.StartsWith(Items.FrostGuardian, StringComparison.Ordinal))
		{
			return IsvardColours;
		}
		if (text.StartsWith(Items.Warrior, StringComparison.Ordinal))
		{
			return Gradient;
		}
		if (text.StartsWith(SeaBoss, StringComparison.Ordinal))
		{
			return ((text.Length > SeaBoss.Length) ? text[SeaBoss.Length] : '3') switch
			{
				'7' => WardenColours,
				'6' => MistBossColours,
				'5' => PlainsBossColours,
				'4' => MountainBossColours,
				_ => SwampBossColours,
			};
		}
		return null;
	}

	internal static Color Along(Color[] colours, float t, float pulse = 1f)
	{
		float num = Mathf.Clamp01(t) * (float)(colours.Length - 1);
		int num2 = Mathf.Min((int)num, colours.Length - 2);
		Color result = Color.Lerp(colours[num2], colours[num2 + 1], num - (float)num2) * pulse + Color.white * (0.12f * (1f - pulse));
		result.a = 1f;
		return result;
	}

	internal static float Pulse()
	{
		return 0.78f + 0.22f * Mathf.Sin(Time.time * 3f);
	}

	internal static string Painted(string text, Color[] colours, float pulse = 1f)
	{
		StringBuilder stringBuilder = new StringBuilder();
		int num = Mathf.Max(1, text.Length - 1);
		for (int i = 0; i < text.Length; i++)
		{
			Color color = Along(colours, (float)i / (float)num, pulse);
			if (text[i] == ' ')
			{
				stringBuilder.Append(' ');
			}
			else
			{
				stringBuilder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color)).Append('>')
					.Append(text[i])
					.Append("</color>");
			}
		}
		return stringBuilder.ToString();
	}

	internal static void Empower(Character character, float power)
	{
		if (!(character == null))
		{
			ZNetView component = character.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid())
			{
				component.GetZDO().Set("td_power", power);
				character.SetMaxHealth(character.GetMaxHealthBase() * power);
				character.SetHealth(character.GetMaxHealth());
			}
		}
	}

	internal static float PowerOf(Character character)
	{
		if (character == null)
		{
			return 1f;
		}
		ZNetView component = character.GetComponent<ZNetView>();
		if (!(component != null) || !component.IsValid())
		{
			return 1f;
		}
		return Mathf.Max(1f, component.GetZDO().GetFloat("td_power", 1f));
	}

	internal static void Scale(HitData hit)
	{
		if (hit == null)
		{
			return;
		}
		Character attacker = hit.GetAttacker();
		if (!(attacker == null) && !attacker.IsPlayer() && IsPowered(attacker))
		{
			float num = PowerOf(attacker);
			if (IsMire(attacker))
			{
				num *= 1.6f;
			}
			else if (IsWraith(attacker))
			{
				num *= 1.2f;
			}
			else if (IsWarden(attacker))
			{
				num *= 0.8f;
			}
			if (Mathf.Abs(num - 1f) > 0.001f)
			{
				hit.ApplyModifier(num);
			}
		}
	}
}
