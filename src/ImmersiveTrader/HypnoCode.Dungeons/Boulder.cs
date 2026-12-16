using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Boulder : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "boulder";

	internal Vector3 Hole;

	internal Vector3 Stop;

	internal float Radius = 1.4f;

	internal Vector3 TripCentre;

	internal Vector3 TripSize;

	internal float Damage = 60f;

	private GameObject rock;

	private SphereCollider body;

	private bool landed;

	private bool announced;

	private const float Gravity = 14f;

	private const float Roll = 1.4f;

	private void Start()
	{
		rock = new GameObject("BoulderBody");
		rock.transform.SetParent(transform, worldPositionStays: false);
		rock.transform.localPosition = Hole;
		GameObject gameObject = Scenery.Decor("Rock_3", rock.transform, Vector3.zero, Quaternion.identity, Vector3.one);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung boulder: no rock prefab.");
			return;
		}
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		if (componentsInChildren.Length != 0)
		{
			Bounds bounds = componentsInChildren[0].bounds;
			Renderer[] array = componentsInChildren;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			float num = Mathf.Max(bounds.extents.x, Mathf.Max(bounds.extents.y, bounds.extents.z));
			if (num > 0.01f)
			{
				gameObject.transform.localScale = Vector3.one * (Radius / num);
			}
			Bounds bounds2 = componentsInChildren[0].bounds;
			array = componentsInChildren;
			foreach (Renderer renderer2 in array)
			{
				bounds2.Encapsulate(renderer2.bounds);
			}
			gameObject.transform.position += rock.transform.position - bounds2.center;
		}
		body = rock.AddComponent<SphereCollider>();
		body.radius = Radius;
		body.enabled = false;
		int num2 = LayerMask.NameToLayer("piece");
		if (num2 >= 0)
		{
			rock.layer = num2;
		}
	}

	private bool Tripped()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			return false;
		}
		Vector3 vector = transform.InverseTransformPoint(localPlayer.transform.position) - TripCentre;
		if (Mathf.Abs(vector.x) < TripSize.x / 2f && Mathf.Abs(vector.z) < TripSize.z / 2f && vector.y > -1f)
		{
			return vector.y < 3f;
		}
		return false;
	}

	private void Update()
	{
		if (rock == null || State == null || !State.Valid)
		{
			return;
		}
		long num = State.GetLong(State.K(Id, "fired"), 0L);
		if (num == 0L)
		{
			rock.transform.localPosition = Hole;
			if (body != null)
			{
				body.enabled = false;
			}
			landed = (announced = false);
			if (Tripped())
			{
				State.Set(State.K(Id, "fired"), RoomState.Now());
			}
			return;
		}
		double num2 = RoomState.Since(num);
		float num3 = Mathf.Max(0f, Hole.y - Stop.y);
		float num4 = Mathf.Sqrt(2f * num3 / 14f);
		Quaternion localRotation = Quaternion.identity;
		Vector3 localPosition;
		if (num2 < (double)num4)
		{
			float y = Hole.y - 7f * (float)(num2 * num2);
			localPosition = new Vector3(Hole.x, y, Hole.z);
		}
		else
		{
			float num5 = Mathf.Clamp01((float)((num2 - (double)num4) / 1.399999976158142));
			num5 = 1f - (1f - num5) * (1f - num5);
			Vector3 vector = new Vector3(Hole.x, Stop.y, Hole.z);
			localPosition = Vector3.Lerp(vector, Stop, num5);
			Vector3 vector2 = Stop - vector;
			if (vector2.magnitude > 0.01f)
			{
				localRotation = Quaternion.AngleAxis(vector2.magnitude * num5 / Mathf.Max(0.5f, Radius) * 57.29578f, Vector3.Cross(Vector3.up, vector2.normalized));
			}
			if (!landed)
			{
				landed = true;
				if (num2 - (double)num4 < 3.0 && !announced)
				{
					announced = true;
					Vector3 vector3 = transform.TransformPoint(new Vector3(Hole.x, Stop.y, Hole.z));
					Fx.Play("vfx_troll_rock_destroyed", vector3, Quaternion.identity, 6f, 1.5f);
					Fx.Play("sfx_troll_rock_destroyed", vector3, Quaternion.identity, 5f);
					Fx.Shake(vector3, 40f, 0.25f);
					Player localPlayer = Player.m_localPlayer;
					if (localPlayer != null && !localPlayer.IsDead() && Vector2.Distance(new Vector2(localPlayer.transform.position.x, localPlayer.transform.position.z), new Vector2(vector3.x, vector3.z)) < Radius + 0.9f && Mathf.Abs(localPlayer.transform.position.y - vector3.y) < 3f)
					{
						HitData hitData = new HitData();
						hitData.m_damage.m_blunt = Damage;
						hitData.m_point = localPlayer.transform.position;
						hitData.m_dir = Vector3.down;
						hitData.m_pushForce = 80f;
						localPlayer.Damage(hitData);
					}
				}
			}
		}
		rock.transform.localPosition = localPosition;
		rock.transform.localRotation = localRotation;
		if (body != null)
		{
			body.enabled = num2 >= (double)num4;
		}
	}
}
