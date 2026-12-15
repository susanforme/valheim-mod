using System;
using System.Linq;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreadRifts.Runtime;

internal sealed class ArenaTransition : MonoBehaviour
{
	public string RunId;
	public string ArenaId;
	private GameObject visual;
	private Material material;
	private Light glow;
	private Transform rotating;
	private ArenaRuntime arena;
	private TextMesh caption;
	private CircleAction lastMode;
	private float nextCheck;
	private static readonly Color Violet = new Color(0.65f, 0.3f, 1f, 0.95f);
	private static readonly Color Gold = new Color(1f, 0.76f, 0.35f, 0.95f);
	private static readonly MethodInfo takeInput = AccessTools.Method(typeof(Player), "TakeInput");
	public bool Visible
	{
		get
		{
			if ((bool)visual)
			{
				return visual.activeSelf;
			}
			return false;
		}
	}

	public Vector3 Center => transform.position;
	public static ArenaTransition Create(ArenaRuntime arena)
	{
		GameObject gameObject = new GameObject("DreadRifts Next Level Circle");
		gameObject.transform.SetParent(arena.Geometry.Root.transform, worldPositionStays: false);
		gameObject.transform.position = arena.AltarPosition + Vector3.up * 0.12f;
		ArenaTransition arenaTransition = gameObject.AddComponent<ArenaTransition>();
		arenaTransition.arena = arena;
		arenaTransition.RunId = arena.RunId;
		arenaTransition.ArenaId = arena.Id;
		if (!GUIManager.IsHeadless())
		{
			arenaTransition.CreateVisual();
		}
		return arenaTransition;
	}

