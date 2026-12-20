using System;
using System.Collections.Generic;
using EpicLoot.Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class ShippedDefaults
{
	private readonly string template;

	private readonly Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly Dictionary<string, JObject> roots = new Dictionary<string, JObject>(StringComparer.Ordinal);

	internal ShippedDefaults(string balanceTemplate)
	{
		template = BalancePreset.Normalize(balanceTemplate);
	}

	internal JObject Root(string file)
	{
		if (roots.TryGetValue(file, out var value))
		{
			return value;
		}
		string text = Text(file);
		try
		{
			value = ((text != null) ? JObject.Parse(text) : null);
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not parse the shipped " + file + ": " + ex.Message);
			value = null;
		}
		roots[file] = value;
		return value;
	}

	internal T Typed<T>(string file) where T : class
	{
		string text = Text(file);
		if (text == null)
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<T>(text);
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not read the shipped " + file + ": " + ex.Message);
			return null;
		}
	}

	internal JToken Token(string file, string path)
	{
		return Root(file)?.SelectToken(path);
	}

	private string Text(string file)
	{
		if (texts.TryGetValue(file, out var value))
		{
			return value;
		}
		string filename = (ELConfig.IsBalanceTemplateFile(file) ? ("EpicLoot.config.overhauls." + template + "." + file) : ("EpicLoot.config." + file));
		try
		{
			value = EpicLoot.ReadEmbeddedResourceFile(filename);
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not read the shipped " + file + ": " + ex.Message);
			value = null;
		}
		texts[file] = value;
		return value;
	}
}
