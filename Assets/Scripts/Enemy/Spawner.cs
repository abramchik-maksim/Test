using UnityEngine;
using UnityEngine.Pool;

namespace CarXTest.Enemy
{
	/// <summary>
	/// Spawns Monsters on a fixed interval through <see cref="ObjectPool{T}"/>.
	/// </summary>
	public sealed class Spawner : MonoBehaviour
	{
		[Tooltip("Seconds between consecutive spawns.")]
		[SerializeField] private float m_interval = 3f;

		[Tooltip("Position spawned monsters will move to.")]
		[SerializeField] private GameObject m_moveTarget;

		[Tooltip("Monster prefab used by the pool (e.g. Assets/Prefabs/Enemies/Monster.prefab).")]
		[SerializeField] private Monster m_enemyPrefab;

		[Tooltip("Initial pool capacity. Instances are created lazily on demand.")]
		[SerializeField] private int m_defaultPoolCapacity = 8;

		[Tooltip("Max simultaneously alive instances.")]
		[SerializeField] private int m_maxPoolSize = 32;

		[Tooltip("Delay before the very first spawn, in seconds.")]
		[SerializeField] private float m_initialDelay = -1f;

		private ObjectPool<Monster> m_pool;
		
		private float m_nextSpawnTime;

		private void Awake()
		{
			m_pool = new ObjectPool<Monster>(
				createFunc: CreateMonster,
				actionOnGet: OnGetFromPool,
				actionOnRelease: OnReleaseToPool,
				actionOnDestroy: OnDestroyPoolObject,
				collectionCheck: false,
				defaultCapacity: m_defaultPoolCapacity,
				maxSize: m_maxPoolSize);

			float delay = m_initialDelay >= 0f ? m_initialDelay : m_interval;
			m_nextSpawnTime = Time.time + delay;
		}

		private void OnDestroy()
		{
			m_pool?.Dispose();
		}

		private void Update()
		{
			if (m_enemyPrefab == null || m_moveTarget == null)
				return;

			if (Time.time < m_nextSpawnTime)
				return;

			SpawnOne();
			
			m_nextSpawnTime = Time.time + Mathf.Max(0.01f, m_interval);
		}

		private void SpawnOne()
		{
			var monster = m_pool.Get();
			monster.Initialize(transform.position, m_moveTarget.transform);
		}

		private Monster CreateMonster()
		{
			var instance = Instantiate(m_enemyPrefab);
			instance.Despawned += ReleaseMonster;
			return instance;
		}

		private void OnGetFromPool(Monster monster)
		{
			monster.gameObject.SetActive(true);
		}

		private void OnReleaseToPool(Monster monster)
		{
			monster.gameObject.SetActive(false);
		}

		private void OnDestroyPoolObject(Monster monster)
		{
			if (monster == null) return;
			monster.Despawned -= ReleaseMonster;
			Destroy(monster.gameObject);
		}

		private void ReleaseMonster(Monster monster)
		{
			if (monster == null || !monster.gameObject.activeSelf)
				return;
			m_pool.Release(monster);
		}
	}
}
