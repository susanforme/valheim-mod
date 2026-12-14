using System;
using UnityEngine;

namespace ImpactfulSkills.common;

internal static class DataObjects
{
	[Serializable]
	internal class XPIncreaseRequest
	{
		internal const float MaxRange = 100f;

		public SerializableVector3 Location { get; set; }

		public float Range { get; set; }

		public Skills.SkillType Skill { get; set; }

		public float Amount { get; set; }

		internal ZPackage ToPackage()
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(Location.x);
			zPackage.Write(Location.y);
			zPackage.Write(Location.z);
			zPackage.Write(Range);
			zPackage.Write((int)Skill);
			zPackage.Write(Amount);
			return zPackage;
		}

		internal static XPIncreaseRequest FromPackage(ZPackage pkg)
		{
			pkg.SetPos(0);
			return new XPIncreaseRequest
			{
				Location = new SerializableVector3(pkg.ReadSingle(), pkg.ReadSingle(), pkg.ReadSingle()),
				Range = Mathf.Clamp(pkg.ReadSingle(), 0f, 100f),
				Skill = (Skills.SkillType)pkg.ReadInt(),
				Amount = pkg.ReadSingle()
			};
		}
	}

	[Serializable]
	public struct SerializableVector3(float rX, float rY, float rZ)
	{
		public float x = rX;

		public float y = rY;

		public float z = rZ;

		public override string ToString()
		{
			return $"[{x}, {y}, {z}]";
		}

		public static implicit operator Vector3(SerializableVector3 rValue)
		{
			return new Vector3(rValue.x, rValue.y, rValue.z);
		}

		public static implicit operator SerializableVector3(Vector3 rValue)
		{
			return new SerializableVector3(rValue.x, rValue.y, rValue.z);
		}
	}

	public abstract class ZNetProperty<T>
	{
		protected readonly ZNetView zNetView;

		public string Key { get; private set; }

		public T DefaultValue { get; private set; }

		protected ZNetProperty(string key, ZNetView zNetView, T defaultValue)
		{
			Key = key;
			DefaultValue = defaultValue;
			this.zNetView = zNetView;
		}

		private void ClaimOwnership()
		{
			if (!zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
			}
		}

		public void Set(T value)
		{
			SetValue(value);
		}

		public void ForceSet(T value)
		{
			ClaimOwnership();
			Set(value);
		}

		public abstract T Get();

		protected abstract void SetValue(T value);
	}
}
