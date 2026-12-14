using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal interface ITerrainPath
{
	float Length { get; }

	float SlopeDegrees { get; }

	float EstimatedArea { get; }

	Vector3 Centre { get; }

	float Radius { get; }

	void GetBounds(out float minX, out float maxX, out float minZ, out float maxZ);

	bool Sample(float worldX, float worldZ, out float weight, out float surface);

	float PaintWeight(float worldX, float worldZ);

	IEnumerable<Vector3> AccessPoints();
}
