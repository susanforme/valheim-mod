using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EpicLoot;

public class MagicTextShimmer : MonoBehaviour
{
	private struct FlareRange
	{
		public int Start;

		public int Length;

		public float Weight;
	}

	private const float SheenSpeed = 44f;

	private const float SheenCore = 2f;

	private const float SheenWidth = 6f;

	private const float SheenCycle = 100f;

	private const float SheenStrength = 1f;

	private const float SheenTierFloor = 1f;

	private TMP_Text _text;

	private TMP_MeshInfo[] _pristine;

	private readonly List<FlareRange> _ranges = new List<FlareRange>();

	private bool _dirty = true;

	public static void Ensure(TMP_Text text)
	{
		if (!(text == null) && text.GetComponent<MagicTextShimmer>() == null)
		{
			text.gameObject.AddComponent<MagicTextShimmer>();
		}
	}

	private void Awake()
	{
		_text = GetComponent<TMP_Text>();
	}

	private void OnEnable()
	{
		TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
		_dirty = true;
	}

	private void OnDisable()
	{
		TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
		_ranges.Clear();
		_pristine = null;
	}

	private void OnTextChanged(Object changed)
	{
		if ((object)changed == _text)
		{
			_dirty = true;
		}
	}

	private void LateUpdate()
	{
		if (!(_text == null))
		{
			if (_dirty)
			{
				Rebuild();
			}
			if (_pristine != null && _ranges.Count > 0)
			{
				Animate();
			}
		}
	}

	private void Rebuild()
	{
		_ranges.Clear();
		_pristine = null;
		TMP_TextInfo textInfo = _text.textInfo;
		if (textInfo == null || textInfo.characterCount == 0)
		{
			return;
		}
		_dirty = false;
		for (int i = 0; i < textInfo.linkCount; i++)
		{
			TMP_LinkInfo tMP_LinkInfo = textInfo.linkInfo[i];
			string linkID = tMP_LinkInfo.GetLinkID();
			if (!string.IsNullOrEmpty(linkID) && linkID.StartsWith("elrare") && int.TryParse(linkID.Substring("elrare".Length), out var result) && result > 0)
			{
				_ranges.Add(new FlareRange
				{
					Start = tMP_LinkInfo.linkTextfirstCharacterIndex,
					Length = tMP_LinkInfo.linkTextLength,
					Weight = Mathf.Clamp01((float)result / 3f)
				});
			}
		}
		if (_ranges.Count > 0)
		{
			_pristine = textInfo.CopyMeshInfoVertexData();
		}
	}

	private void Animate()
	{
		TMP_TextInfo textInfo = _text.textInfo;
		if (textInfo == null || textInfo.meshInfo == null || _pristine.Length != textInfo.meshInfo.Length)
		{
			_dirty = true;
			return;
		}
		float num = Mathf.Repeat(Time.unscaledTime * 44f, 100f) - 6f;
		bool flag = false;
		foreach (FlareRange range in _ranges)
		{
			int num2 = Mathf.Min(range.Start + range.Length, textInfo.characterCount);
			float num3 = 1f * (1f + 0f * range.Weight);
			for (int i = range.Start; i < num2; i++)
			{
				TMP_CharacterInfo tMP_CharacterInfo = textInfo.characterInfo[i];
				if (!tMP_CharacterInfo.isVisible || tMP_CharacterInfo.materialReferenceIndex >= _pristine.Length)
				{
					continue;
				}
				int materialReferenceIndex = tMP_CharacterInfo.materialReferenceIndex;
				int vertexIndex = tMP_CharacterInfo.vertexIndex;
				Color32[] colors = _pristine[materialReferenceIndex].colors32;
				Color32[] colors2 = textInfo.meshInfo[materialReferenceIndex].colors32;
				if (colors != null && colors2 != null && vertexIndex + 3 < colors.Length && vertexIndex + 3 < colors2.Length)
				{
					float num4 = Mathf.Abs(num - (float)(i - range.Start));
					float t = Mathf.Clamp01((6f - num4) / Mathf.Max(4f, 0.001f)) * num3;
					for (int j = 0; j < 4; j++)
					{
						Color32 a = colors[vertexIndex + j];
						colors2[vertexIndex + j] = Color32.Lerp(a, new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a.a), t);
					}
					flag = true;
				}
			}
		}
		if (flag)
		{
			_text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
		}
	}
}
