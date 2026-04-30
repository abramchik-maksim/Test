using UnityEngine;

namespace CarXTest.Projectiles
{
	/// <summary>
	/// Lead-shot math used at runtime by towers (CannonTower) to find where to aim
	/// for a moving target.
	///
	/// Two solvers:
	///   TrySolveLinearIntercept    - straight projectile, constant speed.
	///   TrySolveBallisticIntercept - projectile under gravity (parabolic arc).
	///
	/// Pure static math, no MonoBehaviour and no Unity-side state. As a side benefit
	/// it is also trivially covered by EditMode tests (BallisticSolverTests).
	/// </summary>
	public static class BallisticSolver
	{
		// epsilon for "is this float basically zero" checks
		private const float Epsilon = 1e-6f;

		/// <summary>
		/// Lead-shot for a straight projectile with constant speed.
		///
		/// Math:
		///   need |P + V*t - O| = s*t  =>  |D + V*t|^2 = (s*t)^2,  where D = P - O
		///   =>  (V*V - s^2) * t^2 + 2*(D*V) * t + D*D = 0    // quadratic in t
		///
		/// Pick smallest positive root = earliest meeting time. Returns false if no
		/// positive solution exists (target is too fast / running away).
		/// </summary>
		public static bool TrySolveLinearIntercept(
			Vector3 origin,
			Vector3 targetPosition,
			Vector3 targetVelocity,
			float projectileSpeed,
			out Vector3 aimPoint,
			out float timeToImpact)
		{
			aimPoint = targetPosition;
			timeToImpact = 0f;

			if (projectileSpeed <= Epsilon)
				return false;

			var d = targetPosition - origin;
			float a = Vector3.Dot(targetVelocity, targetVelocity) - projectileSpeed * projectileSpeed;
			float b = 2f * Vector3.Dot(d, targetVelocity);
			float c = Vector3.Dot(d, d);

			float t;

			if (Mathf.Abs(a) < Epsilon)
			{
				// degenerate case: target speed == projectile speed, quadratic collapses to linear
				if (Mathf.Abs(b) < Epsilon)
					return false;

				t = -c / b;
			}
			else
			{
				float discriminant = b * b - 4f * a * c;
				if (discriminant < 0f)
					return false;

				float sqrtD = Mathf.Sqrt(discriminant);
				float t1 = (-b - sqrtD) / (2f * a);
				float t2 = (-b + sqrtD) / (2f * a);

				if (!TryPickEarliestPositive(t1, t2, out t))
					return false;
			}

			if (t <= 0f || float.IsNaN(t) || float.IsInfinity(t))
				return false;

			aimPoint = targetPosition + targetVelocity * t;
			timeToImpact = t;
			return true;
		}

		// returns the smaller of two roots if it is > 0, otherwise the bigger one if > 0
		private static bool TryPickEarliestPositive(float t1, float t2, out float t)
		{
			if (t2 < t1) (t1, t2) = (t2, t1); // sort so t1 <= t2

			if (t1 > 0f) { t = t1; return true; }
			if (t2 > 0f) { t = t2; return true; }

			t = 0f;
			return false;
		}

