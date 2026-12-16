using System;

namespace HypnoCode.Sea;

internal static class SeaWeapons
{
	internal static WeaponSpec Of(string source)
	{
		WeaponSpec weaponSpec = new WeaponSpec();
		if (string.IsNullOrEmpty(source))
		{
			return weaponSpec;
		}
		if (source == "TD_RimeclawPaws")
		{
			weaponSpec.Staff = true;
			weaponSpec.Reach = 22f;
			weaponSpec.Interval = 1f;
			weaponSpec.Damage = WeaponSpec.Kind.Frost;
			weaponSpec.Mult = 0.25f;
			return weaponSpec;
		}
		if (source == "TD_BjornStormchain")
		{
			weaponSpec.Staff = true;
			weaponSpec.Reach = 12f;
			weaponSpec.Interval = 1f;
			weaponSpec.Damage = WeaponSpec.Kind.Lightning;
			weaponSpec.Mult = 0.6f;
			return weaponSpec;
		}
		if (source.StartsWith("Staff", StringComparison.Ordinal))
		{
			weaponSpec.Staff = true;
			weaponSpec.Reach = 22f;
			weaponSpec.Interval = 1f;
			switch (source)
			{
			case "StaffIceShards":
				weaponSpec.Damage = WeaponSpec.Kind.Frost;
				weaponSpec.Mult = 0.25f;
				break;
			case "StaffLightning":
				weaponSpec.Damage = WeaponSpec.Kind.Lightning;
				weaponSpec.Mult = 0.7f;
				break;
			case "StaffClusterbomb":
				weaponSpec.Damage = WeaponSpec.Kind.Fire;
				weaponSpec.Mult = 0.35f;
				break;
			case "StaffGreenRoots":
				weaponSpec.Damage = WeaponSpec.Kind.Poison;
				weaponSpec.Mult = 0.7f;
				break;
			default:
				weaponSpec.Damage = WeaponSpec.Kind.Fire;
				weaponSpec.Mult = 0.8f;
				break;
			}
			return weaponSpec;
		}
		if (source.StartsWith("Crossbow", StringComparison.Ordinal))
		{
			weaponSpec.Damage = WeaponSpec.Kind.Pierce;
			weaponSpec.Mult = 0.5f;
			return weaponSpec;
		}
		if (source.IndexOf("Fist", StringComparison.Ordinal) >= 0)
		{
			weaponSpec.Reach = 2f;
			return weaponSpec;
		}
		if (source.IndexOf("Knife", StringComparison.Ordinal) >= 0)
		{
			weaponSpec.Damage = WeaponSpec.Kind.Pierce;
			weaponSpec.Reach = 1.8f;
			weaponSpec.Mult = 0.8f;
			weaponSpec.Interval = 1.5f;
			return weaponSpec;
		}
		if (source.IndexOf("Spear", StringComparison.Ordinal) >= 0)
		{
			weaponSpec.Damage = WeaponSpec.Kind.Pierce;
			weaponSpec.Reach = 1.9f;
			return weaponSpec;
		}
		if (source.IndexOf("Atgeir", StringComparison.Ordinal) >= 0)
		{
			weaponSpec.Damage = WeaponSpec.Kind.Pierce;
			weaponSpec.Reach = 3.2f;
			return weaponSpec;
		}
		if (source.IndexOf("Sledge", StringComparison.Ordinal) >= 0)
		{
			weaponSpec.Damage = WeaponSpec.Kind.Blunt;
			weaponSpec.Reach = 2.7f;
			weaponSpec.Mult = 1.35f;
			weaponSpec.Interval = 2.6f;
			return weaponSpec;
		}
		if (source.IndexOf("Mace", StringComparison.Ordinal) >= 0)
		{
			weaponSpec.Damage = WeaponSpec.Kind.Blunt;
			weaponSpec.Mult = ((source == "MaceEldner") ? 1.1f : 1f);
			return weaponSpec;
		}
		if (source.StartsWith("THSword", StringComparison.Ordinal))
		{
			weaponSpec.Reach = 2.6f;
			weaponSpec.Mult = 1.25f;
			weaponSpec.Interval = 2.4f;
			return weaponSpec;
		}
		if (source == "AxeBerzerkr")
		{
			weaponSpec.Reach = 2.2f;
			weaponSpec.Mult = 1.2f;
			weaponSpec.Interval = 2.3f;
			return weaponSpec;
		}
		if (source.StartsWith("Axe", StringComparison.Ordinal))
		{
			weaponSpec.Reach = 2.2f;
			return weaponSpec;
		}
		return weaponSpec;
	}
}
