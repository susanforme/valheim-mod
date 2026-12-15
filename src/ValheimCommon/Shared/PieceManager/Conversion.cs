using BepInEx.Configuration;
using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class Conversion
{
	internal class ConversionConfig
	{
		public ConfigEntry<string> input;
		public ConfigEntry<string> output;
	}

	public string Input;
	public string Output;
	internal ConversionConfig config;
	public Conversion(BuildPiece conversionPiece)
	{
		conversionPiece.Conversions.Add(this);
	}
}
