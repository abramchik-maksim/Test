using CarXTest.Core;
using UnityEngine;

namespace CarXTest.Towers
{
	/// <summary>
	/// Common stuff shared by every tower: range, fire cooldown, current target.
	/// Subclasses only handle what actually differs - projectile spawning, aiming, prediction.
	/// Target picking is delegated to ITargetSelector.
	/// </summary>
	public abstract class TowerBase : MonoBehaviour
	{
		[Tooltip("Maximum distance at which the tower can shoot target")]
		[SerializeField] protected float m_range = 4f;

		[Tooltip("Seconds between shots")]
		[SerializeField] protected float m_shootInterval = 0.5f;

		[Tooltip("Color of the range gizmo drawn in the editor")]
		[SerializeField] private Color m_gizmoColor = new Color(1f, 0.6f, 0f, 0.35f);

		protected ITargetSelector m_targetSelector;
		protected ITargetable m_currentTarget;

		private float m_lastShotTime = float.NegativeInfinity;

		protected virtual void Awake()
		{
			m_targetSelector = CreateTargetSelector();
		}

		protected virtual ITargetSelector CreateTargetSelector()
		{
			return new ClosestTargetSelector();
		}

		protected bool IsCooldownReady => Time.time >= m_lastShotTime + m_shootInterval;

		protected void NoteShotFired()
		{
			m_lastShotTime = Time.time;
		}

		protected void RefreshCurrentTarget()
		{
			if (m_currentTarget != null && m_currentTarget.IsAlive)
			{
				if ((m_currentTarget.Position - transform.position).sqrMagnitude <= m_range * m_range)
					return;
			}

			m_currentTarget = m_targetSelector.FindTarget(transform.position, m_range);
		}

#if UNITY_EDITOR
		protected virtual void OnDrawGizmosSelected()
		{
			Gizmos.color = m_gizmoColor;
			Gizmos.DrawWireSphere(transform.position, m_range);
		}
#endif
	}
}
