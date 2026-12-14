using AllInOne.Angling;
using AllInOne.Angling.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Angling.UI;

public class CastStatusView : MonoBehaviour
{
	private struct Reading
	{
		public bool Incoming;

		public int Interested;

		public int InRange;

		public int TooShallow;

		public float Nearest;
	}

	private const float PollSeconds = 0.4f;

	private const float ScreenOffsetX = 0.104f;

	private const float ScreenOffsetY = -0.139f;

	private static readonly Color Incoming = new Color(0.45f, 0.95f, 0.45f, 1f);

	private static readonly Color Nearby = new Color(0.78f, 0.86f, 0.72f, 1f);

	private static readonly Color WrongBait = new Color(1f, 0.75f, 0.35f, 1f);

	private static readonly Color Empty = new Color(0.78f, 0.78f, 0.78f, 1f);

	private static CastStatusView? instance;

	private Text label;

	private CanvasGroup group;

	private float timer;

	private bool shown;

	public static void Ensure()
	{
		if (instance == null && UIRoot.IsReady)
		{
			instance = Build();
		}
	}

	private void Update()
	{
		timer -= Time.deltaTime;
		if (timer > 0f)
		{
			return;
		}
		timer = 0.4f;
		if (FishingModule.fishFinder.Value != FishingModule.Toggle.Off && !(Player.m_localPlayer == null) && FishingSession.Active == null)
		{
			FishingFloat fishingFloat = LocalFloat();
			if ((object)fishingFloat != null)
			{
				if (!fishingFloat.IsInWater() || fishingFloat.GetCatch() != null)
				{
					Show(visible: false);
					return;
				}
				Reading reading = Count(fishingFloat);
				Show(visible: true);
				Layout();
				if (reading.Incoming)
				{
					label.color = Incoming;
					label.text = Localization.instance.Localize("$hooked_finder_incoming");
				}
				else if (reading.TooShallow > 0 && reading.Interested == 0)
				{
					label.color = WrongBait;
					label.text = Localization.instance.Localize("$hooked_finder_shallow");
				}
				else if (reading.Interested > 0)
				{
					label.color = Nearby;
					label.text = Localization.instance.Localize("$hooked_finder_nearby", reading.Interested.ToString(), Mathf.RoundToInt(reading.Nearest).ToString());
				}
				else if (reading.InRange > 0)
				{
					label.color = WrongBait;
					label.text = Localization.instance.Localize("$hooked_finder_wrongbait", reading.InRange.ToString());
				}
				else
				{
					label.color = Empty;
					label.text = Localization.instance.Localize("$hooked_finder_empty");
				}
				return;
			}
		}
		Show(visible: false);
	}

	private static Reading Count(FishingFloat bobber)
	{
		Reading result = default(Reading);
		string bait = bobber.GetBait();
		Player player = bobber.GetOwner() as Player;
		Vector3 position = bobber.transform.position;
		float range = bobber.m_range;
		float num = Waters.Depth(position);
		foreach (IMonoUpdater instance in Fish.Instances)
		{
			if (!(instance is Fish fish) || fish.transform == null)
			{
				continue;
			}
			if (fish.m_waypointFF == bobber)
			{
				result.Incoming = true;
			}
			float num2 = Vector3.Distance(fish.transform.position, position);
			if (num2 > range)
			{
				continue;
			}
			result.InRange++;
			if (!BaitTackle.Accepts(fish, bait, player))
			{
				continue;
			}
			if (num < fish.m_minDepth)
			{
				result.TooShallow++;
				continue;
			}
			if (result.Interested == 0 || num2 < result.Nearest)
			{
				result.Nearest = num2;
			}
			result.Interested++;
		}
		return result;
	}

	private static FishingFloat? LocalFloat()
	{
		foreach (FishingFloat allInstance in FishingFloat.GetAllInstances())
		{
			if (allInstance != null && allInstance.GetOwner() == Player.m_localPlayer)
			{
				return allInstance;
			}
		}
		return null;
	}

	private void Show(bool visible)
	{
		if (visible != shown)
		{
			shown = visible;
			group.alpha = (visible ? 1f : 0f);
		}
	}

	private void Layout()
	{
		RectTransform obj = (RectTransform)base.transform;
		bool flag = FishingModule.uiAnchor.Value == FishingModule.BarAnchor.Left;
		Vector2 anchorMin = (obj.anchorMax = new Vector2(0.5f, 0.5f));
		obj.anchorMin = anchorMin;
		obj.pivot = new Vector2(0.5f, 0.5f);
		obj.sizeDelta = new Vector2(230f, 34f);
		obj.anchoredPosition = new Vector2((flag ? (-1f) : 1f) * 0.104f * (float)Screen.width + FishingModule.uiOffsetX.Value, -0.139f * (float)Screen.height + FishingModule.uiOffsetY.Value);
		UILayout.ClampToCanvas(obj);
	}

	private static CastStatusView Build()
	{
		RectTransform rectTransform = BobberBarView.Plate("Hooked_CastStatus", UIRoot.Front);
		Styler.Lit(rectTransform.gameObject);
		CastStatusView castStatusView = rectTransform.gameObject.AddComponent<CastStatusView>();
		castStatusView.group = rectTransform.gameObject.AddComponent<CanvasGroup>();
		castStatusView.group.interactable = false;
		castStatusView.group.blocksRaycasts = false;
		castStatusView.group.alpha = 0f;
		castStatusView.label = UIFactory.Text("Text", rectTransform, "", TextRole.Label, 16, TextAnchor.MiddleCenter);
		castStatusView.label.raycastTarget = false;
		castStatusView.label.horizontalOverflow = HorizontalWrapMode.Overflow;
		Skin.Outline(castStatusView.label.gameObject);
		BobberBarView.Stretch(castStatusView.label.rectTransform, 6f);
		return castStatusView;
	}
}
