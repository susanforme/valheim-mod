using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

internal static class DummyCommands
{
	private static string F(float v)
	{
		return v.ToString("0.##", CultureInfo.InvariantCulture);
	}

	internal static void Help(Terminal c)
	{
		c.AddString("  it dummy place    - puts a training dummy down in front of you");
		c.AddString("  it dummy remove   - takes away the nearest dummy that was put down by hand (within 8 m)");
		c.AddString("  it dummy list     - the dummies around you (which trader's, or put down by hand)");
		c.AddString("  it camp dummy     - saves the dummy next to you (put down by hand, else the place you stand on) as that trader's dummy place, in ImmersiveTrader-camps.cfg; 'it camp dummy reset' goes back to the place beside the notice board");
	}

	internal static void Handle(string[] args, Terminal c)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : "help");
		Player player = Player.m_localPlayer;
		if (text == "help" || player == null)
		{
			Help(c);
			if (player == null)
			{
				c.AddString("Enter a world first.");
			}
			return;
		}
		switch (text)
		{
		case "list":
		{
			int num = 0;
			foreach (DummyUse item in DummyUse.All.OrderBy((DummyUse d) => (d.transform.position - player.transform.position).sqrMagnitude))
			{
				float num2 = Vector3.Distance(item.transform.position, player.transform.position);
				if (num2 > 200f)
				{
					break;
				}
				string traderId = item.TraderId;
				c.AddString(string.Format("  {0}: {1:0} m away at {2:0.#}, {3:0.#}, {4:0.#}", (traderId.Length > 0) ? ("trader " + traderId) : "put down by hand", num2, item.transform.position.x, item.transform.position.y, item.transform.position.z));
				num++;
			}
			c.AddString((num == 0) ? "No training dummy within 200 m." : $"{num} dummy/dummies. Enabled in the config: {DummyConfig.Enabled.Value}; from reputation level {DummyConfig.MinReputation.Value}.");
			break;
		}
		case "remove":
		{
			DummyUse dummyUse = ByHand(player.transform.position, 8f);
			if (dummyUse == null)
			{
				c.AddString("No dummy put down by hand within 8 m (the traders' own are not removed this way; 'Enabled' in the config switches them off).");
				break;
			}
			Erase(dummyUse.gameObject);
			c.AddString("The dummy was taken away.");
			break;
		}
		case "place":
		{
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("TD_TraderDummy") : null);
			if (gameObject == null)
			{
				c.AddString("The dummy prefab is not there (the game's own training dummy was not found).");
				break;
			}
			Vector3 vector = player.transform.position + player.transform.forward * 2.5f;
			vector.y = TraderNoticeBoard.SurfaceBelow(vector, vector.y + 1.5f, player.transform) + 0.05f;
			UnityEngine.Object.Instantiate(gameObject, vector, Quaternion.Euler(0f, player.transform.eulerAngles.y + 180f, 0f));
			c.AddString($"A dummy stands at {vector.x:0.#}, {vector.y:0.#}, {vector.z:0.#}. Move it by taking it away ('it dummy remove') and placing it again and save its place with 'it camp dummy'.");
			break;
		}
		default:
			c.AddString("Unknown: it dummy " + text);
			Help(c);
			break;
		}
	}

	private static DummyUse? ByHand(Vector3 near, float range)
	{
		return (from d in DummyUse.All
			where d.TraderId.Length == 0 && Vector3.Distance(d.transform.position, near) <= range
			orderby (d.transform.position - near).sqrMagnitude
			select d).FirstOrDefault();
	}

	private static void Erase(GameObject obj)
	{
		ZNetView component = obj.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && ZNetScene.instance != null)
		{
			if (!component.IsOwner())
			{
				component.ClaimOwnership();
			}
			ZNetScene.instance.Destroy(obj);
		}
		else
		{
			UnityEngine.Object.Destroy(obj);
		}
	}

	internal static void Save(string[] args, Terminal c)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		bool flag = args.Length > 2 && args[2].Equals("reset", StringComparison.OrdinalIgnoreCase);
		DummyUse dummyUse = ByHand(localPlayer.transform.position, 8f);
		Transform transform = ((dummyUse != null) ? dummyUse.transform : localPlayer.transform);
		DummySpot dummySpot = DummySpot.Nearest(transform.position, 120f);
		if (dummySpot == null || dummySpot.transform.parent == null)
		{
			c.AddString("No camp within 120 m.");
			return;
		}
		string id = dummySpot.TraderId;
		string text;
		if (flag)
		{
			text = "";
		}
		else
		{
			TraderCampBlueprint traderCampBlueprint = TraderCampBlueprint.Nearest(transform.position, 120f);
			if (traderCampBlueprint != null && traderCampBlueprint.TraderId == id && traderCampBlueprint.ToFile(transform.position, transform.eulerAngles.y, out CampLayout.Placement _, out Vector3 file, out float fileYaw))
			{
				text = "dummy    ; " + id + " ; file ; " + F(file.x) + " ; " + F(file.y) + " ; " + F(file.z) + " ; " + F(fileYaw);
			}
			else
			{
				Vector3 vector = dummySpot.transform.parent.InverseTransformPoint(transform.position);
				float num = Mathf.Repeat(transform.eulerAngles.y - dummySpot.transform.parent.eulerAngles.y, 360f);
				text = "dummy    ; " + id + " ; " + F(vector.x) + " ; " + F(vector.z) + " ; " + F(num);
				dummySpot.Relocate(new Vector3(vector.x, 0f, vector.z), num);
			}
		}
		List<string> list = File.ReadAllLines(CampBlueprintConfig.FilePath).ToList();
		int num2 = list.FindIndex((string l) =>
		{
			string[] array = (from x in l.Split(';')
				select x.Trim()).ToArray();
			return array != null && array.Length > 1 && array[0] == "dummy" && array[1] == id;
		});
		if (text.Length == 0)
		{
			if (num2 >= 0)
			{
				list.RemoveAt(num2);
			}
		}
		else if (num2 >= 0)
		{
			list[num2] = text;
		}
		else
		{
			list.Add(text);
		}
		File.WriteAllLines(CampBlueprintConfig.FilePath, list);
		if (dummyUse != null && !flag)
		{
			Erase(dummyUse.gameObject);
		}
		int num3 = TraderCampBlueprint.RebuildAll();
		c.AddString(flag ? $"{id}: the dummy goes back to the place beside the notice board ({num3} camp(s) rebuilt)." : $"Saved: {text} ({num3} camp(s) rebuilt). Send this line to keep it as the default.");
	}
}
