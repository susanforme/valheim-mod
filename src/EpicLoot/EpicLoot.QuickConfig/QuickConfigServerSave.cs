using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Common;
using EpicLoot.Config;
using Jotunn.Entities;
using Jotunn.Managers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigServerSave
{
	private enum Stage
	{
		Fetching,
		Writing,
		AwaitingPush
	}

	private sealed class FileEdit
	{
		internal string File;

		internal string Hash;

		internal string Text;
	}

	private sealed class Operation
	{
		internal int Id;

		internal Stage Stage;

		internal float Deadline;

		internal StagedConfig Staged;

		internal StagedConfig Baseline;

		internal List<string> Files;

		internal string Template;

		internal Action<ServerSaveResult> Done;

		internal readonly ServerSaveResult Result = new ServerSaveResult();

		internal readonly HashSet<string> Arrived = new HashSet<string>(StringComparer.Ordinal);

		internal readonly HashSet<string> Awaited = new HashSet<string>(StringComparer.Ordinal);
	}

	private sealed class TimeoutWatch : MonoBehaviour
	{
		public void Update()
		{
			CheckTimeout();
		}
	}

	private const byte FetchRequest = 1;

	private const byte FetchReply = 2;

	private const byte WriteRequest = 3;

	private const byte WriteReply = 4;

	private const float ReplyTimeout = 20f;

	private const float PushTimeout = 15f;

	private static CustomRPC rpc;

	private static Operation current;

	private static int lastId;

	private static GameObject watch;

	internal static bool Busy => current != null;

	internal static void Init()
	{
		if (rpc == null)
		{
			rpc = NetworkManager.Instance.AddRPC("epicloot_quickconfig_RPC", OnServerReceive, OnClientReceive);
			ELConfig.ServerConfigApplied += OnServerConfigApplied;
		}
	}

	internal static bool Begin(StagedConfig staged, StagedConfig baseline, string rewriteTemplate, Action<ServerSaveResult> done)
	{
		if (rpc == null || current != null || ZNet.instance == null || ZNet.instance.IsServer() || ZRoutedRpc.instance == null)
		{
			return false;
		}
		Operation operation = new Operation
		{
			Id = ++lastId,
			Staged = new StagedConfig(),
			Baseline = new StagedConfig(),
			Template = rewriteTemplate,
			Done = done
		};
		operation.Staged.CopyFrom(staged);
		operation.Baseline.CopyFrom(baseline);
		operation.Files = (from file in staged.DirtyJsonFiles(baseline)
			where rewriteTemplate == null || !ELConfig.IsBalanceTemplateFile(file)
			select file).ToList();
		current = operation;
		EnsureWatch();
		if (operation.Files.Count == 0)
		{
			SendWrite(operation, new List<FileEdit>());
		}
		else
		{
			SendFetch(operation);
		}
		return true;
	}

	private static void SendFetch(Operation op)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(op.Id);
		zPackage.Write(op.Files.Count);
		foreach (string file in op.Files)
		{
			zPackage.Write(file);
		}
		Send(op, Stage.Fetching, zPackage);
	}

	private static void SendWrite(Operation op, List<FileEdit> edits)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)3);
		zPackage.Write(op.Id);
		zPackage.Write(op.Template ?? "");
		zPackage.Write(edits.Count);
		foreach (FileEdit edit in edits)
		{
			zPackage.Write(edit.File);
			zPackage.Write(edit.Hash);
			zPackage.Write(edit.Text);
		}
		op.Arrived.Clear();
		Send(op, Stage.Writing, zPackage);
	}

	private static void Send(Operation op, Stage stage, ZPackage package)
	{
		op.Stage = stage;
		op.Deadline = Time.unscaledTime + 20f;
		rpc.SendPackage(ZRoutedRpc.instance.GetServerPeerID(), package);
	}

	private static IEnumerator OnClientReceive(long sender, ZPackage package)
	{
		if (!ServerConfigSession.FromServer(sender)) yield break;
		try
		{
			HandleReply(package);
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce($"Quick Configure could not read the server's reply: {ex}");
			Fail(current, "The server's reply could not be read: " + ex.Message);
		}
		yield break;
	}

	private static void HandleReply(ZPackage package)
	{
		byte b = package.ReadByte();
		int num = package.ReadInt();
		Operation operation = current;
		if (operation == null || operation.Id != num)
		{
			EpicLoot.LogWarningForce("Quick Configure: the server answered a save after this game had stopped waiting for it.");
			return;
		}
		switch (b)
		{
		case 2:
			OnFetched(operation, package);
			break;
		case 4:
			OnWritten(operation, package);
			break;
		}
	}

	private static void OnFetched(Operation op, ZPackage package)
	{
		string text = package.ReadString();
		if (text.Length > 0)
		{
			Fail(op, text);
			return;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		int num = package.ReadInt();
		for (int i = 0; i < num; i++)
		{
			string key = package.ReadString();
			dictionary[key] = package.ReadString();
		}
		List<FileEdit> list = new List<FileEdit>();
		foreach (string file in op.Files)
		{
			if (!dictionary.TryGetValue(file, out var value))
			{
				op.Result.Failures.Add(file + " was not found in the server's baseconfig folder.");
				continue;
			}
			try
			{
				JObject jObject = JObject.Parse(value);
				int num2 = JsonConfigEdits.ApplyStaged(jObject, file, op.Staged, op.Baseline);
				list.Add(new FileEdit
				{
					File = file,
					Hash = ConfigVersionState.HashConfigText(value),
					Text = jObject.ToString(Formatting.Indented)
				});
				EpicLoot.Log($"Quick Configure: sending {num2} value(s) of {file} to the server.");
			}
			catch (Exception ex)
			{
				EpicLoot.LogWarningForce($"Quick Configure could not apply the changes to the server's {file}: {ex}");
				op.Result.Failures.Add(file + " was not saved: " + ex.Message);
			}
		}
		if (list.Count == 0 && op.Template == null)
		{
			Finish(op);
		}
		else
		{
			SendWrite(op, list);
		}
	}

	private static void OnWritten(Operation op, ZPackage package)
	{
		op.Result.Rewritten = package.ReadBool();
		List<string> list = ReadList(package);
		op.Result.Notes.AddRange(ReadList(package));
		op.Result.Failures.AddRange(ReadList(package));
		foreach (string item in list)
		{
			op.Awaited.Add(item);
		}
		if (op.Result.Rewritten)
		{
			op.Awaited.UnionWith(ELConfig.BalanceTemplateFiles);
		}
		op.Stage = Stage.AwaitingPush;
		op.Deadline = Time.unscaledTime + 15f;
		Settle(op);
	}

	private static void OnServerConfigApplied(string file)
	{
		Operation operation = current;
		if (operation != null && operation.Stage != Stage.Fetching)
		{
			operation.Arrived.Add(file);
			if (operation.Stage == Stage.AwaitingPush)
			{
				Settle(operation);
			}
		}
	}

	private static void Settle(Operation op)
	{
		foreach (string item in op.Awaited.Where(op.Arrived.Contains).ToList())
		{
			op.Awaited.Remove(item);
			op.Result.Written.Add(item);
		}
		if (op.Awaited.Count == 0)
		{
			Finish(op);
		}
	}

	private static void Fail(Operation op, string failure)
	{
		if (op != null)
		{
			op.Result.Failures.Add(failure);
			Finish(op);
		}
	}

	private static void Finish(Operation op)
	{
		if (op == null || current != op)
		{
			return;
		}
		current = null;
		try
		{
			op.Done?.Invoke(op.Result);
		}
		catch (Exception arg)
		{
			EpicLoot.LogErrorForce($"Quick Configure failed to finish a save on the server: {arg}");
		}
	}

	private static void CheckTimeout()
	{
		Operation operation = current;
		if (operation == null)
		{
			return;
		}
		if (ZNet.instance == null)
		{
			Fail(operation, "The connection to the server closed before it answered.");
		}
		else if (!(Time.unscaledTime < operation.Deadline))
		{
			switch (operation.Stage)
			{
			case Stage.Fetching:
				Fail(operation, $"The server did not answer within {20f:0} seconds, so nothing was saved there.");
				break;
			case Stage.Writing:
				Fail(operation, $"The server did not answer within {20f:0} seconds. It may still apply the changes; " + "reopen the panel to see what it has.");
				break;
			default:
				Fail(operation, "The server saved " + string.Join(", ", operation.Awaited) + " but has not sent it back to this game yet. Reopen the panel to see what it has.");
				break;
			}
		}
	}

	private static void EnsureWatch()
	{
		if (!(watch != null))
		{
			watch = new GameObject("EpicLoot_QuickConfigServerSave");
			UnityEngine.Object.DontDestroyOnLoad(watch);
			watch.AddComponent<TimeoutWatch>();
		}
	}

	private static IEnumerator OnServerReceive(long sender, ZPackage package)
	{
		ZPackage zPackage = null;
		try
		{
			zPackage = HandleRequest(sender, package);
		}
		catch (Exception arg)
		{
			EpicLoot.LogErrorForce($"Quick Configure could not handle a request from {Describe(sender)}: {arg}");
		}
		if (zPackage != null)
		{
			rpc.SendPackage(sender, zPackage);
		}
		yield break;
	}

	private static ZPackage HandleRequest(long sender, ZPackage request)
	{
		byte b = request.ReadByte();
		int id = request.ReadInt();
		string refused = RefusalFor(sender);
		switch (b)
		{
		case 1:
			return Fetch(id, request, refused);
		case 3:
			return Write(id, sender, request, refused);
		default:
			EpicLoot.LogWarningForce($"Quick Configure: {Describe(sender)} sent an unknown request ({b}).");
			return null;
		}
	}

	private static string RefusalFor(long sender)
	{
		string text = ZNet.instance.GetPeer(sender)?.m_socket?.GetHostName();
		if (!string.IsNullOrEmpty(text) && ZNet.instance.IsAdmin(text))
		{
			return null;
		}
		EpicLoot.LogWarningForce("Quick Configure: " + Describe(sender) + " is not on the admin list; their request to change the config files was refused.");
		return "Only a server admin can change these settings, and this server does not list you as one.";
	}

	private static ZPackage Fetch(int id, ZPackage request, string refused)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)2);
		zPackage.Write(id);
		if (refused != null)
		{
			zPackage.Write(refused);
			return zPackage;
		}
		List<(string, string)> list = new List<(string, string)>();
		int num = request.ReadInt();
		for (int i = 0; i < num; i++)
		{
			string text = request.ReadString();
			string text2 = (IsEditable(text) ? ReadFile(text) : null);
			if (text2 != null)
			{
				list.Add((text, text2));
			}
		}
		zPackage.Write("");
		zPackage.Write(list.Count);
		foreach (var (data, data2) in list)
		{
			zPackage.Write(data);
			zPackage.Write(data2);
		}
		return zPackage;
	}

	private static ZPackage Write(int id, long sender, ZPackage request, string refused)
	{
		bool flag = false;
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		if (refused != null)
		{
			list3.Add(refused);
		}
		else
		{
			string text = request.ReadString();
			List<FileEdit> list4 = new List<FileEdit>();
			int num = request.ReadInt();
			for (int i = 0; i < num; i++)
			{
				list4.Add(new FileEdit
				{
					File = request.ReadString(),
					Hash = request.ReadString(),
					Text = request.ReadString()
				});
			}
			if (text.Length > 0)
			{
				flag = RewriteTemplateFiles(text, list2, list3);
			}
			Dictionary<string, string> previous = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (FileEdit item in list4.Where((FileEdit edit) => !IsEditable(edit.File)))
			{
				EpicLoot.LogWarningForce("Quick Configure: " + Describe(sender) + " sent '" + item.File + "', which is not a file it edits; ignored.");
				list3.Add(item.File + " is not a file Quick Configure edits.");
			}
			string[] jsonFileOrder = StagedConfig.JsonFileOrder;
			foreach (string file in jsonFileOrder)
			{
				foreach (FileEdit item2 in list4.Where((FileEdit edit) => edit.File == file))
				{
					WriteFile(item2, previous, list, list2, list3);
				}
			}
			if (list.Count > 0)
			{
				RestoreUnreadable(ELConfig.ReloadBaseConfigsFromDisk(list), previous, list, list2, list3);
			}
			EpicLoot.LogForce("Quick Configure: " + Describe(sender) + " saved " + ((list.Count > 0) ? string.Join(", ", list) : "no files") + (flag ? " and rewrote the balance template files" : "") + ((list3.Count > 0) ? ("; refused: " + string.Join(" ", list3)) : "."));
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)4);
		zPackage.Write(id);
		zPackage.Write(flag);
		WriteList(zPackage, list);
		WriteList(zPackage, list2);
		WriteList(zPackage, list3);
		return zPackage;
	}

	private static bool RewriteTemplateFiles(string template, List<string> notes, List<string> failures)
	{
		string text = BalancePreset.Normalize(ELConfig.BalanceConfigurationType.Value);
		if (text != BalancePreset.Normalize(template))
		{
			failures.Add("The server's Balance Template is " + text + ", not " + template + ", so its template files were not rewritten. Save again once the setting has reached the server.");
			return false;
		}
		if (BalancePreset.ApplyOverhaulRewrite(backupFirst: true, out var message))
		{
			notes.Add(message);
			return true;
		}
		failures.Add(message);
		return false;
	}

	private static void WriteFile(FileEdit edit, Dictionary<string, string> previous, List<string> written, List<string> notes, List<string> failures)
	{
		string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), edit.File);
		try
		{
			if (!File.Exists(path))
			{
				failures.Add(edit.File + " was not found in the server's baseconfig folder.");
				return;
			}
			string text = File.ReadAllText(path);
			if (ConfigVersionState.HashConfigText(text) != edit.Hash)
			{
				failures.Add(edit.File + " changed on the server while you were saving, so it was left alone. Save again to apply your changes to the new copy.");
				return;
			}
			File.WriteAllText(path, JObject.Parse(edit.Text).ToString(Formatting.Indented));
			previous[edit.File] = text;
			written.Add(edit.File);
			notes.Add(edit.File + " saved on the server.");
			string text2 = JsonConfigEdits.PatchedNote(edit.File);
			if (text2 != null)
			{
				EpicLoot.LogWarningForce("Quick Configure: " + text2);
				notes.Add(text2);
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce($"Quick Configure could not write {edit.File}: {ex}");
			failures.Add(edit.File + " was not saved on the server: " + ex.Message);
		}
	}

	private static void RestoreUnreadable(List<string> unreadable, Dictionary<string, string> previous, List<string> written, List<string> notes, List<string> failures)
	{
		foreach (string item in unreadable)
		{
			written.Remove(item);
			notes.Remove(item + " saved on the server.");
			string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), item);
			try
			{
				File.WriteAllText(path, previous[item]);
				ConfigFileReloader.MarkApplied(path);
				failures.Add(item + " could not be loaded after the change, so the server put the previous file back. Its log has the details.");
			}
			catch (Exception ex)
			{
				EpicLoot.LogErrorForce($"Quick Configure could not put the previous {item} back: {ex}");
				failures.Add(item + " could not be loaded after the change, and the previous file could not be put back: " + ex.Message);
			}
		}
	}

	private static bool IsEditable(string file)
	{
		return Array.IndexOf(StagedConfig.JsonFileOrder, file) >= 0;
	}

	private static string ReadFile(string file)
	{
		string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), file);
		try
		{
			return File.Exists(path) ? File.ReadAllText(path) : null;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Quick Configure could not read " + file + ": " + ex.Message);
			return null;
		}
	}

	private static string Describe(long sender)
	{
		ZNetPeer zNetPeer = ((ZNet.instance != null) ? ZNet.instance.GetPeer(sender) : null);
		if (zNetPeer == null)
		{
			return $"peer {sender}";
		}
		return zNetPeer.m_playerName + " (" + zNetPeer.m_socket?.GetHostName() + ")";
	}

	private static void WriteList(ZPackage package, List<string> values)
	{
		package.Write(values.Count);
		foreach (string value in values)
		{
			package.Write(value);
		}
	}

	private static List<string> ReadList(ZPackage package)
	{
		int num = package.ReadInt();
		List<string> list = new List<string>(num);
		for (int i = 0; i < num; i++)
		{
			list.Add(package.ReadString());
		}
		return list;
	}
}
