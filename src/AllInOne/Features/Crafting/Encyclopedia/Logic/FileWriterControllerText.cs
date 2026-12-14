namespace VNEI.Logic;

public class FileWriterControllerText : FileWriterController
{
	public override string Name => "vnei_export_text";

	public override void Run(string[] args)
	{
		if (!Plugin.Active) return;
		FileWriter.PrintSimpleTextFile(FileWriterController.GetItems());
	}
}
