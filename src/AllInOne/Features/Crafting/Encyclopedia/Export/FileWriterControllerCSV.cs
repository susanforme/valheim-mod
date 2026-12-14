using System.Collections.Generic;

namespace VNEI.Logic;

public class FileWriterControllerCSV : FileWriterController
{
	public override string Name => "vnei_export_csv";

	public override void Run(string[] args)
	{
		if (!Plugin.Active) return;
		FileWriter.PrintCSVFile(separator: ((args.Length != 0) ? args[0] : string.Empty) switch
		{
			"comma" => ",",
			"tab" => "\t",
			"semicolon" => ";",
			_ => ",",
		}, items: FileWriterController.GetItems());
	}

	public override List<string> CommandOptionList()
	{
		return new List<string> { "comma", "semicolon", "tab" };
	}
}
