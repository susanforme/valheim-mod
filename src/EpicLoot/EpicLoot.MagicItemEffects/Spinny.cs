using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class Spinny : MonoBehaviour
{
	private const float RotationSpeed = 720f;

	public void Awake()
	{
		transform.Rotate(-90f, 270f, 0f);
	}

	public void Update()
	{
		transform.Rotate(0f, -720f * Time.deltaTime, 0f);
	}
}
