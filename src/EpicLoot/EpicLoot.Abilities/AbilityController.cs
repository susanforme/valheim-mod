using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Config;
using EpicLoot.MagicItemEffects;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;

namespace EpicLoot.Abilities;

[RequireComponent(typeof(Player))]
public class AbilityController : MonoBehaviour
{
	public const int AbilitySlotCount = 3;

	internal static AbilityController _local;

	internal Player _player;

	private readonly List<Ability> _currentAbilities = new List<Ability>();

	private static readonly HashSet<string> _invalidKeyNames = new HashSet<string>();

	private static readonly (string Key, string Normalized)[] BindingKeys = new (string, string)[AbilitySlotCount];

	private static readonly Dictionary<string, string> ShortButtonNames = new Dictionary<string, string>
	{
		{ "buttonSouth", "A" },
		{ "buttonEast", "B" },
		{ "buttonWest", "X" },
		{ "buttonNorth", "Y" },
		{ "leftShoulder", "LB" },
		{ "rightShoulder", "RB" },
		{ "leftTrigger", "LT" },
		{ "rightTrigger", "RT" },
		{ "leftStickPress", "L3" },
		{ "rightStickPress", "R3" },
		{ "start", "Start" },
		{ "select", "Select" }
	};

	private static readonly Dictionary<string, string> ShortDualShockNames = new Dictionary<string, string>
	{
		{ "buttonSouth", "X" },
		{ "buttonEast", "O" },
		{ "buttonWest", "Sq" },
		{ "buttonNorth", "Tri" },
		{ "leftShoulder", "L1" },
		{ "rightShoulder", "R1" },
		{ "leftTrigger", "L2" },
		{ "rightTrigger", "R2" },
		{ "leftStickPress", "L3" },
		{ "rightStickPress", "R3" },
		{ "start", "Opt" },
		{ "select", "Share" }
	};

	private static readonly Dictionary<string, string> ShortDpadNames = new Dictionary<string, string>
	{
		{ "up", "D-Up" },
		{ "down", "D-Dn" },
		{ "left", "D-L" },
		{ "right", "D-R" }
	};

	public IReadOnlyList<Ability> CurrentAbilities => _currentAbilities;

	internal static bool UseGamepadModifier => ELConfig.AbilityGamepadUseAltKey?.Value ?? true;

	public virtual void Awake()
	{
		_player = GetComponent<Player>();
		_local = this;
		UpdatePlayerAbilities();
	}

	public virtual void OnDestroy()
	{
		if (_local == this)
		{
			_local = null;
		}
	}

	public virtual void Update()
	{
		if (((Character)_player).TakeInput())
		{
			for (int i = 0; i < 3; i++)
			{
				CheckAbilityInput(i);
			}
		}
		foreach (Ability currentAbility in _currentAbilities)
		{
			currentAbility.OnUpdate();
		}
	}

	public void CheckAbilityInput(int index)
	{
		if (PlayerHasAbility(index) && IsKeyDown(GetBindingKeycode(index)))
		{
			UseAbility(index);
		}
	}

	private static bool IsKeyDown(string keyName)
	{
		if (string.IsNullOrEmpty(keyName) || _invalidKeyNames.Contains(keyName))
		{
			return false;
		}
		try
		{
			return Input.GetKeyDown(keyName);
		}
		catch (ArgumentException)
		{
			_invalidKeyNames.Add(keyName);
			EpicLoot.LogWarningForce("Ability hotkey \"" + keyName + "\" is not a key Unity knows; that slot has no hotkey.");
			return false;
		}
	}

	public static string GetBindingKeycode(int index)
	{
		index = Mathf.Clamp(index, 0, 2);
		string key = ELConfig.AbilityKeyCodes[index]?.Value;
		if (BindingKeys[index].Key != key)
			BindingKeys[index] = (key, key?.ToLowerInvariant());
		return BindingKeys[index].Normalized;
	}

	public static KeyCode GetGamepadButton(int index)
	{
		index = Mathf.Clamp(index, 0, 2);
		return ELConfig.AbilityGamepadButtons[index]?.Value ?? KeyCode.None;
	}

	internal static bool GamepadModifierHeld()
	{
		if (UseGamepadModifier)
		{
			return ZInput.GetButton("JoyAltKeys");
		}
		return true;
	}

	private static string ShortButtonName(string path)
	{
		InputControl inputControl = InputSystem.FindControl(path);
		if (inputControl == null)
		{
			return null;
		}
		if (inputControl.parent is DpadControl && ShortDpadNames.TryGetValue(inputControl.name, out var value))
		{
			return value;
		}
		if (!((inputControl.device is DualShockGamepad) ? ShortDualShockNames : ShortButtonNames).TryGetValue(inputControl.name, out var value2))
		{
			return inputControl.displayName;
		}
		return value2;
	}

	public static string GamepadBindingLabel(int index)
	{
		return GamepadChordLabel(GetGamepadButton(index));
	}

