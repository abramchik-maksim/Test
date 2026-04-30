using UnityEngine;

namespace CarXTest.Core
{
	/// <summary>
	/// Strategy for picking which target a tower should focus.
	/// </summary>
	public interface ITargetSelector
	{
		/// <summary>
		/// Returns target within <paramref name="range"/> of <paramref name="origin"/>,
		/// or null if no live targetable is in range.
		/// </summary>
		ITargetable FindTarget(Vector3 origin, float range);
	}
}
