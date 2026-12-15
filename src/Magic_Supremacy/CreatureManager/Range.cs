using JetBrains.Annotations;

namespace CreatureManager;

[PublicAPI]
public struct Range(float min, float max)
{
	public float min = min;
	public float max = max;
}
