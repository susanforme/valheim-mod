using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Utils;

internal class ShapedProjector : MonoBehaviour
{
	internal enum ProjectorShape
	{
		Circle,
		Square
	}

	private static GameObject _segment;

	private ProjectorShape Shape;

	private float Radius = 10f;

	private float DepthRadius = 10f;

	private int Rotation;

	private float Slope;

	private RingProjector Circle;

	private SquareProjector Square;

	private static GameObject SelectionSegment
	{
		get
		{
			if (!_segment)
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab("piece_workbench");
				_segment = Object.Instantiate(prefab.GetComponentInChildren<CircleProjector>().m_prefab);
				_segment.SetActive(value: false);
			}
			return _segment;
		}
	}

	public void Enable()
	{
		if (Shape == ProjectorShape.Circle && Circle == null)
		{
			Circle = base.gameObject.AddComponent<RingProjector>();
			Circle.prefab = SelectionSegment;
			Circle.prefab.SetActive(value: true);
			Circle.radius = Radius;
			Circle.rotation = Rotation;
			Circle.slope = Slope;
		}
		if (Shape == ProjectorShape.Square && Square == null)
		{
			Square = base.gameObject.AddComponent<SquareProjector>();
			Square.prefab = SelectionSegment;
			Square.radius = Radius;
			Square.depthRadius = DepthRadius;
			Square.rotation = Rotation;
			Square.slope = Slope;
		}
	}

	public void Disable()
	{
		if (Circle != null)
		{
			Object.DestroyImmediate(Circle);
		}
		if (Square != null)
		{
			Square.StopProjecting();
			Object.DestroyImmediate(Square);
		}
	}

	public bool IsEnabled()
	{
		if (Shape == ProjectorShape.Circle && Circle != null)
		{
			return true;
		}
		if (Shape == ProjectorShape.Square && Square != null)
		{
			return true;
		}
		return false;
	}

	public void ToggleEnabled()
	{
		if (IsEnabled())
		{
			Disable();
		}
		else
		{
			Enable();
		}
	}

	public void SwitchShape()
	{
		if (Shape == ProjectorShape.Circle)
		{
			SetShape(ProjectorShape.Square);
		}
		else if (Shape == ProjectorShape.Square)
		{
			SetShape(ProjectorShape.Circle);
		}
	}

	public void SetShape(ProjectorShape newShape)
	{
		if (Shape != newShape)
		{
			Disable();
			Shape = newShape;
			Enable();
		}
	}

	public ProjectorShape GetShape()
	{
		return Shape;
	}

	public Vector3 GetPosition()
	{
		return base.transform.position;
	}

	public void SetRadius(float newRadius)
	{
		SetRadius(newRadius, newRadius);
	}

	public void SetRadius(float newRadius, float newDepthRadius)
	{
		Radius = newRadius;
		DepthRadius = newDepthRadius;
		if (Shape == ProjectorShape.Circle && Circle != null)
		{
			Circle.radius = Radius;
		}
		if (Shape == ProjectorShape.Square && Square != null)
		{
			Square.radius = Radius;
			Square.depthRadius = DepthRadius;
		}
	}

	public float GetRadius()
	{
		return Radius;
	}

	public float GetDepthRadius()
	{
		return DepthRadius;
	}

	public float GetOuterRadius()
	{
		if (Shape == ProjectorShape.Square)
		{
			return Mathf.Sqrt(Radius * Radius + DepthRadius * DepthRadius);
		}
		return Radius;
	}

	public void SetRotation(int newRotation)
	{
		Rotation = newRotation;
		if (Shape == ProjectorShape.Circle && Circle != null)
		{
			Circle.rotation = Rotation;
		}
		if (Shape == ProjectorShape.Square && Square != null)
		{
			Square.rotation = Rotation;
		}
	}

	public int GetRotation()
	{
		return Rotation;
	}

	public void SetSlope(float newSlope)
	{
		Slope = newSlope;
		if (Shape == ProjectorShape.Circle && Circle != null)
		{
			Circle.slope = Slope;
		}
		if (Shape == ProjectorShape.Square && Square != null)
		{
			Square.slope = Slope;
		}
	}

	public float GetSlope()
	{
		return Slope;
	}

	public void EnableMask()
	{
		if (Shape == ProjectorShape.Circle && Circle != null && (int)Circle.mask != 2048)
		{
			Circle.mask = 2048;
		}
		if (Shape == ProjectorShape.Square && Square != null && (int)Square.mask != 2048)
		{
			Square.mask = 2048;
		}
	}

	public void DisableMask()
	{
		if (Shape == ProjectorShape.Circle && Circle != null && (int)Circle.mask != 0)
		{
			Circle.mask = 0;
		}
		if (Shape == ProjectorShape.Square && Square != null && (int)Square.mask != 0)
		{
			Square.mask = 0;
		}
	}
}
