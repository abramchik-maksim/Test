using System.Collections.Generic;
using UnityEngine;

namespace CarXTest.Core
{
	/// <summary>
	/// Central registry of all live targets currently present on the map.
	/// </summary>
	public static class TargetRegistry
	{
		private static readonly HashSet<ITargetable> s_targets = new HashSet<ITargetable>();

		public static IReadOnlyCollection<ITargetable> All => s_targets;

		public static void Register(ITargetable target)
		{
			if (target == null) return;
			s_targets.Add(target);
		}

		public static void Unregister(ITargetable target)
		{
			if (target == null) return;
			s_targets.Remove(target);
		}

		// Static state survives between Play sessions when Domain Reload is off.
		// Without this hook old (fake-null) entries pile up on every play-stop cycle.
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetOnPlayModeStart()
		{
			s_targets.Clear();
		}
	}
}
