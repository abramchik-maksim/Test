using System.Collections.Generic;
using CarXTest.Towers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarXTest.UI
{
	/// <summary>
	/// Runtime debug overlay for tweaking CannonTowers without going to the inspector:
	/// fire mode toggle, turret rotation speed slider, projectile speed slider.
	/// </summary>
	public sealed class DemoUI : MonoBehaviour
	{
		[Header("Targets")]
		[Tooltip("Cannons controlled by this UI. Leave empty to auto-find all CannonTowers in scene.")]
		[SerializeField] private List<CannonTower> m_cannonTowers = new List<CannonTower>();

		[Header("UI references")]
		[SerializeField] private Toggle m_fireModeToggle;
		[SerializeField] private TMP_Text m_fireModeLabel;
		[SerializeField] private Slider m_rotationSpeedSlider;
		[SerializeField] private TMP_Text m_rotationSpeedValue;
		[SerializeField] private Slider m_projectileSpeedSlider;
		[SerializeField] private TMP_Text m_projectileSpeedValue;

		[Header("Slider ranges")]
		[SerializeField] private float m_rotationSpeedMin = 30f;
		[SerializeField] private float m_rotationSpeedMax = 720f;
		[SerializeField] private float m_projectileSpeedMin = 10f;
		[SerializeField] private float m_projectileSpeedMax = 60f;

		private void Start()
		{
			if (m_cannonTowers == null || m_cannonTowers.Count == 0)
			{
				m_cannonTowers = new List<CannonTower>(FindObjectsByType<CannonTower>(FindObjectsSortMode.None));
			}

			SyncUIToFirstCannon();
			HookEvents();
		}

		private void OnDestroy()
		{
			UnhookEvents();
		}

		private void SyncUIToFirstCannon()
		{
			var primary = GetPrimaryCannon();
			if (primary == null)
				return;

			if (m_fireModeToggle != null)
				m_fireModeToggle.isOn = primary.CurrentFireMode == CannonTower.FireMode.Parabolic;

			if (m_rotationSpeedSlider != null)
			{
				m_rotationSpeedSlider.minValue = m_rotationSpeedMin;
				m_rotationSpeedSlider.maxValue = m_rotationSpeedMax;
				m_rotationSpeedSlider.value = primary.Aimer != null ? primary.Aimer.RotationSpeed : 240f;
			}

			if (m_projectileSpeedSlider != null)
			{
				m_projectileSpeedSlider.minValue = m_projectileSpeedMin;
				m_projectileSpeedSlider.maxValue = m_projectileSpeedMax;
				float clampedSpeed = Mathf.Clamp(primary.ProjectileSpeed, m_projectileSpeedMin, m_projectileSpeedMax);
				m_projectileSpeedSlider.value = clampedSpeed;

				// Keep runtime values in the same range as the UI slider.
				if (!Mathf.Approximately(clampedSpeed, primary.ProjectileSpeed))
					OnProjectileSpeedChanged(clampedSpeed);
			}

			RefreshLabels();
		}

		private void HookEvents()
		{
			if (m_fireModeToggle != null)
				m_fireModeToggle.onValueChanged.AddListener(OnFireModeChanged);
			if (m_rotationSpeedSlider != null)
				m_rotationSpeedSlider.onValueChanged.AddListener(OnRotationSpeedChanged);
			if (m_projectileSpeedSlider != null)
				m_projectileSpeedSlider.onValueChanged.AddListener(OnProjectileSpeedChanged);
		}

		private void UnhookEvents()
		{
			if (m_fireModeToggle != null)
				m_fireModeToggle.onValueChanged.RemoveListener(OnFireModeChanged);
			if (m_rotationSpeedSlider != null)
				m_rotationSpeedSlider.onValueChanged.RemoveListener(OnRotationSpeedChanged);
			if (m_projectileSpeedSlider != null)
				m_projectileSpeedSlider.onValueChanged.RemoveListener(OnProjectileSpeedChanged);
		}

		private void OnFireModeChanged(bool parabolic)
		{
			var mode = parabolic ? CannonTower.FireMode.Parabolic : CannonTower.FireMode.Linear;
			foreach (var cannon in m_cannonTowers)
			{
				if (cannon == null) continue;
				cannon.CurrentFireMode = mode;
			}
			RefreshLabels();
		}

		private void OnRotationSpeedChanged(float value)
		{
			foreach (var cannon in m_cannonTowers)
			{
				if (cannon == null || cannon.Aimer == null) continue;
				cannon.Aimer.RotationSpeed = value;
			}
			RefreshLabels();
		}

		private void OnProjectileSpeedChanged(float value)
		{
			foreach (var cannon in m_cannonTowers)
			{
				if (cannon == null) continue;
				cannon.ProjectileSpeed = value;
			}
			RefreshLabels();
		}

		private void RefreshLabels()
		{
			var primary = GetPrimaryCannon();
			if (primary == null)
				return;

			if (m_fireModeLabel != null)
				m_fireModeLabel.text = $"Fire Mode: {primary.CurrentFireMode}";
			if (m_rotationSpeedValue != null && primary.Aimer != null)
				m_rotationSpeedValue.text = $"Rotation Speed: {primary.Aimer.RotationSpeed:F0} °/s";
			if (m_projectileSpeedValue != null)
				m_projectileSpeedValue.text = $"Projectile Speed: {primary.ProjectileSpeed:F1} u/s";
		}

		private CannonTower GetPrimaryCannon()
		{
			foreach (var cannon in m_cannonTowers)
			{
				if (cannon != null) return cannon;
			}
			return null;
		}
	}
}
