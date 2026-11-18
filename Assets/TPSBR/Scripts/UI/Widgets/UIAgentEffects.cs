using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TPSBR.UI
{
	public class UIAgentEffects : UIWidget
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private CanvasGroup _hitGroup;
		[SerializeField]
		private CanvasGroup _criticalHitGroup;
		[SerializeField]
		private UIBehaviour _deathGroup;
		[SerializeField]
		private float _criticalHitDamageThreshold = 20f;
		[SerializeField]
		private UIBehaviour _lowHealthGroup;
		[SerializeField]
		private float _lowHealthTreshold = 25f;
		[SerializeField]
		private TextMeshProUGUI _heal;
		[SerializeField]
		private TextMeshProUGUI _shield;
		[SerializeField]
		private CanvasGroup _eyesFlashOverlay;

		[Header("Animation")]
		[SerializeField]
		private float _hitFadeInDuratio = 0.1f;
		[SerializeField]
		private float _hitFadeOutDuration = 0.7f;

		[Header("Audio")]
		[SerializeField]
		private AudioSetup _hitSound;
		[SerializeField]
		private AudioSetup _criticalHitSound;
		[SerializeField]
		private AudioSetup _deathSound;

		[Header("Tactical Low-Health Atmosphere")]
		[SerializeField]
		private Image _lowHealthVignetteImage;
		[SerializeField]
		private CanvasGroup _lowHealthCanvasGroup;
		[SerializeField]
		private AudioSource _heartbeatAudioSource;
		[SerializeField]
		private AudioClip _heartbeatClip;
		[SerializeField]
		private AudioClip _gaspClip;
		[SerializeField]
		private Color _bloodColorNormal = new Color(0.78f, 0.05f, 0.05f, 1f);
		[SerializeField]
		private Color _bloodColorCritical = new Color(0.95f, 0.02f, 0.02f, 1f);

		private UIHitDirection _hitDirection;
		private bool _wasInCriticalState;
		private float _currentHeartbeatVolume;
		private UIFader _existingFader;

		// PUBLIC METHODS

		public void OnHitTaken(HitData hit)
		{
			if (hit.Amount <= 0)
				return;

			if (hit.Action == EHitAction.Damage)
			{
				if (hit.IsCritical == true || hit.Amount > _criticalHitDamageThreshold)
				{
					ShowHit(_criticalHitGroup, 1f);
					PlaySound(_criticalHitSound, EForceBehaviour.ForceAny);
				}
				else
				{
					float alpha = Mathf.Lerp(0, 1f, hit.Amount / _criticalHitDamageThreshold);
					ShowHit(_hitGroup, alpha);
					PlaySound(_hitSound, EForceBehaviour.ForceAny);
				}

				_hitDirection.ShowHit(hit);

				if (hit.IsFatal == true)
				{
					_deathGroup.SetActive(true);
					PlaySound(_deathSound, EForceBehaviour.ForceAny);
				}
			}
			else if (hit.Action == EHitAction.Heal)
			{
				_heal.SetActive(false);
				_heal.SetActive(true);

				_heal.text = $"+{(int)hit.Amount} HP";
			}
			else if (hit.Action == EHitAction.Shield)
			{
				_shield.SetActive(false);
				_shield.SetActive(true);

				_shield.text = $"+{(int)hit.Amount} Shield";
			}
		}

		public void UpdateEffects(Agent agent)
		{
			_deathGroup.SetActive(agent.Health.IsAlive == false);
			_hitDirection.UpdateDirection(agent);

			UpdateLowHealthAtmosphere(agent);
			_eyesFlashOverlay.alpha = agent.Senses.EyesFlashValue;
		}

		// MONOBEHAVIOUR

		protected override void OnInitialize()
		{
			base.OnInitialize();

			_hitDirection = GetComponentInChildren<UIHitDirection>(true);

			InitializeLowHealthComponents();
		}

		protected override void OnVisible()
		{
			base.OnVisible();

			_hitGroup.alpha = 0f;
			_criticalHitGroup.alpha = 0f;
			_eyesFlashOverlay.alpha = 0f;

			_deathGroup.SetActive(false);
			_heal.SetActive(false);
			_shield.SetActive(false);

			if (_heartbeatAudioSource != null && _heartbeatAudioSource.isPlaying)
			{
				_heartbeatAudioSource.Stop();
			}
			_currentHeartbeatVolume = 0f;
			_wasInCriticalState = false;
		}

		// PRIVATE METHODS

		private void InitializeLowHealthComponents()
		{
			if (_lowHealthGroup != null)
			{
				if (_lowHealthVignetteImage == null)
				{
					_lowHealthVignetteImage = _lowHealthGroup.GetComponent<Image>();
				}

				if (_lowHealthCanvasGroup == null)
				{
					_lowHealthCanvasGroup = _lowHealthGroup.GetComponent<CanvasGroup>();
				}

				if (_heartbeatAudioSource == null)
				{
					_heartbeatAudioSource = _lowHealthGroup.GetComponentInChildren<AudioSource>();
				}

				if (_existingFader == null)
				{
					_existingFader = _lowHealthGroup.GetComponent<UIFader>();
					if (_existingFader != null)
					{
						// Disable old generic fader so our synchronized dynamic blood pulse takes full control
						_existingFader.enabled = false;
					}
				}

				if (_lowHealthVignetteImage != null)
				{
					_lowHealthVignetteImage.color = _bloodColorNormal;
				}
			}
		}

		private void UpdateLowHealthAtmosphere(Agent agent)
		{
			bool isAlive = agent != null && agent.Health != null && agent.Health.IsAlive;
			float currentHealth = isAlive ? agent.Health.CurrentHealth : 0f;
			bool isInCriticalState = isAlive && currentHealth <= _lowHealthTreshold && currentHealth > 0f;

			if (isInCriticalState)
			{
				float severity = Mathf.Clamp01((_lowHealthTreshold - currentHealth) / _lowHealthTreshold);

				// Ensure low health group is active first
				if (_lowHealthGroup != null && _lowHealthGroup.gameObject.activeSelf == false)
				{
					_lowHealthGroup.SetActive(true);
				}

				// One-shot gasp / visceral intake on first entering critical state
				if (_wasInCriticalState == false)
				{
					_wasInCriticalState = true;
					if (_gaspClip != null && _heartbeatAudioSource != null && _heartbeatAudioSource.isActiveAndEnabled)
					{
						_heartbeatAudioSource.PlayOneShot(_gaspClip, 0.95f);
					}
				}

				// Synchronized cardiac pulse wave
				// Frequency escalates from 4.8 rad/s (~46 BPM) to 8.2 rad/s (~78 BPM)
				float pulseFreq = Mathf.Lerp(4.8f, 8.2f, severity);
				float rawWave = Mathf.Sin(Time.time * pulseFreq);
				// Shaped heartbeat curve: sharp attack, gentle decay
				float pulse = Mathf.Pow(Mathf.Clamp01(rawWave), 1.5f);

				// Blood Vignette Alpha & Tint
				float minAlpha = Mathf.Lerp(0.18f, 0.38f, severity);
				float maxAlpha = Mathf.Lerp(0.55f, 0.88f, severity);
				float targetAlpha = Mathf.Lerp(minAlpha, maxAlpha, pulse);

				if (_lowHealthCanvasGroup != null)
				{
					_lowHealthCanvasGroup.alpha = targetAlpha;
				}
				else if (_lowHealthVignetteImage != null)
				{
					Color c = Color.Lerp(_bloodColorNormal, _bloodColorCritical, severity);
					c.a = targetAlpha;
					_lowHealthVignetteImage.color = c;
				}

				// Looping Heartbeat Audio
				if (_heartbeatAudioSource != null && _heartbeatClip != null)
				{
					if (_heartbeatAudioSource.isPlaying == false)
					{
						_heartbeatAudioSource.clip = _heartbeatClip;
						_heartbeatAudioSource.loop = true;
						_heartbeatAudioSource.Play();
					}

					float targetVol = Mathf.Lerp(0.45f, 1.0f, severity);
					_currentHeartbeatVolume = Mathf.MoveTowards(_currentHeartbeatVolume, targetVol, Time.deltaTime * 3.0f);
					_heartbeatAudioSource.volume = _currentHeartbeatVolume;
					_heartbeatAudioSource.pitch = Mathf.Lerp(0.96f, 1.25f, severity);
				}
			}
			else
			{
				_wasInCriticalState = false;

				if (_currentHeartbeatVolume > 0f)
				{
					_currentHeartbeatVolume = Mathf.MoveTowards(_currentHeartbeatVolume, 0f, Time.deltaTime * 3.5f);
					if (_heartbeatAudioSource != null)
					{
						_heartbeatAudioSource.volume = _currentHeartbeatVolume;
						if (_currentHeartbeatVolume <= 0.001f && _heartbeatAudioSource.isPlaying)
						{
							_heartbeatAudioSource.Stop();
						}
					}
				}

				if (_lowHealthCanvasGroup != null && _lowHealthCanvasGroup.alpha > 0f)
				{
					_lowHealthCanvasGroup.alpha = Mathf.MoveTowards(_lowHealthCanvasGroup.alpha, 0f, Time.deltaTime * 3.5f);
					if (_lowHealthCanvasGroup.alpha <= 0.001f && _lowHealthGroup != null && _lowHealthGroup.gameObject.activeSelf)
					{
						_lowHealthGroup.SetActive(false);
					}
				}
				else if (_lowHealthGroup != null && _lowHealthGroup.gameObject.activeSelf && _currentHeartbeatVolume <= 0.001f)
				{
					_lowHealthGroup.SetActive(false);
				}
			}
		}

		private void ShowHit(CanvasGroup group, float targetAlpha)
		{
			DOTween.Kill(group);

			group.DOFade(targetAlpha, _hitFadeInDuratio);
			group.DOFade(0f, _hitFadeOutDuration).SetDelay(_hitFadeInDuratio);
		}
	}
}