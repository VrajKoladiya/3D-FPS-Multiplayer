namespace TPSBR
{
	using UnityEngine;
	using Fusion;
	using Fusion.Addons.KCC;

	[DefaultExecutionOrder(4500)]
	public sealed class AgentAdvancedMovement : ContextBehaviour
	{
		// CONSTANTS

		private const int BIT_IS_SLIDING   = 0;
		private const int BIT_IS_MANTLING  = 1;
		private const int BIT_IS_SPRINTING = 2;

		// PUBLIC MEMBERS

		public bool IsSliding   { get => _state.IsBitSet(BIT_IS_SLIDING);   private set { byte s = _state; s.SetBit(BIT_IS_SLIDING,   value); _state = s; } }
		public bool IsMantling  { get => _state.IsBitSet(BIT_IS_MANTLING);  private set { byte s = _state; s.SetBit(BIT_IS_MANTLING,  value); _state = s; } }
		public bool IsSprinting { get => _state.IsBitSet(BIT_IS_SPRINTING); private set { byte s = _state; s.SetBit(BIT_IS_SPRINTING, value); _state = s; } }

		public float SlideCameraProgress  => _slideCameraProgress;
		public float MantleCameraProgress => _mantleCameraProgress;

		// CONFIGURATION

		[Header("Slide Settings")]
		[SerializeField]
		private float _slideBoostSpeed = 14.5f;
		[SerializeField]
		private float _slideDuration = 0.85f;
		[SerializeField]
		private float _slideMinSpeedToStart = 3.5f;
		[SerializeField]
		private float _slideCooldownTime = 0.5f;
		[SerializeField]
		private float _slideCrouchHeight = 1.1f;
		[SerializeField]
		private float _normalStandingHeight = 1.8f;
		[SerializeField]
		private float _slideJumpImpulseMultiplier = 1.15f;

		[Header("Mantle Settings")]
		[SerializeField]
		private float _mantleDuration = 0.35f;
		[SerializeField]
		private float _mantleMinHeight = 0.85f;
		[SerializeField]
		private float _mantleMaxHeight = 2.25f;
		[SerializeField]
		private float _mantleForwardReach = 1.1f;

		[Header("Audio")]
		[SerializeField]
		private AudioClip _slideAudioClip;
		[SerializeField]
		private AudioClip _mantleAudioClip;
		[SerializeField]
		private AudioSource _audioSource;

		// NETWORKED PROPERTIES

		[Networked, HideInInspector]
		private byte _state { get; set; }

		[Networked]
		private float _slideTimer { get; set; }

		[Networked]
		private float _slideCooldown { get; set; }

		[Networked]
		private Vector3 _slideDirection { get; set; }

		[Networked]
		private float _mantleTimer { get; set; }

		[Networked]
		private Vector3 _mantleStartPos { get; set; }

		[Networked]
		private Vector3 _mantleTargetPos { get; set; }

		// PRIVATE MEMBERS

		private Agent _agent;
		private byte  _localPrevState;
		private float _slideCameraProgress;
		private float _mantleCameraProgress;
		private LayerMask _obstacleLayerMask;

		// PUBLIC METHODS

		public void OnSpawned(Agent agent)
		{
			_agent          = agent;
			_localPrevState = default;
			_state          = default;
			_slideTimer     = 0f;
			_slideCooldown  = 0f;
			_mantleTimer    = 0f;

			_obstacleLayerMask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << LayerMask.NameToLayer("AgentKCC")) | (1 << LayerMask.NameToLayer("UI")));

			if (_audioSource == null)
			{
				_audioSource = GetComponent<AudioSource>();
				if (_audioSource == null)
				{
					_audioSource = gameObject.AddComponent<AudioSource>();
					_audioSource.spatialBlend = 1.0f;
					_audioSource.playOnAwake = false;
					_audioSource.minDistance = 2.0f;
					_audioSource.maxDistance = 25.0f;
				}
			}
		}

		public void OnDespawned()
		{
			ResetMovementState();
		}

		public void OnFixedUpdate()
		{
			if (_agent == null || _agent.Health == null || _agent.Health.IsAlive == false)
			{
				if (IsSliding == true || IsMantling == true)
				{
					ResetMovementState();
				}
				return;
			}

			KCC kcc = _agent.Character.CharacterController;
			if (kcc == null)
				return;

			GameplayInput input = _agent.AgentInput.FixedInput;
			float dt = Runner.DeltaTime;

			if (_slideCooldown > 0f)
			{
				_slideCooldown -= dt;
			}

			// 1. Process Sprint
			bool canSprint = input.MoveDirection.y > 0.2f && kcc.FixedData.IsGrounded == true && IsSliding == false && IsMantling == false;
			IsSprinting = canSprint && input.Sprint == true;

			// 2. Process Mantle
			if (IsMantling == true)
			{
				UpdateMantle(kcc, dt);
				return;
			}
			else if (input.Jump == true && _agent.Jetpack.IsActive == false && IsSliding == false)
			{
				if (CheckAndTriggerMantle(kcc) == true)
				{
					return;
				}
			}

			// 3. Process Combat Slide
			if (IsSliding == true)
			{
				UpdateSlide(kcc, input, dt);
			}
			else
			{
				if (input.Slide == true && _slideCooldown <= 0f && kcc.FixedData.IsGrounded == true && _agent.Jetpack.IsActive == false)
				{
					bool movingForward = input.MoveDirection.y > 0.25f || kcc.FixedData.RealSpeed >= _slideMinSpeedToStart;
					if (movingForward == true)
					{
						StartSlide(kcc);
					}
				}
			}
		}

		public override void Render()
		{
			UpdateLocalAudioAndCamera();
		}

		public float GetMantleCameraVerticalOffset()
		{
			// Visceral vault bob: dips slightly down (-0.12m) as arms engage, then rises (+0.08m) as body clears ledge
			float p = _mantleCameraProgress;
			if (p < 0.45f)
			{
				return Mathf.Lerp(0f, -0.12f, p / 0.45f);
			}
			else
			{
				return Mathf.Lerp(-0.12f, 0.08f, (p - 0.45f) / 0.55f);
			}
		}

		// PRIVATE METHODS

		private void StartSlide(KCC kcc)
		{
			IsSliding      = true;
			_slideTimer    = _slideDuration;
			_slideCooldown = _slideCooldownTime;

			// Project transform forward on ground
			Vector3 groundNormal = kcc.FixedData.GroundNormal;
			Vector3 forward = kcc.FixedData.TransformRotation * Vector3.forward;
			_slideDirection = Vector3.ProjectOnPlane(forward, groundNormal).normalized;
			if (_slideDirection.sqrMagnitude < 0.1f)
			{
				_slideDirection = forward;
			}

			// Apply initial explosive slide burst
			kcc.SetDynamicVelocity(_slideDirection * _slideBoostSpeed);
			kcc.SetHeight(_slideCrouchHeight);

			PlaySlideAudio();
		}

		private void UpdateSlide(KCC kcc, GameplayInput input, float dt)
		{
			// Check for Slide-Jump (Apex style momentum carry)
			if (_agent.AgentInput.WasActivated(EGameplayInputAction.Jump, input) == true)
			{
				StopSlide(kcc, false);
				kcc.Jump(Vector3.up * (_agent.JumpPower * _slideJumpImpulseMultiplier));
				return;
			}

			_slideTimer -= dt;

			if (_slideTimer <= 0f || kcc.FixedData.IsGrounded == false)
			{
				StopSlide(kcc, true);
				return;
			}

			// Downhill acceleration bonus or friction decay
			float progress = Mathf.Clamp01(_slideTimer / _slideDuration);
			float downhillFactor = Vector3.Dot(_slideDirection, Vector3.down);
			float speed;

			if (downhillFactor > 0.08f)
			{
				// Maintain high velocity or accelerate slightly downhill
				speed = Mathf.Lerp(_slideBoostSpeed, _slideBoostSpeed * 1.15f, downhillFactor * 2.0f);
			}
			else
			{
				// Smooth deceleration curve down to run speed
				speed = Mathf.Lerp(8.0f, _slideBoostSpeed, progress * progress);
			}

			Vector3 horizontalVel = _slideDirection * speed;
			kcc.SetDynamicVelocity(new Vector3(horizontalVel.x, kcc.FixedData.DynamicVelocity.y, horizontalVel.z));
		}

		private void StopSlide(KCC kcc, bool checkHeadroom)
		{
			if (checkHeadroom == true)
			{
				// Check if there is room to stand up
				if (Physics.Raycast(transform.position + Vector3.up * _slideCrouchHeight, Vector3.up, 0.75f, _obstacleLayerMask, QueryTriggerInteraction.Ignore) == true)
				{
					// Keep crouched if ceiling is low
					_slideTimer = 0.2f;
					return;
				}
			}

			IsSliding   = false;
			_slideTimer = 0f;
			kcc.SetHeight(_normalStandingHeight);
		}

		private bool CheckAndTriggerMantle(KCC kcc)
		{
			Vector3 basePos = transform.position;
			Vector3 forward = transform.forward;

			// Forward cast at waist/chest level to find wall
			Vector3 wallCheckOrigin = basePos + Vector3.up * 1.1f;
			if (Physics.Raycast(wallCheckOrigin, forward, out RaycastHit wallHit, _mantleForwardReach, _obstacleLayerMask, QueryTriggerInteraction.Ignore) == true)
			{
				if (wallHit.normal.y < 0.35f && Vector3.Dot(forward, -wallHit.normal) > 0.45f)
				{
					// Downward cast from above the obstacle to detect ledge top
					Vector3 topCheckOrigin = wallHit.point - wallHit.normal * 0.30f + Vector3.up * (_mantleMaxHeight + 0.3f);
					if (Physics.Raycast(topCheckOrigin, Vector3.down, out RaycastHit topHit, _mantleMaxHeight + 0.4f, _obstacleLayerMask, QueryTriggerInteraction.Ignore) == true)
					{
						if (topHit.normal.y > 0.65f)
						{
							float ledgeHeight = topHit.point.y - basePos.y;
							if (ledgeHeight >= _mantleMinHeight && ledgeHeight <= _mantleMaxHeight)
							{
								// Verify player capsule fits on top of ledge
								Vector3 targetCenter = topHit.point + Vector3.up * 0.95f;
								if (Physics.CheckSphere(targetCenter, 0.32f, _obstacleLayerMask, QueryTriggerInteraction.Ignore) == false)
								{
									// Initiate Mantle
									IsMantling       = true;
									_mantleTimer     = _mantleDuration;
									_mantleStartPos  = basePos;
									_mantleTargetPos = topHit.point + Vector3.up * 0.05f;

									kcc.SetDynamicVelocity(Vector3.zero);
									kcc.SetKinematicVelocity(Vector3.zero);

									PlayMantleAudio();
									return true;
								}
							}
						}
					}
				}
			}

			return false;
		}

		private void UpdateMantle(KCC kcc, float dt)
		{
			_mantleTimer -= dt;
			float progress = Mathf.Clamp01(1.0f - (_mantleTimer / _mantleDuration));

			// Smooth S-curve arc over the ledge lip
			float smoothT = Mathf.SmoothStep(0f, 1f, progress);
			Vector3 currentPos = Vector3.Lerp(_mantleStartPos, _mantleTargetPos, smoothT);

			// Upward arch so knees clear the ledge top
			currentPos.y += Mathf.Sin(progress * Mathf.PI) * 0.22f;

			kcc.SetPosition(currentPos);
			kcc.SetDynamicVelocity(Vector3.zero);
			kcc.SetKinematicVelocity(Vector3.zero);

			if (progress >= 1.0f)
			{
				IsMantling = false;
				kcc.SetPosition(_mantleTargetPos);
				kcc.SetDynamicVelocity(transform.forward * 3.5f);
			}
		}

		private void ResetMovementState()
		{
			IsSliding    = false;
			IsMantling   = false;
			IsSprinting  = false;
			_slideTimer  = 0f;
			_mantleTimer = 0f;

			if (_agent != null && _agent.Character != null && _agent.Character.CharacterController != null)
			{
				_agent.Character.CharacterController.SetHeight(_normalStandingHeight);
			}
		}

		private void UpdateLocalAudioAndCamera()
		{
			bool slidingNow  = IsSliding;
			bool mantlingNow = IsMantling;

			bool wasSliding  = _localPrevState.IsBitSet(BIT_IS_SLIDING);
			bool wasMantling = _localPrevState.IsBitSet(BIT_IS_MANTLING);

			_localPrevState = _state;

			if (slidingNow == true && wasSliding == false)
			{
				PlaySlideAudio();
			}
			if (mantlingNow == true && wasMantling == false)
			{
				PlayMantleAudio();
			}

			// Smooth Camera interpolation
			float targetSlideCam = slidingNow ? 1.0f : 0.0f;
			_slideCameraProgress = Mathf.Lerp(_slideCameraProgress, targetSlideCam, Time.deltaTime * 14.0f);

			float targetMantleCam = mantlingNow ? Mathf.Clamp01(1.0f - (_mantleTimer / _mantleDuration)) : 0.0f;
			_mantleCameraProgress = Mathf.Lerp(_mantleCameraProgress, targetMantleCam, Time.deltaTime * 18.0f);
		}

		private void PlaySlideAudio()
		{
			if (_slideAudioClip != null && _audioSource != null)
			{
				_audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
				_audioSource.PlayOneShot(_slideAudioClip, 0.9f);
			}
		}

		private void PlayMantleAudio()
		{
			if (_mantleAudioClip != null && _audioSource != null)
			{
				_audioSource.pitch = UnityEngine.Random.Range(0.98f, 1.06f);
				_audioSource.PlayOneShot(_mantleAudioClip, 1.0f);
			}
		}
	}
}