	public static string GamepadChordLabel(KeyCode button)
	{
		if (button == KeyCode.None)
		{
			return string.Empty;
		}
		string text = ShortButtonName(ZInput.KeyCodeToPath(button, false)) ?? button.ToString();
		if (!UseGamepadModifier)
		{
			return text;
		}
		string text2 = GamepadModifierPath();
		string text3 = ((text2 != null) ? ShortButtonName(text2) : null);
		if (!string.IsNullOrEmpty(text3))
		{
			return text3 + "+" + text;
		}
		return text;
	}

	public static string GamepadModifierPath()
	{
		if (ZInput.instance == null || !ZInput.instance.m_buttons.TryGetValue("JoyAltKeys", out var value) || value?.ButtonAction == null || value.ButtonAction.bindings.Count == 0)
		{
			return null;
		}
		return value.GetActionPath();
	}

	private bool SlotTakesGamepadButton(int index, out KeyCode button)
	{
		button = GetGamepadButton(index);
		if (button != KeyCode.None && PlayerHasAbility(index))
		{
			return _currentAbilities[index].IsActivatedAbility();
		}
		return false;
	}

	internal void CheckGamepadInput()
	{
		if (!((Character)_player).TakeInput() || _player.InPlaceMode() || Hud.InRadial() || !GamepadModifierHeld())
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			if (SlotTakesGamepadButton(i, out var button) && ZInput.GetKeyDown(button, logWarning: false))
			{
				OverwhelmingLaunch.ConsumeKey(button, refresh: true);
				UseAbility(i);
			}
		}
	}

	internal void ConsumeHeldGamepadButtons()
	{
		if (!((Character)_player).TakeInput() || _player.InPlaceMode() || !GamepadModifierHeld())
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			if (SlotTakesGamepadButton(i, out var button) && ZInput.GetKey(button, logWarning: false))
			{
				OverwhelmingLaunch.ConsumeKey(button, refresh: false);
			}
		}
	}

	private void UseAbility(int index)
	{
		Ability ability = _currentAbilities[index];
		if (ability.IsActivatedAbility() && !ability.IsOnCooldown())
		{
			ability.TryActivate();
		}
	}

	private bool PlayerHasAbility(int index)
	{
		if (index >= 0)
		{
			return index < _currentAbilities.Count;
		}
		return false;
	}

	public void OnEquipItem()
	{
		UpdatePlayerAbilities();
	}

	public void OnUnequipItem()
	{
		UpdatePlayerAbilities();
	}

	public void UpdatePlayerAbilities()
	{
		List<AbilityDefinition> availableAbilities = GetAvailableAbilities();
		availableAbilities = availableAbilities.Where((AbilityDefinition x) =>
		{
			AbilityActivationMode activationMode2 = x.ActivationMode;
			return (uint)(activationMode2 - 1) <= 1u;
		}).Take(3).ToList();
		HashSet<string> hashSet = new HashSet<string>(availableAbilities.Select((AbilityDefinition x) => x.ID));
		HashSet<string> hashSet2 = new HashSet<string>();
		for (int num = _currentAbilities.Count - 1; num >= 0; num--)
		{
			Ability ability = _currentAbilities[num];
			if (!hashSet.Contains(ability.AbilityDef.ID))
			{
				ability.OnRemoved();
				_currentAbilities.RemoveAt(num);
			}
			else
			{
				hashSet2.Add(ability.AbilityDef.ID);
			}
		}
		foreach (AbilityDefinition item in availableAbilities.Take(3))
		{
			AbilityActivationMode activationMode = item.ActivationMode;
			bool flag = (uint)(activationMode - 1) <= 1u;
			if (flag && !hashSet2.Contains(item.ID))
			{
				Ability ability2 = AbilityFactory.Create(item.ID);
				ability2.Initialize(item, _player);
				_currentAbilities.Add(ability2);
			}
		}
	}

	private List<AbilityDefinition> GetAvailableAbilities()
	{
		IEnumerable<MagicItemEffectDefinition> enumerable = from x in _player.GetAllActiveMagicEffects()
			select MagicItemEffectDefinitions.Get(x.EffectType) into x
			where !string.IsNullOrEmpty(x.Ability)
			select x;
		HashSet<AbilityDefinition> hashSet = new HashSet<AbilityDefinition>();
		foreach (MagicItemEffectDefinition item in enumerable)
		{
			if (AbilityDefinitions.TryGetAbilityDef(item.Ability, out var abilityDef) && !hashSet.Contains(abilityDef))
			{
				hashSet.Add(abilityDef);
			}
		}
		return hashSet.ToList();
	}

	public virtual Ability GetCurrentAbility(int index)
	{
		if (!PlayerHasAbility(index))
		{
			return null;
		}
		return _currentAbilities[index];
	}

	public virtual Ability GetCurrentAbility(string abilityID)
	{
		return _currentAbilities.Find((Ability x) => x.AbilityDef.ID == abilityID);
	}
}
