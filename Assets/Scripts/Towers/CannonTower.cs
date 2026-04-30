using CarXTest.Projectiles;
using UnityEngine;

namespace CarXTest.Towers
{
	/// <summary>
	/// Cannon tower with lead shot.
	///
	/// Each frame: refresh target -> ask BallisticSolver for aim point -> rotate turret via
	/// TurretAimer -> when aimer says we are on target and cooldown is ready, spawn projectile.
	///
	/// Two modes: Linear (no gravity) and Parabolic (under Physics.gravity).
	/// </summary>
	public sealed class CannonTower : TowerBase
	{
		public enum FireMode
		{
			Linear,
			Parabolic
		}

		[Header("Projectile")]
		[Tooltip("Prefab containing a CannonProjectile component.")]
		[SerializeField] private GameObject m_projectilePrefab;

		[Tooltip("Muzzle transform. Projectiles spawn here. Should be a child of the turret pivot.")]
		[SerializeField] private Transform m_shootPoint;

		[Tooltip("Projectile speed.")]
		[SerializeField] private float m_projectileSpeed = 12f;

		[Header("Aiming")]
		[Tooltip("Transform that physically rotates to face the target.")]
		[SerializeField] private Transform m_turretPivot;

		[Tooltip("Smoothly tracks the predicted aim point.")]
		[SerializeField] private TurretAimer m_aimer = new TurretAimer();

		[Tooltip("Linear = straight shot, Parabolic = arc under gravity.")]
		[SerializeField] private FireMode m_fireMode = FireMode.Linear;

		public FireMode CurrentFireMode
		{
			get => m_fireMode;
			set => m_fireMode = value;
		}

		public TurretAimer Aimer => m_aimer;

		public float ProjectileSpeed
		{
			get => m_projectileSpeed;
			set => m_projectileSpeed = Mathf.Max(0.01f, value);
		}

		// cached for gizmos
		private Vector3? m_lastAimPoint;
		private Vector3? m_lastImpactPoint;

		private Transform Pivot => m_turretPivot != null ? m_turretPivot : transform;
		private Transform Muzzle => m_shootPoint != null ? m_shootPoint : Pivot;

		private void Update()
		{
			if (m_projectilePrefab == null)
				return;

			RefreshCurrentTarget();

			if (m_currentTarget == null)
			{
				m_lastAimPoint = null;
				m_lastImpactPoint = null;
				return;
			}

			if (!TrySolveAim(out var aimDirectionPoint, out var impactPoint, out var initialVelocity))
			{
				m_lastAimPoint = null;
				m_lastImpactPoint = null;
				return;
			}

			m_lastAimPoint = aimDirectionPoint;
			m_lastImpactPoint = impactPoint;

			bool onTarget = m_aimer.Tick(Pivot, aimDirectionPoint, Time.deltaTime);

			if (onTarget && IsCooldownReady)
			{
				Fire(initialVelocity);
				NoteShotFired();
			}
		}

		// Returns two points:
		//   aimDirectionPoint - lies along v0, this is what we feed to the aimer to rotate the turret.
		//   impactPoint       - actual predicted hit position. Used only for gizmos.
		// In linear mode they are the same. In parabolic mode they differ because the projectile arcs.
		private bool TrySolveAim(out Vector3 aimDirectionPoint, out Vector3 impactPoint, out Vector3 initialVelocity)
		{
			aimDirectionPoint = default;
			impactPoint = default;
			initialVelocity = default;

			var origin = Muzzle.position;
			var targetPos = m_currentTarget.Position;
			var targetVel = m_currentTarget.Velocity;

			switch (m_fireMode)
			{
				case FireMode.Linear:
					if (!BallisticSolver.TrySolveLinearIntercept(origin, targetPos, targetVel, m_projectileSpeed, out var linearAim, out var tLin))
						return false;

					var direction = linearAim - origin;
					if (direction.sqrMagnitude < 1e-6f)
						return false;

					initialVelocity = direction.normalized * m_projectileSpeed;
					aimDirectionPoint = linearAim;
					impactPoint = targetPos + targetVel * tLin;
					return true;

				case FireMode.Parabolic:
					if (!BallisticSolver.TrySolveBallisticIntercept(origin, targetPos, targetVel, m_projectileSpeed, Physics.gravity, out initialVelocity, out var tPar))
						return false;

					aimDirectionPoint = origin + initialVelocity * tPar;
					impactPoint = targetPos + targetVel * tPar;
					return true;
			}

			return false;
		}

		private void Fire(Vector3 initialVelocity)
		{
			var instance = Instantiate(m_projectilePrefab, Muzzle.position, Quaternion.LookRotation(initialVelocity.sqrMagnitude > 1e-6f ? initialVelocity : Pivot.forward, Vector3.up));
			var projectile = instance.GetComponent<CannonProjectile>();
			if (projectile == null)
			{
				Debug.LogError($"[CarXTest] {name}: m_projectilePrefab is missing a CannonProjectile component.", this);
				Destroy(instance);
				return;
			}

			projectile.Initialize(initialVelocity, m_fireMode == FireMode.Parabolic);
		}

#if UNITY_EDITOR
		protected override void OnDrawGizmosSelected()
		{
			base.OnDrawGizmosSelected();

			if (m_lastAimPoint.HasValue)
			{
				// yellow line: where the muzzle is currently pointing
				Gizmos.color = new Color(1f, 0.85f, 0f, 1f);
				Gizmos.DrawLine(Muzzle.position, m_lastAimPoint.Value);
			}

			if (m_lastImpactPoint.HasValue)
			{
				// red sphere: predicted impact (lead point), works for both modes
				Gizmos.color = Color.red;
				Gizmos.DrawSphere(m_lastImpactPoint.Value, 0.18f);
			}
		}
#endif
	}
}
