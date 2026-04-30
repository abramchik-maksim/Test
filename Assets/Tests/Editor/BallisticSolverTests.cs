using CarXTest.Projectiles;
using NUnit.Framework;
using UnityEngine;

namespace CarXTest.Tests
{
	[TestFixture]
	public class BallisticSolverTests
	{
		private const float PositionTolerance = 0.05f;

		// Linear

		[Test]
		public void Linear_StationaryTarget_AimsAtCurrentPosition()
		{
			var origin = new Vector3(0f, 0f, 0f);
			var target = new Vector3(10f, 0f, 0f);
			var velocity = Vector3.zero;
			float speed = 5f;

			Assert.IsTrue(BallisticSolver.TrySolveLinearIntercept(origin, target, velocity, speed, out var aim, out var t));
			Assert.That(Vector3.Distance(aim, target), Is.LessThan(PositionTolerance));
			Assert.That(t, Is.EqualTo(2f).Within(0.01f));
		}

		[Test]
		public void Linear_TargetCrossingPerpendicular_LeadsAhead()
		{
			var origin = Vector3.zero;
			var target = new Vector3(10f, 0f, 0f);
			var velocity = new Vector3(0f, 0f, 3f);
			float speed = 5f;

			Assert.IsTrue(BallisticSolver.TrySolveLinearIntercept(origin, target, velocity, speed, out var aim, out var t));

			var expected = target + velocity * t;
			Assert.That(Vector3.Distance(aim, expected), Is.LessThan(PositionTolerance));

			Assert.That(Vector3.Distance(aim, origin), Is.EqualTo(speed * t).Within(0.01f));
		}

		[Test]
		public void Linear_TargetFleeingFasterThanProjectile_HasNoSolution()
		{
			var origin = Vector3.zero;
			var target = new Vector3(5f, 0f, 0f);
			var velocity = new Vector3(20f, 0f, 0f);
			float speed = 5f;

			Assert.IsFalse(BallisticSolver.TrySolveLinearIntercept(origin, target, velocity, speed, out _, out _));
		}

		[Test]
		public void Linear_TargetClosingIn_PicksSmallestPositiveRoot()
		{
			var origin = Vector3.zero;
			var target = new Vector3(20f, 0f, 0f);
			var velocity = new Vector3(-2f, 0f, 0f);
			float speed = 5f;

			Assert.IsTrue(BallisticSolver.TrySolveLinearIntercept(origin, target, velocity, speed, out var aim, out var t));
			Assert.That(t, Is.GreaterThan(0f));

			Assert.That(Vector3.Distance(aim, origin), Is.EqualTo(speed * t).Within(0.01f));
			Assert.That(Vector3.Distance(aim, target + velocity * t), Is.LessThan(PositionTolerance));
		}

		[Test]
		public void Linear_ZeroProjectileSpeed_HasNoSolution()
		{
			Assert.IsFalse(BallisticSolver.TrySolveLinearIntercept(
				Vector3.zero,
				new Vector3(5f, 0f, 0f),
				Vector3.zero,
				0f,
				out _,
				out _));
		}

		// Parabolic 

		[Test]
		public void Parabolic_StationaryTargetSameHeight_HitsWithinTolerance()
		{
			var origin = Vector3.zero;
			var target = new Vector3(15f, 0f, 0f);
			var velocity = Vector3.zero;
			var gravity = new Vector3(0f, -9.81f, 0f);
			float speed = 20f;

			Assert.IsTrue(BallisticSolver.TrySolveBallisticIntercept(origin, target, velocity, speed, gravity, out var v0, out var t));
			Assert.That(v0.magnitude, Is.EqualTo(speed).Within(0.05f));

			var impact = SimulateBallistic(origin, v0, gravity, t);
			Assert.That(Vector3.Distance(impact, target), Is.LessThan(0.1f));
		}

		[Test]
		public void Parabolic_StationaryTargetOnSlope_HitsWithinTolerance()
		{
			var origin = Vector3.zero;
			var target = new Vector3(12f, -3f, 0f);
			var velocity = Vector3.zero;
			var gravity = new Vector3(0f, -9.81f, 0f);
			float speed = 18f;

			Assert.IsTrue(BallisticSolver.TrySolveBallisticIntercept(origin, target, velocity, speed, gravity, out var v0, out var t));
			Assert.That(v0.magnitude, Is.EqualTo(speed).Within(0.05f));

			var impact = SimulateBallistic(origin, v0, gravity, t);
			Assert.That(Vector3.Distance(impact, target), Is.LessThan(0.1f));
		}

		[Test]
		public void Parabolic_MovingTarget_HitsPredictedPosition()
		{
			var origin = Vector3.zero;
			var target = new Vector3(10f, 0f, 0f);
			var velocity = new Vector3(0f, 0f, 4f);
			var gravity = new Vector3(0f, -9.81f, 0f);
			float speed = 20f;

			Assert.IsTrue(BallisticSolver.TrySolveBallisticIntercept(origin, target, velocity, speed, gravity, out var v0, out var t));
			Assert.That(v0.magnitude, Is.EqualTo(speed).Within(0.05f));

			var predicted = target + velocity * t;
			var impact = SimulateBallistic(origin, v0, gravity, t);
			Assert.That(Vector3.Distance(impact, predicted), Is.LessThan(0.1f));
		}

		[Test]
		public void Parabolic_TooFastTarget_NoSolution()
		{
			var origin = Vector3.zero;
			var target = new Vector3(5f, 0f, 0f);
			var velocity = new Vector3(40f, 0f, 0f);
			var gravity = new Vector3(0f, -9.81f, 0f);
			float speed = 8f;

			Assert.IsFalse(BallisticSolver.TrySolveBallisticIntercept(origin, target, velocity, speed, gravity, out _, out _));
		}

		[Test]
		public void Parabolic_LowSpeedTooFar_NoSolution()
		{
			var origin = Vector3.zero;
			var target = new Vector3(200f, 0f, 0f);
			var velocity = Vector3.zero;
			var gravity = new Vector3(0f, -9.81f, 0f);
			float speed = 5f;

			Assert.IsFalse(BallisticSolver.TrySolveBallisticIntercept(origin, target, velocity, speed, gravity, out _, out _));
		}

		[Test]
		public void Parabolic_NoGravity_DegradesToLinear()
		{
			var origin = Vector3.zero;
			var target = new Vector3(10f, 0f, 0f);
			var velocity = new Vector3(0f, 0f, 3f);
			float speed = 5f;

			Assert.IsTrue(BallisticSolver.TrySolveBallisticIntercept(origin, target, velocity, speed, Vector3.zero, out var v0, out var t));
			Assert.That(v0.magnitude, Is.EqualTo(speed).Within(0.05f));

			var impact = origin + v0 * t;
			var predicted = target + velocity * t;
			Assert.That(Vector3.Distance(impact, predicted), Is.LessThan(PositionTolerance));
		}

		// Helpers

		private static Vector3 SimulateBallistic(Vector3 origin, Vector3 v0, Vector3 gravity, float duration)
		{
			return origin + v0 * duration + 0.5f * gravity * (duration * duration);
		}
	}
}
