using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanTotem : Container
{
	public static readonly List<PlanTotem> m_allPlanTotems = new List<PlanTotem>();

	private CircleProjector m_areaMarker;

	private GameObject m_activeMarker;

	private MeshRenderer m_model;

	private int m_supportedPieces;

	internal static GameObject m_connectionPrefab;

	private Bounds m_chestBounds;

	private List<KeyValuePair<string, int>> m_sortedRequired;

	private readonly List<PlanPiece> m_connectedPieces = new List<PlanPiece>();

	private readonly Dictionary<string, int> m_remainingRequirements = new Dictionary<string, int>();

	private readonly HashSet<string> m_missingCraftingStations = new HashSet<string>();

	internal static void Init()
	{
		Patches.Harmony.PatchAll(typeof(PlanTotem));
	}

	[HarmonyPatch(typeof(Container), "Interact")]
	[HarmonyPrefix]
	private static bool Container_Interact_Prefix(Container __instance, bool hold, bool alt, ref bool __result)
	{
		PlanTotem planTotem = __instance as PlanTotem;
		bool flag = ZInput.GetButton("Crouch") || ZInput.GetButton("JoyCrouch");
		if ((bool)planTotem && !hold && (alt || flag) && !__instance.IsInUse())
		{
			PlanAuthority.Interact(PlanAction.Totem, planTotem.m_nview, () =>
			{
				if (planTotem && !planTotem.IsInUse()) planTotem.SetEnabled(!planTotem.GetEnabled());
			});
			__result = true;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Container), "GetHoverText")]
	[HarmonyPrefix]
	private static bool Container_GetHoverText_Prefix(Container __instance, ref string __result)
	{
		PlanTotem planTotem = __instance as PlanTotem;
		if ((bool)planTotem)
		{
			__result = planTotem.GetHoverText();
			return false;
		}
		return true;
	}

	internal static void UpdateRadii()
	{
		foreach (var totem in m_allPlanTotems)
			if (totem && totem.m_areaMarker) totem.m_areaMarker.m_radius = Config.RadiusConfig.Value;
	}

	public new void Awake()
	{
		m_width = 8;
		m_height = 8;
		base.Awake();
		StartCoroutine(UpdatePlanTotem());
		m_areaMarker = GetComponentInChildren<CircleProjector>(includeInactive: true);
		m_activeMarker = base.transform.Find("new/pivot").gameObject;
		m_model = base.transform.Find("new/totem").GetComponent<MeshRenderer>();
		m_areaMarker.m_radius = Config.RadiusConfig.Value;
		m_chestBounds = base.transform.Find("new/chest/privatechest").GetComponent<BoxCollider>().bounds;
		m_allPlanTotems.Add(this);
		HideMarker();
	}

	internal void Replace(GameObject gameObject, PlanPiecePrefab planPrefab)
	{
		Transform transform = gameObject.transform;
		string value = gameObject.GetComponent<TextReceiver>()?.GetText();
		GameObject gameObject2 = PlanPiece.SpawnPiece(gameObject, m_piece.GetCreator(), transform.position, transform.rotation, planPrefab.PiecePrefab, null);
		if (!string.IsNullOrEmpty(value) && gameObject2.TryGetComponent<ZNetView>(out var component) && component.IsValid())
		{
			component.GetZDO().Set(AllInOne.SaveKeys.PlanText, value);
		}
		TriggerConnection(gameObject2.transform.position);
	}

	public void OnDestroy()
	{
		m_allPlanTotems.Remove(this);
	}

	public bool InRange(GameObject go)
	{
		return GetDistanceTo(go) <= Config.RadiusConfig.Value;
	}

	private float GetDistanceTo(GameObject go)
	{
		Vector3 center = GetCenter(go);
		return Vector2.Distance(new Vector2(base.transform.position.x, base.transform.position.z), new Vector2(center.x, center.z));
	}

	private List<PlanPiece> FindPlanPiecesInRange()
	{
		Dictionary<PlanPiece, float> dictionary = new Dictionary<PlanPiece, float>();
		foreach (Piece s_allPiece in Piece.s_allPieces)
		{
			try
			{
				float distanceTo = GetDistanceTo(s_allPiece.gameObject);
				if (distanceTo <= Config.RadiusConfig.Value)
				{
					PlanPiece component = s_allPiece.GetComponent<PlanPiece>();
					if ((bool)component)
					{
						dictionary.Add(component, distanceTo);
					}
				}
			}
			catch (Exception arg)
			{
				AllInOne.AllInOnePlugin.Log.LogWarning($"Exception caught while collecting plan piece {s_allPiece}: {arg}");
			}
		}
		return (from pair in dictionary.AsEnumerable()
			orderby pair.Key.m_maxSupport descending, pair.Key.transform.position.y, pair.Value
			select pair.Key).ToList();
	}

	public IEnumerator<YieldInstruction> UpdatePlanTotem()
	{
		if (!m_nview || !m_nview.IsValid())
		{
			yield break;
		}
		while (true)
		{
			yield return new WaitForSeconds(3f);
			if (!PlanAuthority.Ready || !GetEnabled())
			{
				continue;
			}
			m_remainingRequirements.Clear();
			m_supportedPieces = 0;
			m_connectedPieces.Clear();
			m_missingCraftingStations.Clear();
			PlanPiece.IInventory inventory = new PlanPiece.StandardInventory(m_inventory);
			List<PlanPiece> list = FindPlanPiecesInRange();
			foreach (PlanPiece item in list)
			{
				try
				{
					if (!item || !item.originalPiece || !PlanAuthority.Allows(item.originalPiece.gameObject, false)) continue;
					if (item.HasSupport())
					{
						m_supportedPieces++;
					}
					if (m_nview.IsOwner() && !IsInUse() && item.HasSupport() && !item.Owned && item.View && item.View.IsValid() &&
						(m_inventory.m_inventory.Count != 0 || item.HasAllResources()))
						PlanAuthority.Run(PlanAction.Automation, item.transform.position, null, target: item.View, source: m_nview);
					if (m_nview.IsOwner() && !IsInUse() && item.Owned && item.HasSupport() &&
						AllInOne.WardAccess.Allows(item.transform.position, m_piece.GetCreator()))
					{
						if (m_inventory.m_inventory.Count != 0) item.AddAllMaterials(inventory);
						if (item.HasAllResources())
						{
							if (item.HasRequiredCraftingStationInRange())
							{
								if (Config.ShowParticleEffects.Value) TriggerConnection(GetCenter(item.gameObject));
								item.Build(m_piece.GetCreator());
								continue;
							}
							m_missingCraftingStations.Add(item.originalPiece.m_craftingStation.m_name);
						}
					}
					m_connectedPieces.Add(item);
					Dictionary<string, int> remaining = item.GetRemaining();
					foreach (string key in remaining.Keys)
					{
						int num = remaining[key];
						if (m_remainingRequirements.TryGetValue(key, out var value))
						{
							num += value;
						}
						m_remainingRequirements[key] = num;
					}
				}
				catch (Exception arg)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"Exception caught while processing plan piece {item}: {arg}");
				}
			}
			m_sortedRequired = (from pair in m_remainingRequirements.Select(delegate(KeyValuePair<string, int> pair)
				{
					int num2 = pair.Value;
					if (pair.Value > 0)
					{
						num2 -= m_inventory.CountItems(pair.Key);
					}
					return new KeyValuePair<string, int>(pair.Key, num2);
				})
				where pair.Value > 0
				orderby pair.Value descending
				select pair).ToList();
			bool active = m_connectedPieces.Count > 0;
			SetActive(active);
		}
	}

	private void SetActive(bool active)
	{
		if (AllInOne.Settings.Dedicated) return;
		m_activeMarker.SetActive(active);
		Material[] materials = m_model.materials;
		Material[] array = materials;
		foreach (Material material in array)
		{
			if (active)
			{
				material.EnableKeyword("_EMISSION");
			}
			else
			{
				material.DisableKeyword("_EMISSION");
			}
		}
	}

	private void SetEnabled(bool enabled)
	{
		if ((bool)m_nview && m_nview.IsValid())
		{
			m_nview.GetZDO().Set(AllInOne.SaveKeys.PlanEnabled, enabled);
		}
		SetActive(enabled);
	}

	internal bool GetEnabled()
	{
		if ((bool)m_nview && m_nview.IsValid())
		{
			return m_nview.GetZDO().GetBool(AllInOne.SaveKeys.PlanEnabled, defaultValue: true);
		}
		return false;
	}

	public void ShowAreaMarker()
	{
		if ((bool)m_areaMarker)
		{
			m_areaMarker.gameObject.SetActive(value: true);
			CancelInvoke("HideMarker");
			Invoke("HideMarker", 0.5f);
		}
	}

	public void HideMarker()
	{
		m_areaMarker.gameObject.SetActive(value: false);
	}

	public new string GetHoverText()
	{
		ShowAreaMarker();
		bool flag = GetEnabled();
		string text = ((ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive()) ? "$KEY_AltKeys" : "$KEY_AltPlace");
		StringBuilder stringBuilder = new StringBuilder("$piece_plan_totem " + (flag ? "" : "(<color=red>$piece_plan_totem_disabled</color>)") + "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_container_open\n[<color=yellow><b>" + text + " + $KEY_Use</b></color>] " + (flag ? "$piece_plan_totem_disable" : "$piece_plan_totem_enable") + "\n\n");
		if (m_missingCraftingStations.Count > 0)
		{
			stringBuilder.Append("$piece_plan_totem_missing \n");
			foreach (string missingCraftingStation in m_missingCraftingStations)
			{
				stringBuilder.Append("<color=red>" + missingCraftingStation + "</color>\n");
			}
		}
		stringBuilder.Append(Localization.instance.Localize("$piece_plan_totem_connected \n", m_connectedPieces.Count.ToString(), m_supportedPieces.ToString()));
		if (m_remainingRequirements.Count > 0)
		{
			stringBuilder.Append("$piece_plan_totem_required\n");
			foreach (KeyValuePair<string, int> item in m_sortedRequired)
			{
				stringBuilder.Append($" <color=yellow>{item.Value}</color> {item.Key}\n");
			}
		}
		return Localization.instance.Localize(stringBuilder.ToString());
	}

	public Vector3 GetCenter(GameObject target)
	{
		Collider[] componentsInChildren = target.GetComponentsInChildren<Collider>();
		Vector3 vector = target.transform.position;
		Collider[] array = componentsInChildren;
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			vector = (vector + collider.bounds.center) / 2f;
		}
		return vector;
	}

	public void TriggerConnection(Vector3 targetPos)
	{
		if (AllInOne.Settings.Dedicated) return;
		Vector3 center = m_chestBounds.center;
		GameObject gameObject = UnityEngine.Object.Instantiate(m_connectionPrefab, center, Quaternion.identity);
		TimedDestruction timedDestruction = gameObject.AddComponent<TimedDestruction>();
		Vector3 vector = targetPos - center;
		timedDestruction.Trigger(vector.magnitude);
		gameObject.transform.position = center;
		gameObject.transform.rotation = Quaternion.LookRotation(vector.normalized);
		gameObject.transform.localScale = new Vector3(1f, 1f, vector.magnitude);
	}
}
