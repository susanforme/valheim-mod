using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class FloodVolume : MonoBehaviour
{
	internal static readonly List<FloodVolume> All = new List<FloodVolume>();

	public string Id = "main";

	public float Width = 8f;

	public float Length = 8f;

	public float Height = 4f;

	public Vector3 Origin = Vector3.zero;

	private ZNetView view;

	private GameObject water;

	private MeshRenderer surface;

	private string keyFrom;

	private string keyTo;

	private string keyRate;

	private string keyTime;

	private string keyW;

	private string keyL;

	private string keyH;

	private string keyStyle;

	public string DefaultStyle = "";

	private Material baseMaterial;

	private Material shown;

	private string appliedStyle = "";

	private int bornFrame;

	internal bool Valid
	{
		get
		{
			if (view != null)
			{
				return view.IsValid();
			}
			return false;
		}
	}

	internal bool IsOwner
	{
		get
		{
			if (Valid)
			{
				return view.IsOwner();
			}
			return false;
		}
	}

	internal ZNetView View => view;

	public float Target
	{
		get
		{
			if (!Valid)
			{
				return 0f;
			}
			EnsureKeys();
			return view.GetZDO().GetFloat(keyTo);
		}
	}

	internal ZNetView Owner => view;

	internal Material SurfaceMaterial
	{
		get
		{
			if (!(surface != null))
			{
				return null;
			}
			return surface.sharedMaterial;
		}
	}

	internal float SurfaceY => transform.TransformPoint(Origin).y + LevelMetres();

	private void Awake()
	{
		view = GetComponentInParent<ZNetView>();
		bornFrame = Time.frameCount;
		All.Add(this);
	}

	private void OnDestroy()
	{
		All.Remove(this);
		if (shown != null)
		{
			UnityEngine.Object.Destroy(shown);
		}
		if (baseMaterial != null)
		{
			UnityEngine.Object.Destroy(baseMaterial);
		}
	}

	private void EnsureKeys()
	{
		if (keyFrom == null)
		{
			string text = "tdf_" + Id + "_";
			keyFrom = text + "from";
			keyTo = text + "to";
			keyRate = text + "rate";
			keyTime = text + "t0";
			keyW = text + "w";
			keyL = text + "l";
			keyH = text + "h";
			keyStyle = text + "style";
		}
	}

	public float Fraction()
	{
		if (!Valid || ZNet.instance == null)
		{
			return 0f;
		}
		EnsureKeys();
		ZDO zDO = view.GetZDO();
		float num = zDO.GetFloat(keyTo);
		long num2 = zDO.GetLong(keyTime, 0L);
		if (num2 == 0L)
		{
			return num;
		}
		float current = zDO.GetFloat(keyFrom);
		float num3 = zDO.GetFloat(keyRate, 0.15f);
		double num4 = (ZNet.instance.GetTime() - new DateTime(num2)).TotalSeconds;
		if (num4 < 0.0)
		{
			num4 = 0.0;
		}
		return Mathf.MoveTowards(current, num, (float)(num4 * (double)num3));
	}

	public float LevelMetres()
	{
		return Fraction() * Height;
	}

	public void Request(float target, float metresPerSecond = 0f)
	{
		if (Valid && !(ZNet.instance == null))
		{
			EnsureKeys();
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			ZDO zDO = view.GetZDO();
			zDO.Set(value: Fraction(), name: keyFrom);
			zDO.Set(keyTo, Mathf.Clamp01(target));
			zDO.Set(keyRate, ((metresPerSecond > 0f) ? metresPerSecond : Host.FillSpeed.Value) / Mathf.Max(0.1f, Height));
			zDO.Set(keyTime, ZNet.instance.GetTime().Ticks);
		}
	}

	internal void StoreSize(float width, float length, float height)
	{
		if (Valid)
		{
			EnsureKeys();
			ZDO zDO = view.GetZDO();
			zDO.Set(keyW, width);
			zDO.Set(keyL, length);
			zDO.Set(keyH, height);
		}
	}

	internal string StyleName()
	{
		if (Valid)
		{
			EnsureKeys();
			string text = view.GetZDO().GetString(keyStyle);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		if (!string.IsNullOrEmpty(DefaultStyle))
		{
			return DefaultStyle;
		}
		return Host.WaterStyleName.Value;
	}

	internal void SetStyle(string name)
	{
		if (Valid)
		{
			EnsureKeys();
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			view.GetZDO().Set(keyStyle, name ?? "");
		}
	}

	private void ApplyStyle(string name)
	{
		if (!(surface == null) && Time.frameCount >= bornFrame + 3)
		{
			if (baseMaterial == null)
			{
				baseMaterial = new Material(surface.material);
			}
			WaterStyle waterStyle = WaterStyle.Get(name);
			Material material = new Material(baseMaterial);
			waterStyle.Apply(material);
			surface.material = material;
			if (shown != null)
			{
				UnityEngine.Object.Destroy(shown);
			}
			shown = material;
			appliedStyle = name;
		}
	}

	private void EnsureWater()
	{
		if (!(water != null))
		{
			GameObject gameObject = WaterSource.Get(Host.WaterLook.Value);
			if (!(gameObject == null))
			{
				water = UnityEngine.Object.Instantiate(gameObject, transform, worldPositionStays: false);
				water.name = "TestDung_Water";
				water.transform.localRotation = Quaternion.identity;
				surface = water.GetComponentInChildren<MeshRenderer>(includeInactive: true);
			}
		}
	}

	private void Update()
	{
		if (!Valid)
		{
			return;
		}
		EnsureKeys();
		ZDO zDO = view.GetZDO();
		Width = zDO.GetFloat(keyW, Width);
		Length = zDO.GetFloat(keyL, Length);
		Height = zDO.GetFloat(keyH, Height);
		EnsureWater();
		if (water == null)
		{
			return;
		}
		float num = Fraction() * Height;
		bool flag = num >= 0.05f;
		water.transform.localPosition = Origin + Vector3.up * (flag ? num : (-0.06f));
		water.transform.localScale = new Vector3(Mathf.Max(0.1f, Width), flag ? num : 0.02f, Mathf.Max(0.1f, Length));
		if (surface != null && surface.enabled != flag)
		{
			surface.enabled = flag;
		}
		string text = StyleName();
		if (text != appliedStyle)
		{
			ApplyStyle(text);
		}
		else if (shown != null)
		{
			WaterStyle waterStyle = WaterStyle.Get(text);
			if (waterStyle.Pulse > 0f)
			{
				waterStyle.Apply(shown, 1f + waterStyle.Pulse * Mathf.Sin(Time.time * waterStyle.PulseSpeed * 6.2832f));
			}
		}
	}

	internal static FloodVolume Nearest(Vector3 from, float within)
	{
		FloodVolume result = null;
		float num = within;
		foreach (FloodVolume item in All)
		{
			if (!(item == null) && item.Valid)
			{
				float num2 = Vector3.Distance(item.transform.TransformPoint(item.Origin), from);
				if (num2 < num)
				{
					num = num2;
					result = item;
				}
			}
		}
		return result;
	}
}
