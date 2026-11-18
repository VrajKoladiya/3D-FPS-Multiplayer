using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace TPSBR
{
	public class MeleeWeapon : Weapon
	{
		// PRIVATE MEMBERS

		[Header("Melee Combat")]
		[SerializeField]
		private float _attackRate = 2.0f; // 0.5s per swing
		[SerializeField]
		private float _attackRange = 2.8f;
		[SerializeField]
		private float _attackRadius = 0.55f;
		[SerializeField]
		private float _baseDamage = 95f;
		[SerializeField]
		private float _criticalDamage = 180f;

		[Header("Audio Setups")]
		[SerializeField]
		private AudioSetup _slashSound;
		[SerializeField]
		private AudioSetup _fleshHitSound;
		[SerializeField]
		private AudioSetup _metalHitSound;
		[SerializeField]
		private AudioSetup _drawSound;

		[Networked]
		private TickTimer _attackCooldown { get; set; }

		private Transform _visualsTransform;
		private Vector3   _defaultVisualPos;
		private Quaternion _defaultVisualRot;
		private float     _swingTimer;
		private bool      _isSwinging;
		private static readonly Collider[] _hitBuffer = new Collider[16];

		// Weapon INTERFACE

		public override bool CanFire(bool keyDown)
		{
			if (IsArmed == false)
				return false;

			if (_attackCooldown.ExpiredOrNotRunning(Runner) == false)
				return false;

			return keyDown;
		}

		public override void Fire(Vector3 firePosition, Vector3 targetPosition, LayerMask hitMask)
		{
			_attackCooldown = TickTimer.CreateFromSeconds(Runner, 1f / _attackRate);

			// Trigger visual slash swing animation
			StartVisualSlash();

			// Play air-cutting whoosh SFX
			if (_slashSound != null && _slashSound.Clips.SafeCount() > 0)
			{
				PlaySound(_slashSound);
			}

			Vector3 direction = (targetPosition - firePosition).normalized;
			if (direction == Vector3.zero) direction = transform.forward;

			// Perform Melee SphereCast
			Ray ray = new Ray(firePosition, direction);
			RaycastHit[] hits = Physics.SphereCastAll(ray, _attackRadius, _attackRange, hitMask, QueryTriggerInteraction.Ignore);

			Collider bestCollider = null;
			float closestDist = float.MaxValue;
			Vector3 hitPoint = firePosition + direction * _attackRange;
			Vector3 hitNormal = -direction;

			for (int i = 0; i < hits.Length; i++)
			{
				var hit = hits[i];
				if (Owner != null && hit.collider.transform.IsChildOf(Owner.transform))
					continue;

				if (hit.distance < closestDist)
				{
					closestDist = hit.distance;
					bestCollider = hit.collider;
					hitPoint = hit.point;
					hitNormal = hit.normal;
				}
			}

			// Direct overlap fallback for point-blank combat
			if (bestCollider == null)
			{
				int overlapCount = Physics.OverlapSphereNonAlloc(firePosition + direction * 1.2f, _attackRadius * 1.5f, _hitBuffer, hitMask, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < overlapCount; i++)
				{
					var col = _hitBuffer[i];
					if (Owner != null && col.transform.IsChildOf(Owner.transform))
						continue;

					bestCollider = col;
					hitPoint = col.ClosestPoint(firePosition);
					hitNormal = (firePosition - hitPoint).normalized;
					break;
				}
			}

			// Process Impact & Damage
			if (bestCollider != null)
			{
				bool isCritical = bestCollider.name.ToLower().Contains("head") || bestCollider.name.ToLower().Contains("crit");
				float damage = isCritical ? _criticalDamage : _baseDamage;

				bool processed = HitUtility.ProcessHit(this, bestCollider, damage, HitType, out HitData hitData);

				// Audio Feedback
				bool isFlesh = bestCollider.GetComponentInParent<Character>() != null || bestCollider.GetComponentInParent<Target>() != null;
				if (isFlesh)
				{
					if (_fleshHitSound != null && _fleshHitSound.Clips.SafeCount() > 0)
					{
						PlaySound(_fleshHitSound);
					}
				}
				else
				{
					if (_metalHitSound != null && _metalHitSound.Clips.SafeCount() > 0)
					{
						PlaySound(_metalHitSound);
					}
				}
			}
		}

		public override bool CanAim()
		{
			// Right click enters Tactical Parry / High Guard Stance
			return true;
		}

		protected override void OnWeaponArmed()
		{
			base.OnWeaponArmed();

			// Play katana draw ring
			if (_drawSound != null && _drawSound.Clips.SafeCount() > 0)
			{
				PlaySound(_drawSound);
			}

			CacheVisuals();
		}

		// MONOBEHAVIOUR / VISUAL ANIMATION

		private void Awake()
		{
			CacheVisuals();
		}

		private void CacheVisuals()
		{
			if (_visualsTransform == null)
			{
				var vis = transform.Find("Visuals");
				if (vis != null)
				{
					_visualsTransform = vis;
					_defaultVisualPos = vis.localPosition;
					_defaultVisualRot = vis.localRotation;
				}
			}
		}

		private void StartVisualSlash()
		{
			_isSwinging = true;
			_swingTimer = 0f;
		}

		private void Update()
		{
			if (_isSwinging && _visualsTransform != null)
			{
				_swingTimer += Time.deltaTime;
				float duration = 0.38f;
				float p = Mathf.Clamp01(_swingTimer / duration);

				if (p < 0.35f)
				{
					// Phase 1: High velocity diagonal forward slice slash
					float tSlash = p / 0.35f;
					Quaternion slashRot = _defaultVisualRot * Quaternion.Euler(-35f, 65f, -40f);
					Vector3 slashPos = _defaultVisualPos + new Vector3(0.08f, -0.06f, 0.22f);

					_visualsTransform.localRotation = Quaternion.Slerp(_defaultVisualRot, slashRot, Mathf.SmoothStep(0f, 1f, tSlash));
					_visualsTransform.localPosition = Vector3.Lerp(_defaultVisualPos, slashPos, tSlash);
				}
				else
				{
					// Phase 2: Fluid recovery back to combat grip
					float tRecover = (p - 0.35f) / 0.65f;
					Quaternion slashRot = _defaultVisualRot * Quaternion.Euler(-35f, 65f, -40f);
					Vector3 slashPos = _defaultVisualPos + new Vector3(0.08f, -0.06f, 0.22f);

					_visualsTransform.localRotation = Quaternion.Slerp(slashRot, _defaultVisualRot, Mathf.SmoothStep(0f, 1f, tRecover));
					_visualsTransform.localPosition = Vector3.Lerp(slashPos, _defaultVisualPos, tRecover);
				}

				if (p >= 1f)
				{
					_isSwinging = false;
					_visualsTransform.localPosition = _defaultVisualPos;
					_visualsTransform.localRotation = _defaultVisualRot;
				}
			}
		}
	}
}
