using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

internal class TooltipBox : MonoBehaviour
{
	private RectTransform box;

	private RectTransform content;

	private Scrollbar scrollbar;

	private VerticalLayoutGroup layout;

	private TMP_Text topic;

	private TMP_Text text;

	private LayoutElement textLayout;

	private string fittedTopic;

	private string fittedText;

	private Vector2 fittedRequest;

	private Vector2 fittedLimit;

	private Vector2 fittedSize;

	public bool Fit(Vector2 limit, out Vector2 size)
	{
		size = fittedSize;
		if (!Bind())
		{
			return false;
		}
		string text = topic.text;
		string text2 = this.text.text;
		Vector2 vector = RequestedSize();
		bool flag = text != fittedTopic || text2 != fittedText;
		if (!flag && limit == fittedLimit && vector == fittedRequest)
		{
			return true;
		}
		float num = Mathf.Clamp(Mathf.Ceil(Mathf.Max(Mathf.Max(topic.preferredWidth, this.text.preferredWidth), vector.x) + 20f) + 1f, Mathf.Min(150f, limit.x), limit.x);
		float num2 = LayOut(num, 10f);
		bool flag2 = num2 > limit.y;
		if (flag2)
		{
			num = Mathf.Min(limit.x, num + 10f);
			LayOut(num, 20f);
			num2 = limit.y;
		}
		box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num2);
		scrollbar.gameObject.SetActive(flag2);
		if (flag)
		{
			content.anchoredPosition = Vector2.zero;
		}
		fittedTopic = text;
		fittedText = text2;
		fittedRequest = vector;
		fittedLimit = limit;
		fittedSize = new Vector2(num, num2);
		size = fittedSize;
		return true;
	}

	private Vector2 RequestedSize()
	{
		if (textLayout == null)
		{
			textLayout = text.GetComponent<LayoutElement>();
		}
		if (!(textLayout != null) || !textLayout.enabled)
		{
			return new Vector2(-1f, -1f);
		}
		return new Vector2(textLayout.preferredWidth, textLayout.preferredHeight);
	}

	public void PlaceTopLeft(float left, float top, float scale)
	{
		box.position = new Vector3(left * scale, top * scale, box.position.z);
	}

	private float LayOut(float width, float rightPadding)
	{
		box.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
		int num = 5;
		layout.padding = new RectOffset(10, (int)rightPadding, num, num);
		LayoutRebuilder.ForceRebuildLayoutImmediate(content);
		return content.rect.height;
	}

	private bool Bind()
	{
		if (topic != null && text != null && layout != null && scrollbar != null)
		{
			return true;
		}
		box = (RectTransform)base.transform;
		ScrollRect componentInChildren = GetComponentInChildren<ScrollRect>(includeInactive: true);
		scrollbar = ((componentInChildren != null) ? componentInChildren.verticalScrollbar : null);
		content = ((componentInChildren != null) ? componentInChildren.content : null);
		layout = ((content != null) ? content.GetComponent<VerticalLayoutGroup>() : null);
		Transform transform = ((content != null) ? content.Find("Topic") : null);
		Transform transform2 = ((content != null) ? content.Find("Text") : null);
		topic = ((transform != null) ? transform.GetComponent<TMP_Text>() : null);
		text = ((transform2 != null) ? transform2.GetComponent<TMP_Text>() : null);
		if (topic != null && text != null && layout != null)
		{
			return scrollbar != null;
		}
		return false;
	}
}
