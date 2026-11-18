namespace TPSBR
{
	using UnityEngine;
	using Fusion;

	[DefaultExecutionOrder(4800)]
	public sealed class WeaponInspectController : ContextBehaviour
	{
		// PUBLIC MEMBERS

		public bool  IsInspecting         => _isInspecting;
		public float InspectCameraRoll    => _cameraRoll;

		// CONFIGURATION

		[Header("Inspect Settings")]
		[SerializeField]
		private float _inspectDuration = 2.2f;
		[SerializeField]
		private AudioClip _inspectAudioClip;
		[SerializeField]
		private AudioSource _audioSource;

		// PRIVATE MEMBERS

		private Agent     _agent;
		private Weapons   _weapons;
		private bool      _isInspecting;
		private float     _inspectTimer;
		private float     _cameraRoll;
		private Vector3   _currentLocalPos;
		private Vector3   _currentLocalEuler;

		// PUBLIC METHODS

		public void OnSpawned(Agent agent)
		{
			_agent        = agent;
			_weapons      = agent.Weapons;
			_isInspecting = false;
			_inspectTimer = 0f;
			_cameraRoll   = 0f;
			_currentLocalPos = Vector3.zero;
			_currentLocalEuler = Vector3.zero;

			if (_audioSource == null)
			{
				_audioSource = GetComponent<AudioSource>();
				if (_audioSource == null)
				{
					_audioSource = gameObject.AddComponent<AudioSource>();
					_audioSource.spatialBlend = 1.0f;
					_audioSource.playOnAwake = false;
					_audioSource.minDistance = 1.0f;
					_audioSource.maxDistance = 15.0f;
				}
			}

			if (_inspectAudioClip == null)
			{
				_inspectAudioClip = Resources.Load<AudioClip>("Combat/WeaponInspect");
			}
		}

		public void OnDespawned()
		{
			CancelInspect(true);
		}

		public void OnFixedUpdate()
		{
			if (_agent == null || _agent.Health == null || _agent.Health.IsAlive == false)
			{
				CancelInspect(true);
				return;
			}

			GameplayInput input = _agent.AgentInput.FixedInput;

			// Check cancellation triggers (Firing, Aiming, Reloading, Sprinting, Mantling)
			if (_isInspecting == true)
			{
				bool cancel = input.Attack == true ||
				              input.Aim == true ||
				              input.Reload == true ||
				              input.Sprint == true ||
				              input.Slide == true ||
				              (_agent.AdvancedMovement != null && _agent.AdvancedMovement.IsMantling == true) ||
				              (_weapons.CurrentWeapon != null && _weapons.CurrentWeapon.IsBusy() == true) ||
				              _weapons.IsSwitchingWeapon() == true;

				if (cancel == true)
				{
					CancelInspect(false);
					return;
				}
			}

			// Check inspect trigger
			if (input.Inspect == true && _isInspecting == false)
			{
				TryStartInspect();
			}
		}

		public override void Render()
		{
			UpdateInspectAnimation();
		}

		public void TryStartInspect()
		{
			if (_weapons == null || _weapons.CurrentWeapon == null)
				return;

			if (_weapons.CurrentWeapon.IsBusy() == true || _weapons.IsSwitchingWeapon() == true)
				return;

			if (_agent.Character.CharacterController.FixedData.Aim == true)
				return;

			if (_agent.AdvancedMovement != null && (_agent.AdvancedMovement.IsSliding == true || _agent.AdvancedMovement.IsMantling == true))
				return;

			_isInspecting = true;
			_inspectTimer = 0f;

			if (_inspectAudioClip != null && _audioSource != null)
			{
				_audioSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
				_audioSource.PlayOneShot(_inspectAudioClip, 0.85f);
			}
		}

		public void CancelInspect(bool immediate)
		{
			_isInspecting = false;
			_inspectTimer = 0f;

			if (immediate == true)
			{
				_currentLocalPos = Vector3.zero;
				_currentLocalEuler = Vector3.zero;
				_cameraRoll = 0f;

				if (_weapons != null && _weapons.CurrentWeapon != null)
				{
					_weapons.CurrentWeapon.transform.localPosition = Vector3.zero;
					_weapons.CurrentWeapon.transform.localRotation = Quaternion.identity;
				}
			}
		}

		// PRIVATE METHODS

		private void UpdateInspectAnimation()
		{
			Weapon currentWeapon = _weapons != null ? _weapons.CurrentWeapon : null;
			if (currentWeapon == null)
			{
				_cameraRoll = 0f;
				return;
			}

			Vector3 targetPos = Vector3.zero;
			Vector3 targetEuler = Vector3.zero;
			float targetCameraRoll = 0f;

			if (_isInspecting == true)
			{
				_inspectTimer += Time.deltaTime;
				float t = Mathf.Clamp01(_inspectTimer / _inspectDuration);

				if (t >= 1.0f)
				{
					_isInspecting = false;
				}
				else
				{
					// Procedural Weapon Flourish Curves:
					// Phase 1 (0.0 to 0.38): Rotate inward to examine left receiver & bolt
					// Phase 2 (0.38 to 0.72): Rotate outward to examine ejection port & magazine
					// Phase 3 (0.72 to 1.0): Return smoothly to ready position

					float phaseProgress;
					if (t < 0.38f)
					{
						phaseProgress = Mathf.SmoothStep(0f, 1f, t / 0.38f);
						targetEuler = Vector3.Lerp(Vector3.zero, new Vector3(14f, -12f, 28f), phaseProgress);
						targetPos   = Vector3.Lerp(Vector3.zero, new Vector3(-0.015f, 0.035f, -0.02f), phaseProgress);
						targetCameraRoll = Mathf.Lerp(0f, -1.5f, phaseProgress);
					}
					else if (t < 0.72f)
					{
						phaseProgress = Mathf.SmoothStep(0f, 1f, (t - 0.38f) / 0.34f);
						targetEuler = Vector3.Lerp(new Vector3(14f, -12f, 28f), new Vector3(-8f, 18f, -22f), phaseProgress);
						targetPos   = Vector3.Lerp(new Vector3(-0.015f, 0.035f, -0.02f), new Vector3(0.02f, 0.04f, -0.03f), phaseProgress);
						targetCameraRoll = Mathf.Lerp(-1.5f, 1.8f, phaseProgress);
					}
					else
					{
						phaseProgress = Mathf.SmoothStep(0f, 1f, (t - 0.72f) / 0.28f);
						targetEuler = Vector3.Lerp(new Vector3(-8f, 18f, -22f), Vector3.zero, phaseProgress);
						targetPos   = Vector3.Lerp(new Vector3(0.02f, 0.04f, -0.03f), Vector3.zero, phaseProgress);
						targetCameraRoll = Mathf.Lerp(1.8f, 0f, phaseProgress);
					}
				}
			}

			float blendSpeed = _isInspecting ? 14f : 18f;
			_currentLocalPos   = Vector3.Lerp(_currentLocalPos, targetPos, Time.deltaTime * blendSpeed);
			_currentLocalEuler = Vector3.Lerp(_currentLocalEuler, targetEuler, Time.deltaTime * blendSpeed);
			_cameraRoll        = Mathf.Lerp(_cameraRoll, targetCameraRoll, Time.deltaTime * blendSpeed);

			currentWeapon.transform.localPosition = _currentLocalPos;
			currentWeapon.transform.localRotation = Quaternion.Euler(_currentLocalEuler);
		}
	}
}
