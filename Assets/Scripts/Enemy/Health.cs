using System;
using CarXTest.Core;
using UnityEngine;

namespace CarXTest.Enemy
{
	/// <summary>
	/// HP component. Triggers OnDied once when HP reaches zero.
	/// ResetHealth is called by the pool when a monster is reused.
	/// </summary>
	public sealed class Health : MonoBehaviour, IDamageable
	{
		[SerializeField] private int m_maxHP = 30;

		private int m_currentHP;
		private bool m_isDead;

		public event Action OnDied;

		public bool IsAlive => !m_isDead && m_currentHP > 0;

		private void Awake()
		{
			ResetHealth();
		}

		public void ResetHealth()
		{
			m_currentHP = m_maxHP;
			m_isDead = false;
		}

		public void TakeDamage(int amount)
		{
			if (m_isDead || amount <= 0)
				return;

			m_currentHP -= amount;
			if (m_currentHP <= 0)
			{
				m_currentHP = 0;
				m_isDead = true;
				OnDied?.Invoke();
			}
		}
	}
}
