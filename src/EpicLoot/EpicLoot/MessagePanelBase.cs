using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public abstract class MessagePanelBase : MonoBehaviour
{
	public Text TitleText { get; private set; }

	public Text ContentText { get; private set; }

	public Button AcceptButton { get; private set; }

	public Button DenyButton { get; private set; }

	protected virtual void Awake()
	{
		SetupUI();
	}

	private void SetupUI()
	{
		TitleText = transform.Find("Title").GetComponent<Text>();
		ContentText = transform.Find("Content").GetComponent<Text>();
		AcceptButton = transform.Find("AcceptButton").GetComponent<Button>();
		DenyButton = transform.Find("DenyButton").GetComponent<Button>();
		if (EpicLoot.HasAuga)
		{
			ApplyAugaUI();
		}
		AcceptButton.onClick.AddListener(OnAcceptClick);
		DenyButton.onClick.AddListener(OnDenyClick);
	}

	private void ApplyAugaUI()
	{
		EpicLootAuga.ReplaceBackground(gameObject, withCornerDecoration: true);
		EpicLootAuga.FixFonts(gameObject);
		AcceptButton = EpicLootAuga.ReplaceButton(AcceptButton);
		DenyButton = EpicLootAuga.ReplaceButton(DenyButton);
	}

	public void SetMessage(string title, string content)
	{
		if (TitleText != null)
		{
			TitleText.text = title;
		}
		if (ContentText != null)
		{
			ContentText.text = content;
		}
	}

	public abstract void OnAcceptClick();

	public abstract void OnDenyClick();

	public virtual void Close()
	{
		Object.Destroy(gameObject);
	}
}
