using UnityEngine;

namespace CarXTest.Enemy
{
	/// <summary>
	/// Moves enemy toward a waypoint via Rigidbody.MovePosition (kinematic + interpolated).
	/// Exposes current Velocity so towers can lead-shot a moving target.
	/// </summary>
	[RequireComponent(typeof(Rigidbody))]
	public sealed class EnemyMover : MonoBehaviour
	{
		[Tooltip("World space movement speed.")]
		[SerializeField] private float m_speed = 2f;

		[Tooltip("How close to the waypoint counts as 'reached' that triggers OnReached event.")]
		[SerializeField] private float m_reachDistance = 0.3f;

		private Rigidbody m_rigidbody;
		private Transform m_target;
		private Vector3 m_velocity;

		public Vector3 Velocity => m_velocity;

		public event System.Action OnReached;

		private void Awake()
		{
			m_rigidbody = GetComponent<Rigidbody>();
			m_rigidbody.useGravity = false;
			m_rigidbody.isKinematic = true;
			m_rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
		}

		public void SetTarget(Transform target)
		{
			m_target = target;
		}

		public void ResetState()
		{
			m_velocity = Vector3.zero;
			m_target = null;
		}

		// Hard-teleport. Just writing transform.position is not enough: the rigidbody is
		// interpolated, and pool-recycled monsters carry the interpolation buffer of their
		// previous death position. So we briefly turn interpolation off, set position +
		// rotation directly on the rigidbody, then restore the flag.
		public void Teleport(Vector3 position, Quaternion rotation)
		{
			var saved = m_rigidbody.interpolation;
			m_rigidbody.interpolation = RigidbodyInterpolation.None;
			m_rigidbody.position = position;
			m_rigidbody.rotation = rotation;

			// keep transform in sync explicitly so any Update() reading transform.position
			// this frame sees the new value
			var t = transform;
			t.position = position;
			t.rotation = rotation;
			m_rigidbody.interpolation = saved;

			m_velocity = Vector3.zero;
		}

		private void FixedUpdate()
		{
			if (m_target == null)
			{
				m_velocity = Vector3.zero;
				return;
			}

			var delta = m_target.position - m_rigidbody.position;
			var distance = delta.magnitude;

			if (distance <= m_reachDistance)
			{
				m_velocity = Vector3.zero;
				OnReached?.Invoke();
				return;
			}

			var direction = delta / distance;
			m_velocity = direction * m_speed;

			m_rigidbody.MovePosition(m_rigidbody.position + m_velocity * Time.fixedDeltaTime);
		}
	}
}
