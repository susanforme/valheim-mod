using System.Text;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class LabHud : MonoBehaviour
{
	private static LabHud instance;

	private string text = "";

	private float next;

	internal static bool On => instance != null;

	internal static bool Toggle()
	{
		if (instance != null)
		{
			Object.Destroy(instance.gameObject);
			instance = null;
			return false;
		}
		GameObject gameObject = new GameObject("TD_SeaLabHud");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<LabHud>();
		return true;
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.5f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			text = "no player";
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("SEA LAB  ").Append(SeaProgress.Describe()).Append("\n");
		int num = 0;
		float num2 = float.MaxValue;
		string value = "-";
		foreach (SeaCorsair item in SeaCorsair.All)
		{
			if (!(item == null))
			{
				num++;
				float num3 = Vector3.Distance(item.transform.position, localPlayer.transform.position);
				if (num3 < num2)
				{
					num2 = num3;
					value = Utils.GetPrefabName(item.gameObject);
				}
			}
		}
		stringBuilder.Append("corsairs ").Append(num);
		if (num > 0)
		{
			stringBuilder.Append("  nearest ").Append(value).Append(" ")
				.Append(num2.ToString("0"))
				.Append(" m");
		}
		stringBuilder.Append("\n");
		foreach (PirateShip item2 in PirateShip.All)
		{
			if (item2 != null)
			{
				stringBuilder.Append(item2.Status()).Append("\n");
			}
		}
		SeaEventClient seaEventClient = SeaEventClient.Instance;
		if (seaEventClient != null && seaEventClient.Inside >= 0)
		{
			stringBuilder.Append("in the storm of event #").Append(seaEventClient.Inside).Append("\n");
		}
		text = stringBuilder.ToString().TrimEnd();
	}

	private void OnGUI()
	{
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.box)
		{
			alignment = TextAnchor.UpperLeft,
			fontSize = 13,
			wordWrap = false
		};
		GUIContent content = new GUIContent(text);
		Vector2 vector = gUIStyle.CalcSize(content);
		GUI.Box(new Rect(10f, 10f, vector.x + 12f, vector.y + 8f), content, gUIStyle);
	}
}
