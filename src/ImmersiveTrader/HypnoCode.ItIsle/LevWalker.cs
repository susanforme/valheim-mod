using System.Collections.Generic;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

public sealed class LevWalker : MonoBehaviour
{
	internal LevCastle Castle;

	internal int Area;

	internal Vector3 Home;

	private List<Vector3> way;

	private readonly LevWay back = new LevWay();

	private int step;

	private float rest;

	private float checkAt;

	private float glanceAt;

	private float otherAt;

	private Vector3 checkFrom;

	private Vector3 goal;

	private bool told;

	private const float HomeSeconds = 25f;

	private const float HomeNear = 4f;

	private const float HomeRest = 6f;

	private SeaCorsair ranged;

	private ZNetView view;

	private bool strayed;

	private float boundUntil;

	private float boundRest;

	internal bool HomeBound { get; private set; }

	internal bool Mine
	{
		get
		{
			if (view == null)
			{
				view = GetComponent<ZNetView>();
			}
			if (view != null && view.IsValid())
			{
				return view.IsOwner();
			}
			return false;
		}
	}

	private void Update()
	{
		if (told)
		{
			return;
		}
		SeaCorsair component = GetComponent<SeaCorsair>();
		if (component == null || component.Brain == null)
		{
			return;
		}
		component.Brain.OwnWalk = true;
		told = true;
		if (component.Brain.Ashore)
		{
			ranged = component;
			component.Brain.LedHome = () =>
			{
				Bound(offGround: false);
			};
		}
	}

	private void Bound(bool offGround)
	{
		if (!(ranged == null) && ranged.Brain != null)
		{
			HomeBound = true;
			strayed = offGround;
			boundUntil = Time.time + 25f;
			goal = Home;
			otherAt = Time.time + 20f;
			way = null;
			ranged.Brain.Away = true;
			ranged.CancelAim();
		}
	}

	internal void Delayed()
	{
		boundUntil = Time.time + 25f;
	}

	internal void HomeStep(BaseAI ai)
	{
		float time = Time.time;
		LevGrid levGrid = ((Castle != null) ? Castle.Grid(Area) : null);
		Vector3 vector = Home - transform.position;
		bool num;
		if (!strayed)
		{
			if (vector.x * vector.x + vector.z * vector.z < 16f)
			{
				num = Mathf.Abs(vector.y) < 1.2f;
				goto IL_009e;
			}
		}
		else if (levGrid != null)
		{
			num = levGrid.Here(transform.position) >= 0;
			goto IL_009e;
		}
		goto IL_00a0;
		IL_00a0:
		if (!(time >= boundUntil))
		{
			if (time >= otherAt && levGrid != null)
			{
				goal = levGrid.Any(Home);
				otherAt = time + 20f;
			}
			back.Step(ai, goal);
			return;
		}
		goto IL_00a9;
		IL_00a9:
		HomeBound = false;
		boundRest = time + 6f;
		otherAt = 0f;
		ai.StopMoving();
		if (ranged != null && ranged.Brain != null)
		{
			ranged.Brain.Away = false;
		}
		return;
		IL_009e:
		if (!num)
		{
			goto IL_00a0;
		}
		goto IL_00a9;
	}

	internal void Walk(BaseAI ai, float dt)
	{
		LevGrid levGrid = ((Castle != null) ? Castle.Grid(Area) : null);
		if (levGrid == null || levGrid.Count == 0)
		{
			ai.StopMoving();
			return;
		}
		float time = Time.time;
		int num = levGrid.Here(transform.position);
		if (num < 0)
		{
			if (ranged != null && time >= boundRest)
			{
				Bound(offGround: true);
				return;
			}
			way = null;
			if (otherAt == 0f)
			{
				goal = Home;
				otherAt = time + 20f;
			}
			else if (time >= otherAt)
			{
				goal = levGrid.Any(Home);
				otherAt = time + 20f;
			}
			back.Step(ai, goal);
			return;
		}
		otherAt = 0f;
		if (way == null || step >= way.Count)
		{
			ai.StopMoving();
			if (time < rest)
			{
				Glance(ai, time);
				return;
			}
			way = levGrid.Stroll(num, (Area == 1) ? 18f : 7f);
			step = 0;
			checkAt = time + 1.5f;
			checkFrom = transform.position;
			if (way == null)
			{
				rest = time + 2f;
			}
			return;
		}
		Vector3 vector = way[step] - transform.position;
		vector.y = 0f;
		if (vector.magnitude < 0.35f)
		{
			if (++step >= way.Count)
			{
				rest = time + Random.Range(2f, 6f);
				glanceAt = time + 0.5f;
				ai.StopMoving();
			}
			return;
		}
		ai.MoveTowards(vector.normalized, run: false);
		if (time >= checkAt)
		{
			if ((transform.position - checkFrom).sqrMagnitude < 0.09f)
			{
				way = null;
				rest = time + 1f;
			}
			checkAt = time + 1.5f;
			checkFrom = transform.position;
		}
	}

	private void Glance(BaseAI ai, float now)
	{
		if (!(now < glanceAt))
		{
			glanceAt = now + Random.Range(1.5f, 3f);
			ai.LookTowards(Quaternion.Euler(0f, Random.Range(-100f, 100f), 0f) * transform.forward);
		}
	}
}
