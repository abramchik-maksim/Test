using System;
using CarXTest.Core;
using UnityEngine;

namespace CarXTest.Enemy
{
	/// <summary>
	/// Glue over Health + EnemyMover. Acts as ITargetable for towers, manages registry
	/// register/unregister on enable/disable, and bridges OnDied / OnReached into one
	/// Despawned event so Spawner can release back to the pool.
	/// </summary>
	[RequireComponent(typeof(Health))]
	[RequireComponent(typeof(EnemyMover))]
	[RequireComponent(typeof(Rigidbody))]
	[RequireComponent(typeof(Collider))]
	public sealed class Monster : MonoBehaviour, ITargetable
	{
		private Health m_health;
		private EnemyMover m_mover;

		public event Action<Monster> Despawned;

		public Vector3 Position => transform.position;
		public Vector3 Velocity => m_mover != null ? m_mover.Velocity : Vector3.zero;

		public bool IsAlive => m_health != null && m_health.IsAlive && gameObject.activeInHierarchy;

		private void Awake()
		{
			m_health = GetComponent<Health>();
			m_mover = GetComponent<EnemyMover>();

			m_health.OnDied += HandleDied;
			m_mover.OnReached += HandleReached;
		}

		private void OnDestroy()
		{
			if (m_health != null) m_health.OnDied -= HandleDied;
			if (m_mover != null) m_mover.OnReached -= HandleReached;
		}

		private void OnEnable()
		{
			TargetRegistry.Register(this);
		}

		private void OnDisable()
		{
			TargetRegistry.Unregister(this);
		}

		// Called by Spawner when this monster comes out of the pool.
		// Resets state and re-points the mover at the chosen waypoint.
		public void Initialize(Vector3 spawnPosition, Transform waypoint)
		{
			m_mover.ResetState();
			m_mover.Teleport(spawnPosition, Quaternion.identity);

			m_health.ResetHealth();
			m_mover.SetTarget(waypoint);
		}

		private void HandleDied()
		{
			Despawned?.Invoke(this);
		}

		private void HandleReached()
		{
			Despawned?.Invoke(this);
		}
	}
}
