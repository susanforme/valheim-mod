using UnityEngine;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

public abstract class TypeToggle : MonoBehaviour
{
	protected Image image;

	protected Image background;

	protected BaseUI baseUI;

	protected UITooltip tooltip;

	private bool isOn = true;

	private bool isEnabled = true;

	public bool IsOn
	{
		get
		{
			return isOn;
		}
		set
		{
			isOn = value;
			UpdateToggle();
		}
	}

	public bool IsEnabled
	{
		get
		{
			return isEnabled;
		}
		set
		{
			isEnabled = value;
			UpdateToggle();
		}
	}

	protected virtual void Awake()
	{
		baseUI = GetComponentInParent<BaseUI>();
		tooltip = GetComponent<UITooltip>();
		background = base.transform.Find("Background").GetComponent<Image>();
		image = base.transform.Find("Checkmark").GetComponent<Image>();
		UpdateToggle();
		if (Indexing.HasIndexed())
		{
			UpdateItemCount();
		}
		else
		{
			Indexing.IndexFinished += UpdateItemCount;
		}
	}

	protected virtual void OnDestroy()
	{
		Indexing.IndexFinished -= UpdateItemCount;
	}

	public void UpdateToggle()
	{
		image.color = ((IsOn && IsEnabled) ? Color.white : new Color(0f, 0f, 0f, 0.5f));
		background.color = (IsEnabled ? new Color(0.61f, 0.61f, 0.61f) : new Color(0.32f, 0.32f, 0.32f));
	}

	public void SetIcon(Sprite sprite)
	{
		image.sprite = sprite;
	}

	protected abstract void UpdateItemCount();
}
