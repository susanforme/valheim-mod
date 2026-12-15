using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftSpawnSource : MonoBehaviour
{
	private RiftSpawnContext context;
	internal static void Remember(Component effect, RiftSpawnContext origin)
	{
		if ((bool)effect && origin?.Resolve() != null)
		{
			RiftSpawnSource riftSpawnSource = effect.GetComponent<RiftSpawnSource>() ?? effect.gameObject.AddComponent<RiftSpawnSource>();
			riftSpawnSource.context = origin;
			riftSpawnSource.Sync();
		}
	}

	private void Start()
	{
		Sync();
	}

	private void Sync()
	{
		ZNetView component = GetComponent<ZNetView>();
		if (context != null && (bool)component && component.IsValid() && component.IsOwner())
		{
			ZDO zDO = component.GetZDO();
			zDO.Set("dr_spawn_run", context.RunId);
			zDO.Set("dr_spawn_stage", context.Stage);
			zDO.Set("dr_spawn_floor", context.Floor);
			zDO.Set("dr_spawn_attempt", context.Attempt);
		}
	}

	internal static RiftSpawnContext Read(Component effect)
	{
		if (!effect)
		{
			return null;
		}
		RiftSpawnSource component = effect.GetComponent<RiftSpawnSource>();
		if ((bool)component && component.context != null)
		{
			return component.context;
		}
		ZNetView component2 = effect.GetComponent<ZNetView>();
		if (!component2 || !component2.IsValid())
		{
			return null;
		}
		ZDO zDO = component2.GetZDO();
		string text = zDO.GetString("dr_spawn_run");
		if (text.Length != 0)
		{
			return new RiftSpawnContext
			{
				RunId = text,
				Stage = zDO.GetInt("dr_spawn_stage"),
				Floor = zDO.GetInt("dr_spawn_floor"),
				Attempt = zDO.GetInt("dr_spawn_attempt")
			};
		}
		return null;
	}
}
