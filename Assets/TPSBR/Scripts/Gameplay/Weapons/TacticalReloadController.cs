using UnityEngine;

namespace TPSBR
{
	/// <summary>
	/// Provides authentic military dual-mode reload mechanics for tactical handguns:
	/// 1) Tactical Reload (Ammo > 0): Magazine drops and fresh mag inserts while slide stays in battery.
	/// 2) Empty Reload (Ammo == 0): Slide is locked back, empty mag drops, fresh mag inserted,
	///    and slide slams forward (CHHK-CLACK) chambering the top 9mm cartridge.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class TacticalReloadController : MonoBehaviour
	{
		// PUBLIC MEMBERS

		[Header("References")]
		[SerializeField]
		private FirearmWeapon          _firearm;
		[SerializeField]
		private TacticalSlideBlowback  _slideBlowback;
		[SerializeField]
		private Transform              _magazineTransform;
		[SerializeField]
		private Transform              _slideTransform;

		[Header("Reload Motion Parameters")]
		[Tooltip("Maximum distance the magazine travels down out of the grip (meters)")]
		[SerializeField]
		private float                  _magDropDistance = 0.16f;
		[Tooltip("Magazine insertion angle following Glock grip rake (degrees)")]
		[SerializeField]
		private float                  _gripRakeAngle = 18f;

		[Header("Audio Feedback")]
		[SerializeField]
		private AudioSource            _audioSource;
		[SerializeField]
		private AudioClip              _magOutClip;
		[SerializeField]
		private AudioClip              _magInClip;
		[SerializeField]
		private AudioClip              _slideRackClip;

		// PRIVATE MEMBERS

		private Vector3    _magOriginPos;
		private Quaternion _magOriginRot;
		private Vector3    _slideOriginPos;

		private bool       _wasReloading = false;
		private bool       _wasEmptyReload = false;
		private float      _reloadTimer = 0f;
		private float      _reloadDuration = 1.8f;

		private bool       _playedMagOut = false;
		private bool       _playedMagIn = false;
		private bool       _playedSlideRack = false;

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

			bool isReloading = _firearm.IsReloading;

			// Reload start edge
			if (isReloading == true && _wasReloading == false)
			{
				_reloadTimer = 0f;
				// In TPSBR, check weapon reload cooldown / time
				_reloadDuration = Mathf.Max(0.8f, _firearm.Cooldown);
				_wasEmptyReload = (_firearm.MagazineAmmo == 0);
				_playedMagOut = false;
				_playedMagIn = false;
				_playedSlideRack = false;
			}

			// Active reload animation
			if (isReloading == true)
			{
				_reloadTimer += Time.deltaTime;
				float progress = Mathf.Clamp01(_reloadTimer / _reloadDuration);

				// Step 1: Magazine drop & re-insert trajectory
				// 0.0 -> 0.35: Mag drops out
				// 0.35 -> 0.50: Hand grabs fresh mag (mag at lowest point)
				// 0.50 -> 0.75: Fresh mag slides up into magwell with crisp snap
				// 0.75 -> 1.00: Seated, hand returns to grip
				float magOffset = 0f;
				if (progress < 0.35f)
				{
					float t = progress / 0.35f;
					magOffset = Mathf.SmoothStep(0f, _magDropDistance, t);

					if (_playedMagOut == false && progress >= 0.15f)
					{
						PlayAudio(_magOutClip);
						_playedMagOut = true;
					}
				}
				else if (progress < 0.50f)
				{
					magOffset = _magDropDistance;
				}
				else if (progress < 0.75f)
				{
					float t = (progress - 0.50f) / 0.25f;
					// Snap-in ease: accelerating into magwell
					magOffset = Mathf.Lerp(_magDropDistance, 0f, Mathf.Pow(t, 2.5f));

					if (_playedMagIn == false && progress >= 0.70f)
					{
						PlayAudio(_magInClip);
						_playedMagIn = true;
					}
				}
				else
				{
					magOffset = 0f;
				}

				if (_magazineTransform != null)
				{
					// Move along grip rake vector (downward and slightly backward)
					Vector3 dropDir = Quaternion.Euler(_gripRakeAngle, 0f, 0f) * Vector3.down;
					_magazineTransform.localPosition = _magOriginPos + dropDir * magOffset;
				}

				// Step 2: Empty Slide-Lock Release
				// If reloading from empty, slide remains locked back until fresh mag is seated (~0.80),
				// then slams forward with satisfying CHHK-CLACK!
				if (_wasEmptyReload == true && _slideTransform != null)
				{
					if (progress >= 0.78f && _playedSlideRack == false)
					{
						PlayAudio(_slideRackClip);
						_playedSlideRack = true;
					}
				}
			}
			else if (_wasReloading == true)
			{
				// Reload finished: reset magazine to perfect seat
				if (_magazineTransform != null)
				{
					_magazineTransform.localPosition = _magOriginPos;
					_magazineTransform.localRotation = _magOriginRot;
				}
			}

			_wasReloading = isReloading;
		}

		// PRIVATE METHODS

		private void Initialize()
		{
			if (_initialized == true) return;

			if (_magazineTransform != null)
			{
				_magOriginPos = _magazineTransform.localPosition;
				_magOriginRot = _magazineTransform.localRotation;
			}

			if (_slideTransform != null)
			{
				_slideOriginPos = _slideTransform.localPosition;
			}

			if (_firearm == null)
			{
				_firearm = GetComponentInParent<FirearmWeapon>();
			}

			if (_slideBlowback == null)
			{
				_slideBlowback = GetComponent<TacticalSlideBlowback>();
			}

			if (_audioSource == null)
			{
				_audioSource = GetComponent<AudioSource>();
				if (_audioSource == null)
				{
					_audioSource = gameObject.AddComponent<AudioSource>();
					_audioSource.spatialBlend = 1f;
					_audioSource.playOnAwake = false;
					_audioSource.minDistance = 2f;
					_audioSource.maxDistance = 25f;
				}
			}

			if (_firearm != null && _magazineTransform != null)
			{
				_initialized = true;
			}
		}

		private void PlayAudio(AudioClip clip)
		{
			if (clip != null && _audioSource != null)
			{
				_audioSource.PlayOneShot(clip, 0.9f);
			}
		}

		public void SetReferences(FirearmWeapon firearm, TacticalSlideBlowback blowback, Transform mag, Transform slide,
		                          AudioClip magOut, AudioClip magIn, AudioClip slideRack)
		{
			_firearm = firearm;
			_slideBlowback = blowback;
			_magazineTransform = mag;
			_slideTransform = slide;
			_magOutClip = magOut;
			_magInClip = magIn;
			_slideRackClip = slideRack;
			_initialized = false;
			Initialize();
		}
	}
}