		/// <summary>
		/// Find initial velocity v0 so that a projectile launched from `origin` with v0 under constant
		/// gravity hits a target moving with constant velocity.
		///
		/// The full closed form is a quartic in t which is unstable in floats, so we iterate
		/// the simpler "stationary" sub-problem until t converges:
		///   1. guess t, predict target at T = P + V*t;
		///   2. solve stationary ballistic (origin -> T, fixed g) for v0 and new t;
		///   3. plug new t back into step 1.
		///
		/// Converges in ~4-8 iterations for normal TD speeds. Returns false when no arc fits
		/// (e.g. target too far for given muzzle speed).
		///
		/// The stationary sub-problem uses the textbook formula in tan(theta):
		///   tan(theta) = ( s^2 +- sqrt( s^4 - g*(g*d^2 + 2*h*s^2) ) ) / (g*d)
		/// where d = horizontal range, h = height delta, g = |gravity|, s = muzzle speed.
		/// We keep the low arc (smaller flight time) - it lands earlier and is harder for
		/// the target to outrun.
		/// </summary>
		public static bool TrySolveBallisticIntercept(
			Vector3 origin,
			Vector3 targetPosition,
			Vector3 targetVelocity,
			float projectileSpeed,
			Vector3 gravity,
			out Vector3 initialVelocity,
			out float timeToImpact)
		{
			initialVelocity = Vector3.zero;
			timeToImpact = 0f;

			if (projectileSpeed <= Epsilon)
				return false;

			float gMag = gravity.magnitude;
			if (gMag < Epsilon)
			{
				// no gravity = same problem as linear lead shot, just delegate
				if (!TrySolveLinearIntercept(origin, targetPosition, targetVelocity, projectileSpeed, out var aim, out timeToImpact))
					return false;

				var dir = aim - origin;
				if (dir.sqrMagnitude < Epsilon)
					return false;

				initialVelocity = dir.normalized * projectileSpeed;
				return true;
			}

			Vector3 up = -gravity / gMag;

			// rough first guess: distance / speed. iterations will fix it.
			float t = (targetPosition - origin).magnitude / projectileSpeed;
			Vector3 vCandidate = Vector3.zero;

			const int MaxIterations = 8;
			const float Tolerance = 1e-3f;

			for (int i = 0; i < MaxIterations; ++i)
			{
				var predicted = targetPosition + targetVelocity * t;

				if (!TrySolveStationaryBallistic(origin, predicted, projectileSpeed, gMag, up, out vCandidate, out var newT))
					return false;

				if (Mathf.Abs(newT - t) < Tolerance)
				{
					t = newT;
					break;
				}

				t = newT;
			}

			initialVelocity = vCandidate;
			timeToImpact = t;
			return true;
		}

		// Stationary case: given a fixed target, return v0 needed to hit it under gravity.
		// If both arcs (low and high) are valid, picks the low one (shorter flight time).
		private static bool TrySolveStationaryBallistic(
			Vector3 origin,
			Vector3 target,
			float speed,
			float gMag,
			Vector3 up,
			out Vector3 velocity,
			out float timeToImpact)
		{
			velocity = Vector3.zero;
			timeToImpact = 0f;

			var delta = target - origin;
			float h = Vector3.Dot(delta, up);
			Vector3 horizontalDelta = delta - h * up;
			float d = horizontalDelta.magnitude;

			if (d < Epsilon)
			{
				// target is directly above/below the origin: straight-up shot
				float disc = speed * speed - 2f * gMag * h;
				if (disc < 0f)
					return false;

				float root = Mathf.Sqrt(disc);
				// two solutions, pick the earlier one
				float tA = (speed + root) / gMag;
				float tB = (speed - root) / gMag;
				if (!TryPickEarliestPositive(tA, tB, out timeToImpact))
					return false;

				velocity = up * speed;
				return true;
			}

			float s2 = speed * speed;
			float s4 = s2 * s2;
			float discriminant = s4 - gMag * (gMag * d * d + 2f * h * s2);
			if (discriminant < 0f)
				return false;

			float sqrtDisc = Mathf.Sqrt(discriminant);
			float tanLow = (s2 - sqrtDisc) / (gMag * d);
			float tanHigh = (s2 + sqrtDisc) / (gMag * d);

			if (!TryBuildArc(d, horizontalDelta / d, up, speed, tanLow, out var velLow, out var tLow))
				velLow = Vector3.zero;

			if (!TryBuildArc(d, horizontalDelta / d, up, speed, tanHigh, out var velHigh, out var tHigh))
				velHigh = Vector3.zero;

			bool lowOk = tLow > 0f && !float.IsNaN(tLow) && !float.IsInfinity(tLow);
			bool highOk = tHigh > 0f && !float.IsNaN(tHigh) && !float.IsInfinity(tHigh);

			if (!lowOk && !highOk)
				return false;

			if (lowOk && (!highOk || tLow <= tHigh))
			{
				velocity = velLow;
				timeToImpact = tLow;
			}
			else
			{
				velocity = velHigh;
				timeToImpact = tHigh;
			}

			return true;
		}

		private static bool TryBuildArc(
			float d,
			Vector3 horizontalDir,
			Vector3 up,
			float speed,
			float tanTheta,
			out Vector3 velocity,
			out float time)
		{
			velocity = Vector3.zero;
			time = 0f;

			float cosTheta = 1f / Mathf.Sqrt(1f + tanTheta * tanTheta);
			float sinTheta = tanTheta * cosTheta;

			float horizontalSpeed = speed * cosTheta;
			if (horizontalSpeed < Epsilon)
				return false;

			velocity = horizontalDir * horizontalSpeed + up * (speed * sinTheta);
			time = d / horizontalSpeed;
			return true;
		}
	}
}
