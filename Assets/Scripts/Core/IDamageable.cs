namespace CarXTest.Core
{
	/// <summary>
	/// Contract for any object that can receive damage.
	/// </summary>
	public interface IDamageable
	{
		bool IsAlive { get; }

		void TakeDamage(int amount);
	}
}
