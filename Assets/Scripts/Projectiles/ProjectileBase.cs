using CarXTest.Core;
using UnityEngine;

namespace CarXTest.Projectiles
{
	/// <summary>
	/// Shared behavior for any projectile spawned by a tower.
	/// </summary>
	public abstract class ProjectileBase : MonoBehaviour
	{
		[Tooltip("Projectile Damage.")]
		[SerializeField] protected int m_damage = 10;

		[Tooltip("Projectile max Lifetime.")]
		[SerializeField] protected float m_lifetime = 10f;

		private float m_spawnTime;
		private bool m_isDespawning;

		protected virtual void OnEnable()
		{
			m_spawnTime = Time.time;
			m_isDespawning = false;
		}

		protected virtual void Update()
		{
			if (m_isDespawning) return;

			if (Time.time - m_spawnTime >= m_lifetime)
				Despawn();
		}

		protected virtual void OnTriggerEnter(Collider other)
		{
			if (m_isDespawning) return;

			var damageable = other.GetComponentInParent<IDamageable>();
			if (damageable == null || !damageable.IsAlive)
				return;

			damageable.TakeDamage(m_damage);
			Despawn();
		}

		protected void Despawn()
		{
			if (m_isDespawning) return;
			m_isDespawning = true;
			Destroy(gameObject);
		}
	}
}
