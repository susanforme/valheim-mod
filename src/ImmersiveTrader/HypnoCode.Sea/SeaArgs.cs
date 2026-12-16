namespace HypnoCode.Sea;

internal sealed class SeaArgs
{
	private readonly string[] words;

	internal readonly Terminal Context;

	internal int Length => words.Length;

	internal string this[int i] => words[i];

	internal SeaArgs(string[] words, Terminal context)
	{
		this.words = words;
		Context = context;
	}

	public static implicit operator SeaArgs(Terminal.ConsoleEventArgs args)
	{
		return new SeaArgs(args.Args, args.Context);
	}
}
