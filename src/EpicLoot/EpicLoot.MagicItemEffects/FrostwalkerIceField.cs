using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class FrostwalkerIceField : MonoBehaviour
{
	private sealed class Chunk
	{
		public GameObject Root;

		public WaterVolume Volume;

		public Vector3 Center;

		public Quaternion Rotation;

		public float Drop;

		public float Size;

		public float Target;
	}

	private sealed class Walker
	{
		public Vector3 LastPosition;

		public Vector3 Velocity;

		public bool Seen;
	}

	private const float LeadTime = 0.6f;

	private const float MaxLeadPerRadius = 0.8f;

	private const float VelocitySmoothing = 8f;

	private const float TeleportDistance = 10f;

	private const float GrowRate = 2.5f;

	private const float MeltRate = 0.6f;

	private const float Overlap = 1.12f;

	private const float EmergeDepth = 0.35f;

	private const float MinCellDepth = 0.1f;

	private const float YawWobble = 4f;

	private const float MaxDrop = 0.035f;

	private const int MaxCachedCells = 4096;

	private const int MaxSpawnsPerFrame = 4;

	private const int MaxPooled = 48;

	private static FrostwalkerIceField _instance;

	private readonly Dictionary<Vector2Int, Chunk> _chunks = new Dictionary<Vector2Int, Chunk>();

	private readonly Dictionary<Vector2Int, bool> _wetCells = new Dictionary<Vector2Int, bool>();

	private readonly Dictionary<Player, Walker> _walkers = new Dictionary<Player, Walker>();

	private readonly List<Vector2Int> _melted = new List<Vector2Int>();

	private readonly List<Player> _gone = new List<Player>();

	private readonly Stack<GameObject> _pool = new Stack<GameObject>();

	private float _chunkSize;

	private int _spawnBudget;

	public static void Ensure()
	{
		if (_instance == null)
		{
			_instance = new GameObject("EL_FrostwalkerIceField").AddComponent<FrostwalkerIceField>();
		}
	}

	private void OnDestroy()
	{
		ClearChunks();
		if (_instance == this)
		{
			_instance = null;
		}
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		if (deltaTime <= 0f || ZoneSystem.instance == null)
		{
			return;
		}
		float chunkSize = Frostwalker.ChunkSize;
		if (!Mathf.Approximately(chunkSize, _chunkSize))
		{
			_chunkSize = chunkSize;
			ClearChunks();
			_wetCells.Clear();
		}
		foreach (Chunk value in _chunks.Values)
		{
			value.Target = 0f;
		}
		_spawnBudget = 4;
		AskForIce(chunkSize, deltaTime);
		GrowAndMelt(deltaTime);
	}

	private void AskForIce(float chunkSize, float dt)
	{
		foreach (Walker value in _walkers.Values)
		{
			value.Seen = false;
		}
		float radius = Frostwalker.Radius;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (IsHeld(allPlayer))
			{
				Walker walker = Track(allPlayer, dt);
				Vector3 position = allPlayer.transform.position;
				Vector3 vector = new Vector3(walker.Velocity.x, 0f, walker.Velocity.z) * 0.6f;
				Vector3 point = position + Vector3.ClampMagnitude(vector, radius * 0.8f);
				AskAround(position, radius, chunkSize);
				AskAround(point, radius, chunkSize);
			}
		}
		_gone.Clear();
		foreach (KeyValuePair<Player, Walker> walker2 in _walkers)
		{
			if (!walker2.Value.Seen)
			{
				_gone.Add(walker2.Key);
			}
		}
		foreach (Player item in _gone)
		{
			_walkers.Remove(item);
		}
	}

	private static bool IsHeld(Player player)
	{
		if (player == null)
		{
			return false;
		}
		if ((object)player == Player.m_localPlayer)
		{
			return Frostwalker.IsHoldingLocalPlayer;
		}
		return ((((Character)player).m_nview != null) ? ((Character)player).m_nview.GetZDO() : null)?.GetBool(Frostwalker.ZdoHash) ?? false;
	}

	private Walker Track(Player player, float dt)
	{
		Vector3 position = player.transform.position;
		if (!_walkers.TryGetValue(player, out var value))
		{
			value = new Walker
			{
				LastPosition = position
			};
			_walkers[player] = value;
		}
		Vector3 vector = position - value.LastPosition;
		value.LastPosition = position;
		value.Velocity = ((vector.sqrMagnitude > 100f) ? Vector3.zero : Vector3.Lerp(value.Velocity, vector / dt, Mathf.Clamp01(8f * dt)));
		value.Seen = true;
		return value;
	}

	private void AskAround(Vector3 point, float radius, float chunkSize)
	{
		float num = radius + chunkSize;
		int num2 = Mathf.FloorToInt((point.x - num) / chunkSize);
		int num3 = Mathf.FloorToInt((point.x + num) / chunkSize);
		int num4 = Mathf.FloorToInt((point.z - num) / chunkSize);
		int num5 = Mathf.FloorToInt((point.z + num) / chunkSize);
		for (int i = num2; i <= num3; i++)
		{
			for (int j = num4; j <= num5; j++)
			{
				Vector3 center = new Vector3(((float)i + 0.5f) * chunkSize, 0f, ((float)j + 0.5f) * chunkSize);
				float num6 = center.x - point.x;
				float num7 = center.z - point.z;
				float num8 = Mathf.Sqrt(num6 * num6 + num7 * num7);
				float num9 = 1f - Mathf.Clamp01((num8 - radius) / chunkSize);
				if (num9 <= 0f)
				{
					continue;
				}
				Vector2Int vector2Int = new Vector2Int(i, j);
				if (!_chunks.TryGetValue(vector2Int, out var value))
				{
					if (_spawnBudget <= 0 || !IsWet(vector2Int, center))
					{
						continue;
					}
					value = Spawn(vector2Int, center);
					if (value == null)
					{
						continue;
					}
					_spawnBudget--;
				}
				value.Target = Mathf.Max(value.Target, num9);
			}
		}
	}

	private bool IsWet(Vector2Int cell, Vector3 center)
	{
		if (_wetCells.TryGetValue(cell, out var value))
		{
			return value;
		}
		if (!ZoneSystem.instance.IsZoneLoaded(center))
		{
			return false;
		}
		if (_wetCells.Count >= 4096)
		{
			_wetCells.Clear();
		}
		float num = Frostwalker.SampleSurface(center);
		value = num > -1000f && (!ZoneSystem.instance.GetGroundHeight(center, out var height) || num - height >= 0.1f);
		_wetCells[cell] = value;
		return value;
	}

	private Chunk Spawn(Vector2Int cell, Vector3 center)
	{
		GameObject gameObject = FloeTemplate.Get();
		if (gameObject == null)
		{
			return null;
		}
		int num = (cell.x * 73856093) ^ (cell.y * 19349663);
		float y = 90f * (float)(num & 3) + (float)((num >> 2) & 0xFF) / 255f * 2f * 4f - 4f;
		Chunk chunk = new Chunk
		{
			Center = center,
			Rotation = Quaternion.Euler(0f, y, 0f),
			Drop = (float)((num >> 10) & 0xFF) / 255f * 0.035f
		};
		if (_pool.Count > 0)
		{
			chunk.Root = _pool.Pop();
			chunk.Root.transform.rotation = chunk.Rotation;
		}
		else
		{
			chunk.Root = Object.Instantiate(gameObject, center, chunk.Rotation);
			chunk.Root.name = "EL_FrostwalkerChunk";
		}
		chunk.Volume = Frostwalker.FindWaterVolume(center);
		Place(chunk);
		chunk.Root.SetActive(value: true);
		_chunks[cell] = chunk;
		return chunk;
	}

	private void Recycle(GameObject root)
	{
		if (_pool.Count < 48)
		{
			root.SetActive(value: false);
			_pool.Push(root);
		}
		else
		{
			Object.Destroy(root);
		}
	}

	private void GrowAndMelt(float dt)
	{
		_melted.Clear();
		foreach (KeyValuePair<Vector2Int, Chunk> chunk in _chunks)
		{
			Chunk value = chunk.Value;
			if (value.Root == null)
			{
				_melted.Add(chunk.Key);
				continue;
			}
			value.Size = ((value.Target > value.Size) ? Mathf.Min(value.Target, value.Size + 2.5f * dt) : Mathf.Max(value.Target, value.Size - 0.6f * dt));
			if (value.Size <= 0f)
			{
				Recycle(value.Root);
				_melted.Add(chunk.Key);
			}
			else
			{
				Place(value);
			}
		}
		foreach (Vector2Int item in _melted)
		{
			_chunks.Remove(item);
		}
	}

	private void Place(Chunk chunk)
	{
		float num = _chunkSize * 1.12f / (2f * FloeTemplate.HalfWidth) * chunk.Size;
		float num2 = ((chunk.Volume != null) ? chunk.Volume.GetWaterSurface(new Vector3(chunk.Center.x, ZoneSystem.instance.m_waterLevel, chunk.Center.z)) : Frostwalker.SampleSurface(chunk.Center));
		if (num2 < -1000f)
		{
			num2 = ZoneSystem.instance.m_waterLevel;
		}
		Transform transform = chunk.Root.transform;
		transform.localScale = Vector3.one * Mathf.Max(0.001f, num);
		Vector3 vector = chunk.Rotation * (FloeTemplate.Center * num);
		transform.position = new Vector3(y: num2 + 0.05f - chunk.Drop - (1f - chunk.Size) * 0.35f - FloeTemplate.Top * num, x: chunk.Center.x - vector.x, z: chunk.Center.z - vector.z);
	}

	private void ClearChunks()
	{
		foreach (Chunk value in _chunks.Values)
		{
			if (value.Root != null)
			{
				Object.Destroy(value.Root);
			}
		}
		_chunks.Clear();
		foreach (GameObject item in _pool)
		{
			if (item != null)
			{
				Object.Destroy(item);
			}
		}
		_pool.Clear();
	}
}
