using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

// Only these factors cross the wire. Geometry, paint, recipe and tool flags come from
// the recipient's registered prefab and server settings, never from a client settings blob.
internal readonly struct Brush(Tool tool, Vector3 point, float radiusDelta, float edge, float lift)
{
	internal readonly Tool Tool = tool;
	internal readonly Vector3 Point = point;
	private readonly float size = radiusDelta, hardness = edge, height = lift;
	private static readonly MethodInfo Copy = AccessTools.Method(typeof(object), "MemberwiseClone");
	private TerrainOp.Settings Source => Tool.Operation.m_settings;
	internal float Range => Tool.Square ? 1f : Radius(Source.GetRadius());
	private float Radius(float value) => Mathf.Clamp(value + size, .5f, TerrainModule.MaxRadius.Value);
	internal float Footprint => (Tool.Square ? 1.415f : Range) * TerrainModule.CheckRadius.Value;

	internal bool Valid()
	{
		if (Tool == null || !Tool.Allowed || !Tool.Operation ||
			!(Math.Abs(Point.x) <= 20000 && Math.Abs(Point.y) < 2000 && Math.Abs(Point.z) <= 20000 &&
			  Math.Abs(size) <= 40 && Math.Abs(hardness) <= 30 && height >= 0 && height <= 1)) return false;
		if (Tool.Square && (size != 0 || hardness != 0 || Point.x != Mathf.Round(Point.x) || Point.z != Mathf.Round(Point.z))) return false;
		if (!TerrainModule.Radius.Value && size != 0 || !TerrainModule.Sharpness.Value && hardness != 0) return false;
		if (!Tool.Precise && height != 0 || Mathf.Abs(height * 20 - Mathf.Round(height * 20)) > .001f) return false;
		return true;
	}

	internal bool AreaAllowed()
	{
		if (Location.IsInsideNoBuildLocation(Point)) return false;
		float radius = Footprint;
		if (radius <= 0) return true;
		for (int i = 0; i < 16; i++)
		{
			float a = i * Mathf.PI / 8;
			if (Location.IsInsideNoBuildLocation(Point + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius)) return false;
		}
		return true;
	}

	internal TerrainOp.Settings Make()
	{
		var s = (TerrainOp.Settings)Copy.Invoke(Source, null);
		if (s.m_level) s.m_levelRadius = Tool.Square ? 1 : Radius(s.m_levelRadius);
		if (s.m_raise) s.m_raiseRadius = Tool.Square ? 1 : Radius(s.m_raiseRadius);
		if (s.m_smooth) s.m_smoothRadius = Tool.Square ? 1 : Radius(s.m_smoothRadius);
		if (s.m_paintCleared) s.m_paintRadius = Tool.Square ? 1 : Radius(s.m_paintRadius);
		if (Tool.Precise) s.m_raiseDelta = height;
		if (hardness != 0)
		{
			if (s.m_smooth) s.m_smoothPower = Mathf.Clamp(s.m_smoothPower + hardness, 1f, 30f);
			if (s.m_raise) s.m_raisePower = Mathf.Clamp(s.m_raisePower - hardness, .05f, 1f);
		}
		return s;
	}

	internal void Write(ZPackage packet)
	{
		packet.Write(Tool.Key);
		packet.Write(Point);
		packet.Write(size);
		packet.Write(hardness);
		packet.Write(height);
	}

	internal static Brush Read(ZPackage packet) => new(TerrainCatalog.Find(packet.ReadInt()),
		packet.ReadVector3(), packet.ReadSingle(), packet.ReadSingle(), packet.ReadSingle());
}
