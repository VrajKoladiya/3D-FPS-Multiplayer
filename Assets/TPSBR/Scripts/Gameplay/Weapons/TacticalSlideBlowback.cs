using UnityEngine;

namespace TPSBR
{
	/// <summary>
	/// Provides hyper-realistic procedural slide blowback, Browning tilting barrel lockup,
	/// and empty-magazine slide-lock mechanics for tactical handguns.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class TacticalSlideBlowback : MonoBehaviour
	{
		// PUBLIC MEMBERS

		[Header("References")]
		[SerializeField]
		private FirearmWeapon _firearm;
		[SerializeField]
		private Transform     _slideTransform;
		[SerializeField]
		private Transform     _barrelTransform;
		[SerializeField]
		private Transform     _triggerTransform;
		[SerializeField]
		private Transform     _hammerTransform;

		[Header("Blowback Motion")]
		[Tooltip("Travel distance along local Z axis (meters)")]
		[SerializeField]
		private float         _travelDistance = 0.038f;
		[Tooltip("Duration of the rearward kick in seconds")]
		[SerializeField]
		private float         _kickDuration = 0.032f;
		[Tooltip("Duration of the forward return in seconds")]
		[SerializeField]
		private float         _returnDuration = 0.068f;

		[Header("Tilting Barrel (Browning Action)")]
		[Tooltip("Degrees the barrel tilts upward when slide is out of battery")]
		[SerializeField]
		private float         _barrelTiltDegrees = 3.5f;

		[Header("Trigger Pull")]
		[Tooltip("Degrees the trigger blade rotates on pull")]
		[SerializeField]
		private float         _triggerPullDegrees = 14f;

		[Header("Hammer Action")]
		[Tooltip("Degrees the hammer rotates rearward when cocked (Browning Hi-Power)")]
		[SerializeField]
		private float         _hammerCockDegrees = 32f;

		// PRIVATE MEMBERS

		private Vector3    _slideOrigin;
		private Quaternion _barrelOrigin;
		private Quaternion _triggerOrigin;
		private Quaternion _hammerOrigin;

		private float      _cycleTimer = -1f;
		private int        _lastAmmo = -1;
		private float      _lastCooldown = 0f;
		private bool       _initialized = false;

		// MONOBEHAVIOUR

		private void Awake()
		{
			Initialize();
		}

		private void OnEnable()
		{
			Initialize();
		}

		private void LateUpdate()
		{
			if (!Application.isPlaying) return;

			if (_initialized == false)
			{
				Initialize();
				if (_initialized == false) return;
			}

			if (_firearm == null)
			{
				_firearm = GetComponentInParent<FirearmWeapon>();
				if (_firearm == null) return;
			}

			if (_firearm.Object == null || _firearm.Object.IsValid == false) return;

			// Detect shot fired via ammo drop or cooldown start
			int currentAmmo = _firearm.MagazineAmmo;
			float currentCooldown = _firearm.Cooldown;

			bool shotFired = false;
			if (_lastAmmo >= 0 && currentAmmo < _lastAmmo)
			{
				shotFired = true;
			}
			else if (currentCooldown > 0.01f && _lastCooldown <= 0.005f)
			{
				shotFired = true;
			}

			_lastAmmo = currentAmmo;
			_lastCooldown = currentCooldown;

			if (shotFired == true)
			{
				_cycleTimer = 0f;
			}

			// Empty slide lock logic: when out of ammo, lock slide open
			bool emptyLock = false;
			if (currentAmmo == 0)
			{
				if (_firearm.IsReloading == false)
				{
					emptyLock = true;
				}
				else
				{
					// During empty reload: hold slide open until fresh mag is inserted
					float reloadProgress = Mathf.Clamp01(1f - (_firearm.Cooldown / Mathf.Max(0.1f, _firearm.ReloadTime)));
					if (reloadProgress < 0.78f)
					{
						emptyLock = true;
					}
				}
			}

			float slideOffset = 0f;
			float tiltFactor = 0f;
			float triggerFactor = 0f;

			if (emptyLock == true)
			{
				slideOffset = _travelDistance;
				tiltFactor = 1f;
			}
			else if (_cycleTimer >= 0f)
			{
				_cycleTimer += Time.deltaTime;
				float totalTime = _kickDuration + _returnDuration;

				if (_cycleTimer <= _kickDuration)
				{
					// Rearward kick (fast ease-out)
					float t = Mathf.Clamp01(_cycleTimer / _kickDuration);
					float curve = Mathf.Sin(t * Mathf.PI * 0.5f);
					slideOffset = Mathf.Lerp(0f, _travelDistance, curve);
					tiltFactor = curve;
					triggerFactor = 1f - t;
				}
				else if (_cycleTimer <= totalTime)
				{
					// Forward spring return (sharp snap)
					float t = Mathf.Clamp01((_cycleTimer - _kickDuration) / _returnDuration);
					float curve = 1f - Mathf.Pow(t, 2f);
					slideOffset = Mathf.Lerp(_travelDistance, 0f, 1f - curve);
					tiltFactor = curve;
					triggerFactor = 0f;
				}
				else
				{
					_cycleTimer = -1f;
					slideOffset = 0f;
					tiltFactor = 0f;
					triggerFactor = 0f;
				}
			}

			// Apply procedural transforms
			if (_slideTransform != null)
			{
				// Slide recoils backward along -Z
				_slideTransform.localPosition = _slideOrigin - new Vector3(0f, 0f, slideOffset);
			}

			if (_barrelTransform != null)
			{
				// Barrel pivots slightly up around local X axis
				Quaternion tiltRot = Quaternion.Euler(-_barrelTiltDegrees * tiltFactor, 0f, 0f);
				_barrelTransform.localRotation = _barrelOrigin * tiltRot;
			}

			if (_triggerTransform != null)
			{
				Quaternion pullRot = Quaternion.Euler(_triggerPullDegrees * triggerFactor, 0f, 0f);
				_triggerTransform.localRotation = _triggerOrigin * pullRot;
			}

			if (_hammerTransform != null)
			{
				// Hammer is cocked when weapon is ready to fire or during cycle/lock
				float hammerFactor = (emptyLock == true || _cycleTimer >= 0f || currentAmmo > 0) ? 1f : 0f;
				Quaternion hammerRot = Quaternion.Euler(_hammerCockDegrees * hammerFactor, 0f, 0f);
				_hammerTransform.localRotation = _hammerOrigin * hammerRot;
			}
		}

		// PRIVATE METHODS

		private void Initialize()
		{
			if (_initialized == true) return;

			if (_slideTransform != null)
			{
				_slideOrigin = _slideTransform.localPosition;
			}
			if (_barrelTransform != null)
			{
				_barrelOrigin = _barrelTransform.localRotation;
			}
			if (_triggerTransform != null)
			{
				_triggerOrigin = _triggerTransform.localRotation;
			}
			if (_hammerTransform != null)
			{
				_hammerOrigin = _hammerTransform.localRotation;
			}

			if (_firearm == null)
			{
				_firearm = GetComponentInParent<FirearmWeapon>();
			}

			if (_firearm != null && _slideTransform != null)
			{
				if (Application.isPlaying && _firearm.Object != null && _firearm.Object.IsValid)
				{
					_lastAmmo = _firearm.MagazineAmmo;
				}
				else
				{
					_lastAmmo = _firearm.MaxMagazineAmmo;
				}
				_initialized = true;
			}
		}

		public void SetTargets(FirearmWeapon firearm, Transform slide, Transform barrel, Transform trigger, Transform hammer = null)
		{
			_firearm = firearm;
			_slideTransform = slide;
			_barrelTransform = barrel;
			_triggerTransform = trigger;
			_hammerTransform = hammer;
			_initialized = false;
			Initialize();
		}
	}
}
