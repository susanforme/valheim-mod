using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class EffectListRow : UIBehaviour, ILayoutElement
{
	private const float RowMinHeight = 30f;

	private const float RowVerticalPadding = 6f;

	[SerializeField]
	private TMP_Text _label;

	private float _preferredHeight = 30f;

	public float minWidth => -1f;

	public float preferredWidth => -1f;

	public float flexibleWidth => -1f;

	public float minHeight => 30f;

	public float preferredHeight => _preferredHeight;

	public float flexibleHeight => -1f;

	public int layoutPriority => 1;

	public void CalculateLayoutInputHorizontal()
	{
	}

	public void CalculateLayoutInputVertical()
	{
		_preferredHeight = 30f;
		if (_label != null && _label.isActiveAndEnabled)
		{
			float y = _label.GetPreferredValues(_label.rectTransform.rect.width, 0f).y;
			_preferredHeight = Mathf.Max(30f, y + 6f);
		}
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		SetDirty();
	}

	private void SetDirty()
	{
		if (IsActive())
		{
			LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
		}
	}
}
