using UnityEngine;

namespace CarXTest.Core
{
	/// <summary>
	/// Default targeting policy - pick closest live target inside the towers range.
	/// </summary>
	public sealed class ClosestTargetSelector : ITargetSelector
	{
		public ITargetable FindTarget(Vector3 origin, float range)
		{
			float bestSqr = range * range;
			ITargetable best = null;

			foreach (var candidate in TargetRegistry.All)
			{
				if (candidate == null || !candidate.IsAlive)
					continue;

				var sqr = (candidate.Position - origin).sqrMagnitude;
				if (sqr <= bestSqr)
				{
					bestSqr = sqr;
					best = candidate;
				}
			}

			return best;
		}
	}
}
