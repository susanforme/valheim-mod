using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;
[HarmonyPatch(typeof(RandomSpeak), "Speak")]
public static class RandomSpeakUpgrade
{
	private struct WeightedText(string text, float weight)
	{
		public string text = text;
		public float weight = weight;
	}

	private class RikoPrefabConfig
	{
		public bool useGreeting;
		public bool useGeneral;
		public WeightedText[] localTexts;
	}

	private const string ZdoGreetingKey = "riko_greeted";
	private const string ZdoCycleKey = "riko_cycle";
	private const string ZdoCycleIndexKey = "riko_cycle_index";
	private static readonly WeightedText[] GeneralTexts = new WeightedText[12]
	{
		new WeightedText("$encounter_riko_general_text_1_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_2_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_3_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_4_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_5_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_6_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_7_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_8_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_9_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_10_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_11_DO", 0.05f),
		new WeightedText("$encounter_riko_general_text_12_DO", 0.05f)
	};
	private static readonly WeightedText[] BlackforestLocalTexts = new WeightedText[5]
	{
		new WeightedText("$encounter_riko_blackforest_text_1_DO", 1f),
		new WeightedText("$encounter_riko_blackforest_text_2_DO", 0.8f),
		new WeightedText("$encounter_riko_blackforest_text_3_DO", 0.8f),
		new WeightedText("$encounter_riko_blackforest_text_4_DO", 0.8f),
		new WeightedText("$encounter_riko_blackforest_text_5_DO", 0.8f)
	};
	private static readonly WeightedText[] SwampLocalTexts = new WeightedText[5]
	{
		new WeightedText("$encounter_riko_swamp_text_1_DO", 1f),
		new WeightedText("$encounter_riko_swamp_text_2_DO", 0.8f),
		new WeightedText("$encounter_riko_swamp_text_3_DO", 0.8f),
		new WeightedText("$encounter_riko_swamp_text_4_DO", 0.8f),
		new WeightedText("$encounter_riko_swamp_text_5_DO", 0.8f)
	};
	private static readonly WeightedText[] MountainLocalTexts = new WeightedText[5]
	{
		new WeightedText("$encounter_riko_mountain_text_1_DO", 1f),
		new WeightedText("$encounter_riko_mountain_text_2_DO", 0.8f),
		new WeightedText("$encounter_riko_mountain_text_3_DO", 0.8f),
		new WeightedText("$encounter_riko_mountain_text_4_DO", 0.8f),
		new WeightedText("$encounter_riko_mountain_text_5_DO", 0.8f)
	};
	private static readonly WeightedText[] PlainsLocalTexts = new WeightedText[5]
	{
		new WeightedText("$encounter_riko_plains_text_1_DO", 1f),
		new WeightedText("$encounter_riko_plains_text_2_DO", 0.8f),
		new WeightedText("$encounter_riko_plains_text_3_DO", 0.8f),
		new WeightedText("$encounter_riko_plains_text_4_DO", 0.8f),
		new WeightedText("$encounter_riko_plains_text_5_DO", 0.8f)
	};
	private static readonly WeightedText[] MistlandsLocalTexts = new WeightedText[5]
	{
		new WeightedText("$encounter_riko_mistlands_text_1_DO", 1f),
		new WeightedText("$encounter_riko_mistlands_text_2_DO", 0.8f),
		new WeightedText("$encounter_riko_mistlands_text_3_DO", 0.8f),
		new WeightedText("$encounter_riko_mistlands_text_4_DO", 0.8f),
		new WeightedText("$encounter_riko_mistlands_text_5_DO", 0.8f)
	};
	private static readonly WeightedText[] AshlandsLocalTexts = new WeightedText[5]
	{
		new WeightedText("$encounter_riko_ashlands_text_1_DO", 1f),
		new WeightedText("$encounter_riko_ashlands_text_2_DO", 0.8f),
		new WeightedText("$encounter_riko_ashlands_text_3_DO", 0.8f),
		new WeightedText("$encounter_riko_ashlands_text_4_DO", 0.8f),
		new WeightedText("$encounter_riko_ashlands_text_5_DO", 0.8f)
	};
	private static readonly Dictionary<string, RikoPrefabConfig> PrefabConfigs = new Dictionary<string, RikoPrefabConfig>
	{
		{
			"EncounterCreatureRikoBlackforest_DO",
			new RikoPrefabConfig
			{
				useGreeting = true,
				useGeneral = true,
				localTexts = BlackforestLocalTexts
			}
		},
		{
			"EncounterCreatureRikoSwamp_DO",
			new RikoPrefabConfig
			{
				useGreeting = true,
				useGeneral = true,
				localTexts = SwampLocalTexts
			}
		},
		{
			"EncounterCreatureRikoMountain_DO",
			new RikoPrefabConfig
			{
				useGreeting = true,
				useGeneral = true,
				localTexts = MountainLocalTexts
			}
		},
		{
			"EncounterCreatureRikoPlains_DO",
			new RikoPrefabConfig
			{
				useGreeting = true,
				useGeneral = true,
				localTexts = PlainsLocalTexts
			}
		},
		{
			"EncounterCreatureRikoMistlands_DO",
			new RikoPrefabConfig
			{
				useGreeting = true,
				useGeneral = true,
				localTexts = MistlandsLocalTexts
			}
		},
		{
			"EncounterCreatureRikoAshlands_DO",
			new RikoPrefabConfig
			{
				useGreeting = true,
				useGeneral = true,
				localTexts = AshlandsLocalTexts
			}
		}
	};
	private static bool Prefix(RandomSpeak __instance)
	{
		if (!__instance.IsInvoking())
		{
			__instance.InvokeRepeating("Speak", Random.Range(0f, __instance.m_interval), __instance.m_interval);
		}
		string prefabName = Utils.GetPrefabName(__instance.gameObject);
		if (!PrefabConfigs.TryGetValue(prefabName, out var value))
		{
			return true;
		}
		if (Random.value > __instance.m_chance)
		{
			return false;
		}
		if (Player.m_localPlayer == null)
		{
			return false;
		}
		if (Vector3.Distance(__instance.transform.position, Player.m_localPlayer.transform.position) > __instance.m_triggerDistance)
		{
			return false;
		}
		if (__instance.m_onlyOnItemStand && !__instance.gameObject.GetComponentInParent<ItemStand>())
		{
			return false;
		}
		float dayFraction = EnvMan.instance.GetDayFraction();
		if (!IsTimeAllowed(__instance, dayFraction))
		{
			return false;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		if (component == null || !component.IsValid())
		{
			return false;
		}
		ZDO zDO = component.GetZDO();
		string text;
		if (value.useGreeting && !zDO.GetBool("riko_greeted"))
		{
			zDO.Set("riko_greeted", value: true);
			text = value.localTexts[0].text;
		}
		else
		{
			text = GetNextFromCycle(zDO, value);
			if (string.IsNullOrEmpty(text))
			{
				return false;
			}
		}
		__instance.m_speakEffects.Create(__instance.transform.position, __instance.transform.rotation);
		Chat.instance.SetNpcText(__instance.gameObject, __instance.m_offset, __instance.m_cullDistance, __instance.m_ttl, __instance.m_topic, text, __instance.m_useLargeDialog);
		return false;
	}

	private static string GetNextFromCycle(ZDO zdo, RikoPrefabConfig config)
	{
		string text = zdo.GetString("riko_cycle");
		int num = zdo.GetInt("riko_cycle_index");
		if (string.IsNullOrEmpty(text))
		{
			text = BuildNewCycle(config);
			num = 0;
		}
		string[] array = text.Split(',');
		if (num >= array.Length)
		{
			text = BuildNewCycle(config);
			num = 0;
			array = text.Split(',');
		}
		int index = int.Parse(array[num]);
		zdo.Set("riko_cycle_index", num + 1);
		zdo.Set("riko_cycle", text);
		return ResolveTextByIndex(index, config);
	}

	private static string BuildNewCycle(RikoPrefabConfig config)
	{
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		for (int i = 1; i < config.localTexts.Length; i++)
		{
			list.Add(i);
			list2.Add(config.localTexts[i].weight);
		}
		if (config.useGeneral)
		{
			for (int j = 0; j < GeneralTexts.Length; j++)
			{
				list.Add(100 + j);
				list2.Add(GeneralTexts[j].weight);
			}
		}
		List<int> list3 = new List<int>();
		while (list.Count > 0)
		{
			float num = 0f;
			foreach (float item in list2)
			{
				num += item;
			}
			float num2 = Random.Range(0f, num);
			float num3 = 0f;
			for (int k = 0; k < list.Count; k++)
			{
				num3 += list2[k];
				if (num2 <= num3)
				{
					list3.Add(list[k]);
					list.RemoveAt(k);
					list2.RemoveAt(k);
					break;
				}
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int l = 0; l < list3.Count; l++)
		{
			if (l > 0)
			{
				stringBuilder.Append(",");
			}
			stringBuilder.Append(list3[l]);
		}
		return stringBuilder.ToString();
	}

	private static string ResolveTextByIndex(int index, RikoPrefabConfig config)
	{
		if (index >= 100)
		{
			return GeneralTexts[index - 100].text;
		}
		return config.localTexts[index].text;
	}

	private static bool IsTimeAllowed(RandomSpeak rs, float dayFraction)
	{
		if (!rs.m_invertTod)
		{
			if (!(dayFraction < rs.m_minTOD))
			{
				return !(dayFraction > rs.m_maxTOD);
			}
			return false;
		}
		if (!(dayFraction > rs.m_minTOD))
		{
			return !(dayFraction < rs.m_maxTOD);
		}
		return false;
	}
}
