using System;
using System.ComponentModel;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.Configuration;

namespace Vapok.Common.Shared;

internal class ConfigurationManagerAttributes
{
	private ILogIt? _log = LogManager.GetLogger("vapok.mods.core");

	public bool? ShowRangeAsPercent;

	public Action<ConfigEntryBase> CustomDrawer;

	public Action<IUguiDrawerScope>? CustomUguiDrawer;

	public Delegate? CustomHotkeyDrawer;

	public Func<object, string>? ObjToStr;

	public Func<string, object>? StrToObj;

	public bool? Browsable;

	public string Category;

	public object DefaultValue;

	public bool? HideDefaultButton;

	public bool? HideSettingName;

	public string Description;

	public string DispName;

	public int? Order;

	public bool? ReadOnly;

	public bool? IsAdvanced;

	private bool isAdminOnly;

	private bool isUnlocked = true;

	private static readonly PropertyInfo[] _myProperties = typeof(ConfigurationManagerAttributes).GetProperties(BindingFlags.Instance | BindingFlags.Public);

	private static readonly FieldInfo[] _myFields = typeof(ConfigurationManagerAttributes).GetFields(BindingFlags.Instance | BindingFlags.Public);

	public bool IsAdminOnly
	{
		get
		{
			return isAdminOnly;
		}
		set
		{
			isAdminOnly = value;
			if (isAdminOnly)
			{
				IsUnlocked = !AllInOne.Settings.Remote;
			}
		}
	}

	public Color EntryColor { get; set; }

	public Color DescriptionColor { get; set; }

	public bool IsUnlocked
	{
		get
		{
			return isUnlocked;
		}
		set
		{
			isUnlocked = value;
		}
	}

	internal object? LocalValue { get; set; }

	public ConfigurationManagerAttributes()
	{
		EntryColor = new Color(1f, 0.631f, 0.235f, 1f);
		DescriptionColor = Color.white;
	}

	public void SetFromAttributes(object[] attribs)
	{
		if (attribs.Length == 0)
		{
			return;
		}
		foreach (object obj in attribs)
		{
			if (obj == null)
			{
				continue;
			}
			if (!(obj is DisplayNameAttribute displayNameAttribute))
			{
				if (!(obj is CategoryAttribute categoryAttribute))
				{
					if (!(obj is DescriptionAttribute descriptionAttribute))
					{
						if (!(obj is DefaultValueAttribute defaultValueAttribute))
						{
							if (!(obj is ReadOnlyAttribute readOnlyAttribute))
							{
								if (!(obj is BrowsableAttribute browsableAttribute))
								{
									if (obj is string text)
									{
										switch (text)
										{
										case "ReadOnly":
											ReadOnly = true;
											break;
										case "Browsable":
											Browsable = true;
											break;
										case "Unbrowsable":
										case "Hidden":
											Browsable = false;
											break;
										case "Advanced":
											IsAdvanced = true;
											break;
										}
										continue;
									}
									Type type = obj.GetType();
									if (!(type.Name == "ConfigurationManagerAttributes"))
									{
										break;
									}
									FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public);
									PropertyInfo[] myProperties = _myProperties;
									foreach (PropertyInfo myProp in myProperties)
									{
										FieldInfo fieldInfo = Array.Find(fields, (FieldInfo f) => f.Name == myProp.Name);
										if (!(fieldInfo != null))
										{
											continue;
										}
										try
										{
											object value = fieldInfo.GetValue(obj);
											if (value != null)
											{
												myProp.SetValue(this, value, null);
											}
										}
										catch (Exception ex)
										{
											_log?.Warning("Failed to copy value " + myProp.Name + " from provided tag object " + type.FullName + " - " + ex.Message);
										}
									}
									FieldInfo[] myFields = _myFields;
									foreach (FieldInfo myField in myFields)
									{
										FieldInfo fieldInfo2 = Array.Find(fields, (FieldInfo f) => f.Name == myField.Name);
										if (!(fieldInfo2 != null))
										{
											continue;
										}
										try
										{
											object value2 = fieldInfo2.GetValue(obj);
											if (value2 != null)
											{
												myField.SetValue(this, value2);
											}
										}
										catch (Exception ex2)
										{
											_log?.Warning("Failed to copy value " + myField.Name + " from provided tag object " + type.FullName + " - " + ex2.Message);
										}
									}
								}
								else
								{
									Browsable = browsableAttribute.Browsable;
								}
							}
							else
							{
								ReadOnly = readOnlyAttribute.IsReadOnly;
							}
						}
						else
						{
							DefaultValue = defaultValueAttribute.Value;
						}
					}
					else
					{
						Description = descriptionAttribute.Description;
					}
				}
				else
				{
					Category = categoryAttribute.Category;
				}
			}
			else
			{
				DispName = displayNameAttribute.DisplayName;
			}
		}
	}
}
