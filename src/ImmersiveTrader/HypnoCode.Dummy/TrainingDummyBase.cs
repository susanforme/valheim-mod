using UnityEngine;

namespace HypnoCode.Dummy;

public abstract class TrainingDummyBase : MonoBehaviour
{
	internal abstract float Stored { get; }

	internal abstract bool BusyWithOther { get; }

	internal abstract int Trainers { get; }

	internal abstract void SetStored(float minutes);

	internal abstract void Stamp(bool on);

	internal abstract Vector3 Center();

	internal abstract string ColliderKinds();

	internal abstract Vector3 Closest(Vector3 from);

	internal abstract void Scold();

	public abstract string GetHoverText();
}
