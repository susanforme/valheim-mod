using System.Collections.Generic;
using System.Linq;

namespace VNEI.Logic;

public class FileWriterControllerYAML : FileWriterController
{
	public override string Name => "vnei_export_yaml";

	public override void Run(string[] args)
	{
		if (!Plugin.Active) return;
		Log.LogInfo("args '" + string.Join("' '", args) + "'");
		List<string> itemNamesFilterExcluded = ((args.Length != 0) ? args[0].Split(new char[1] { ',' }).ToList() : new List<string>());
		List<string> modNamesFilterExcluded = ((args.Length > 1) ? args[1].Split(new char[1] { ',' }).ToList() : new List<string>());
		List<string> modNamesFilterInclude = ((args.Length > 2) ? args[2].Split(new char[1] { ',' }).ToList() : new List<string>());
		FileWriter.PrintCLLCItemConfigYaml(FileWriterController.GetItems(), itemNamesFilterExcluded, modNamesFilterExcluded, modNamesFilterInclude);
	}
}
