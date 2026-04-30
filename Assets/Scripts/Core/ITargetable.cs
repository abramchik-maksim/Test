using UnityEngine;

namespace CarXTest.Core
{
	/// <summary>
	/// Contract for any entity that towers can lock onto and shoot at
	/// </summary>
	public interface ITargetable
	{
		Vector3 Position { get; }

		Vector3 Velocity { get; }

		bool IsAlive { get; }
	}
}