	private void CreateVisual()
	{
		visual = new GameObject("DreadRifts transition light");
		visual.transform.SetParent(transform, worldPositionStays: false);
		visual.SetActive(value: false);
		Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
		if ((bool)shader)
		{
			material = new Material(shader);
			Ring(visual.transform, 3f, 0.48f, new Color(Violet.r, Violet.g, Violet.b, 0.16f), 0f, 360f);
			Ring(visual.transform, 3f, 0.075f, Violet, 0f, 360f);
			Ring(visual.transform, 2.55f, 0.055f, Gold, 0f, 360f);
			GameObject gameObject = new GameObject("DreadRifts rotating runes");
			gameObject.transform.SetParent(visual.transform, worldPositionStays: false);
			rotating = gameObject.transform;
			for (int i = 0; i < 12; i++)
			{
				Ring(rotating, 2.77f, 0.12f, (i % 3 == 0) ? Gold : Violet, i * 30 + 5, 10f);
			}
			for (int j = 0; j < 3; j++)
			{
				LineRenderer lineRenderer = Line(visual.transform, 0.085f, Gold);
				lineRenderer.positionCount = 3;
				lineRenderer.SetPositions(new Vector3[3]
				{
					new Vector3(-0.45f, -0.6f + (float)j * 0.55f, 0f),
					new Vector3(0f, -0.3f + (float)j * 0.55f, 0f),
					new Vector3(0.45f, -0.6f + (float)j * 0.55f, 0f)
				});
			}
			GameObject gameObject2 = new GameObject("DreadRifts circle readiness");
			gameObject2.transform.SetParent(visual.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = Vector3.up * 1.7f;
			caption = gameObject2.AddComponent<TextMesh>();
			caption.fontSize = 48;
			caption.characterSize = 0.1f;
			caption.anchor = TextAnchor.MiddleCenter;
			caption.alignment = TextAlignment.Center;
			caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			if ((bool)caption.font)
			{
				caption.GetComponent<MeshRenderer>().sharedMaterial = caption.font.material;
			}
			GameObject gameObject3 = new GameObject("DreadRifts circle glow");
			gameObject3.transform.SetParent(visual.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = Vector3.up * 1.1f;
			glow = gameObject3.AddComponent<Light>();
			glow.color = Violet;
			glow.range = 8f;
			glow.shadows = LightShadows.None;
		}
	}

	private LineRenderer Line(Transform parent, float width, Color color)
	{
		LineRenderer lineRenderer = new GameObject("DreadRifts circle stroke").AddComponent<LineRenderer>();
		lineRenderer.transform.SetParent(parent, worldPositionStays: false);
		lineRenderer.useWorldSpace = false;
		lineRenderer.sharedMaterial = material;
		float startWidth = (lineRenderer.endWidth = width);
		lineRenderer.startWidth = startWidth;
		Color startColor = (lineRenderer.endColor = color);
		lineRenderer.startColor = startColor;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.alignment = LineAlignment.TransformZ;
		lineRenderer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		return lineRenderer;
	}

	private void Ring(Transform parent, float radius, float width, Color color, float from, float degrees)
	{
		LineRenderer lineRenderer = Line(parent, width, color);
		int num = Math.Max(3, Mathf.CeilToInt(degrees / 3f));
		lineRenderer.loop = degrees >= 360f;
		lineRenderer.positionCount = (lineRenderer.loop ? num : (num + 1));
		for (int i = 0; i < lineRenderer.positionCount; i++)
		{
			float f = (from + degrees * (float)i / (float)num) * ((float)Math.PI / 180f);
			lineRenderer.SetPosition(i, new Vector3(Mathf.Sin(f) * radius, Mathf.Cos(f) * radius, 0f));
		}
	}

	private void Update()
	{
		if (!Plugin.Instance || GUIManager.IsHeadless())
		{
			return;
		}
		RiftClient client = Plugin.Instance.Client;
		RunState run = client.Run;
		CircleAction circleAction = PartyCircle.Action(run);
		bool flag = client.InTrial && run.Id == RunId && run.ArenaId == ArenaId && circleAction != CircleAction.None;
		if ((bool)visual && visual.activeSelf != flag)
		{
			if (run?.Id == RunId && run.ArenaId == ArenaId)
			{
				arena.UpdateObjective(run);
			}
			visual.SetActive(flag);
		}
		if (flag)
		{
			Position position = PartyCircle.Center(run);
			if (position != null)
			{
				transform.position = RiftWire.Vec(position) + Vector3.up * 0.12f;
			}
			Color color = ((circleAction == CircleAction.Start) ? new Color(0.25f, 1f, 0.58f, 1f) : Violet);
			if (circleAction != lastMode && (bool)visual)
			{
				LineRenderer[] componentsInChildren = visual.GetComponentsInChildren<LineRenderer>();
				foreach (LineRenderer lineRenderer in componentsInChildren)
				{
					Color color2 = color;
					color2.a = lineRenderer.startColor.a;
					Color startColor = (lineRenderer.endColor = color2);
					lineRenderer.startColor = startColor;
				}
			}
			lastMode = circleAction;
			float value = Plugin.Instance.EffectsIntensity.Value;
			if ((bool)rotating)
			{
				rotating.localRotation = Quaternion.Euler(0f, Time.time * 7f, 0f);
			}
			if ((bool)glow)
			{
				glow.color = color;
				glow.intensity = (1.25f + 0.25f * Mathf.Sin(Time.time * 2f)) * value;
			}
			if ((bool)caption)
			{
				int num = Enumerable.Count(run.Members, (Member m) => m.Present && m.Connected);
				int num2 = Enumerable.Count(run.Members, (Member m) => m.Present && m.Connected && m.Ready && !m.Dead);
				caption.text = ((circleAction == CircleAction.Start) ? "⟦dr_text_032⟧" : "⟦dr_text_033⟧") + "⟦dr_text_034⟧" + num2 + "/" + num;
				if (run.CircleMessage.Length > 0)
				{
					TextMesh textMesh = caption;
					textMesh.text = textMesh.text + "\n" + run.CircleMessage;
				}
				else if (run.CircleEndsAtMs > 0)
				{
					TextMesh textMesh2 = caption;
					textMesh2.text = textMesh2.text + "\n" + Math.Max(0, (int)Math.Ceiling((double)(run.CircleEndsAtMs - client.ServerNow) / 1000.0));
				}
				caption.text = RiftLocalization.Text(caption.text);
				caption.color = color;
				if ((bool)Camera.main)
				{
					caption.transform.rotation = Camera.main.transform.rotation;
				}
			}
		}
		if (Time.unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = Time.unscaledTime + 0.1f;
		Player localPlayer = Player.m_localPlayer;
		int num3;
		if (flag && (bool)localPlayer && PartyCircle.Contains(run, RiftWire.Pos(localPlayer.transform.position)) && !localPlayer.IsDead() && !localPlayer.IsTeleporting() && !client.Own.Dead && !client.MenuOpen && !Menu.IsVisible())
		{
			object obj = takeInput?.Invoke(localPlayer, null);
			if (obj is bool && (bool)obj)
			{
				num3 = ((Time.timeScale > 0f) ? 1 : 0);
				goto IL_0455;
			}
		}
		num3 = 0;
		goto IL_0455;
		IL_0455:
		bool eligible = (byte)num3 != 0;
		if (flag)
		{
			client.CirclePresence(eligible);
		}
	}

	private void OnDestroy()
	{
		if ((bool)material)
		{
			UnityEngine.Object.Destroy(material);
		}
	}
}
