using System;
using UnityEngine;

namespace CarXTest.Towers
{
	/// <summary>
	/// Smooth turret rotation. Two things:
	///   1) rotate pivot toward aim point with limited deg/sec;
	///   2) tell the caller if pivot is already close enough to fire.
	/// </summary>
	[Serializable]
	public sealed class TurretAimer
	{
		[Tooltip("Maximum rotation rate in degrees / second.")]
		[SerializeField] private float m_rotationSpeed = 240f;

		[Tooltip("Pivot is considered OnTarget once angle to the desired direction is below this threshold.")]
		[SerializeField, Range(0.1f, 30f)] private float m_aimAngleThreshold = 2.5f;

		[Tooltip("If true only yaw is rotated and vertical aim is dropped from the aim direction.")]
		[SerializeField] private bool m_constrainPitch = false;

		public float RotationSpeed
		{
			get => m_rotationSpeed;
			set => m_rotationSpeed = Mathf.Max(0f, value);
		}

		// Rotates pivot one step toward aimPoint at m_rotationSpeed deg/sec.
		// Returns true when the pivot is within m_aimAngleThreshold of the target direction.
		public bool Tick(Transform pivot, Vector3 aimPoint, float deltaTime)
		{
			if (pivot == null) return false;

			if (!TryBuildAimRotation(pivot, aimPoint, out var target))
				return false;

			float maxDegrees = m_rotationSpeed * deltaTime;
			pivot.rotation = Quaternion.RotateTowards(pivot.rotation, target, maxDegrees);
			return IsAimedAt(pivot, aimPoint);
		}

		private bool IsAimedAt(Transform pivot, Vector3 aimPoint)
		{
			if (pivot == null) return false;

			var to = aimPoint - pivot.position;
			if (m_constrainPitch)
				to = Vector3.ProjectOnPlane(to, Vector3.up);

			if (to.sqrMagnitude < 1e-6f)
				return true;

			var forward = m_constrainPitch
				? Vector3.ProjectOnPlane(pivot.forward, Vector3.up)
				: pivot.forward;

			if (forward.sqrMagnitude < 1e-6f)
				return false;

			var angle = Vector3.Angle(forward, to);
			return angle <= m_aimAngleThreshold;
		}

		private bool TryBuildAimRotation(Transform pivot, Vector3 aimPoint, out Quaternion target)
		{
			target = pivot.rotation;
			var dir = aimPoint - pivot.position;
			if (m_constrainPitch)
				dir = Vector3.ProjectOnPlane(dir, Vector3.up);

			if (dir.sqrMagnitude < 1e-6f)
				return false;

			target = Quaternion.LookRotation(dir, Vector3.up);
			return true;
		}
	}
}
