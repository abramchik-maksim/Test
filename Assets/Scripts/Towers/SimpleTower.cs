using CarXTest.Projectiles;
using UnityEngine;

namespace CarXTest.Towers
{
	/// <summary>
	/// Tower that spawns homing GuidedProjectile shots. Each frame: refresh target,
	/// fire if cooldown is ready. Aiming is done by the projectile itself.
	/// </summary>
	public sealed class SimpleTower : TowerBase
	{
		[Tooltip("Prefab containing a GuidedProjectile component")]
		[SerializeField] private GameObject m_projectilePrefab;

		[Tooltip("Offset from the tower origin used as the spawn point.")]
		[SerializeField] private Vector3 m_muzzleOffset = new Vector3(0f, 1.5f, 0f);

		[Tooltip("Projectile speed.")]
		[SerializeField] private float m_projectileSpeed = 12f;

		public float ProjectileSpeed
		{
			get => m_projectileSpeed;
			set => m_projectileSpeed = Mathf.Max(0.01f, value);
		}

		private void Update()
		{
			if (m_projectilePrefab == null)
				return;

			RefreshCurrentTarget();
			if (m_currentTarget == null)
				return;

			if (!IsCooldownReady)
				return;

			Fire();
			NoteShotFired();
		}

		private void Fire()
		{
			var spawnPoint = transform.position + m_muzzleOffset;
			var instance = Instantiate(m_projectilePrefab, spawnPoint, Quaternion.identity);
			var projectile = instance.GetComponent<GuidedProjectile>();
			if (projectile == null)
			{
				Debug.LogError($"[CarXTest] {name}: m_projectilePrefab is missing a GuidedProjectile component.", this);
				Destroy(instance);
				return;
			}

			projectile.Initialize(m_currentTarget, m_projectileSpeed);
		}
	}
}
