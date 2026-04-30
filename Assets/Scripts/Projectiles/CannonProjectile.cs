using UnityEngine;

namespace CarXTest.Projectiles
{
	/// <summary>
	/// Unguided cannon shell.
	/// </summary>
	[RequireComponent(typeof(Rigidbody))]
	public sealed class CannonProjectile : ProjectileBase
	{
		private Rigidbody m_rigidbody;

		protected override void OnEnable()
		{
			base.OnEnable();
			if (m_rigidbody == null)
				m_rigidbody = GetComponent<Rigidbody>();

			m_rigidbody.linearVelocity = Vector3.zero;
			m_rigidbody.angularVelocity = Vector3.zero;
			m_rigidbody.useGravity = false;
		}

		public void Initialize(Vector3 initialVelocity, bool useGravity)
		{
			if (m_rigidbody == null)
				m_rigidbody = GetComponent<Rigidbody>();

			m_rigidbody.useGravity = useGravity;
			m_rigidbody.linearVelocity = initialVelocity;

			if (initialVelocity.sqrMagnitude > 1e-6f)
				transform.rotation = Quaternion.LookRotation(initialVelocity, Vector3.up);
		}
	}
}
