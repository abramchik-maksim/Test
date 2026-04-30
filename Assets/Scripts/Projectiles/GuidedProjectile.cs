using CarXTest.Core;
using UnityEngine;

namespace CarXTest.Projectiles
{
	/// <summary>
	/// Homing projectile that closes on its target every frame.
	/// </summary>
	public sealed class GuidedProjectile : ProjectileBase
	{
		private float m_speedPerSecond = 12f;

		private ITargetable m_target;

		public void Initialize(ITargetable target, float speedPerSecond)
		{
			m_target = target;
			m_speedPerSecond = Mathf.Max(0.01f, speedPerSecond);
		}

		protected override void Update()
		{
			base.Update();
			if (m_target == null || !m_target.IsAlive)
			{
				Despawn();
				return;
			}

			var step = m_speedPerSecond * Time.deltaTime;
			var to = m_target.Position - transform.position;
			var distance = to.magnitude;

			if (distance <= step)
			{
				transform.position = m_target.Position;
				return;
			}

			transform.position += to / distance * step;
			transform.rotation = Quaternion.LookRotation(to);
		}
	}
}
