using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevWay
{
	private readonly List<Vector3> path = new List<Vector3>();

	private float findAt;

	private Vector3 goal;

	internal void Step(BaseAI ai, Vector3 to)
	{
		Vector3 position = ai.transform.position;
		if (Time.time >= findAt || (goal - to).sqrMagnitude > 0.25f)
		{
			findAt = Time.time + 3f;
			goal = to;
			if (Pathfinding.instance == null || !Pathfinding.instance.GetPath(position, to, path, ai.m_pathAgentType))
			{
				path.Clear();
			}
		}
		while (path.Count > 0 && Flat(path[0] - position) < ((path.Count == 1) ? 0.25f : 0.5f))
		{
			path.RemoveAt(0);
		}
		Vector3 vector = ((path.Count > 0) ? path[0] : to);
		if (path.Count == 0 && (Flat(to - position) < 0.2f || Flat(to - position) > 1.5f || Mathf.Abs(to.y - position.y) > 1.2f))
		{
			ai.StopMoving();
			return;
		}
		Vector3 vector2 = vector - position;
		vector2.y = 0f;
		ai.MoveTowards(vector2.normalized, run: false);
	}

	private static float Flat(Vector3 v)
	{
		return Mathf.Sqrt(v.x * v.x + v.z * v.z);
	}
}
