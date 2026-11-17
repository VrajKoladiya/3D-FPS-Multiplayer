using DG.Tweening;
using UnityEngine;
using TMPro;

namespace TPSBR.UI
{
	public class UICrosshair : UIWidget
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private RectTransform _resizingGroup;
		[SerializeField]
		private CanvasGroup _crosshairRootGroup;
		[SerializeField]
		private CanvasGroup _unarmedGroup;
		[SerializeField]
		private CanvasGroup _armedGroup;
		[SerializeField]
		private GameObject _sniperScope;
		[SerializeField]
		private UIBehaviour _undesiredFirePosition;
		[SerializeField]
		private float _undesiredFireCrosshairAlpha = 0.6f;

		[Header("Audio")]
		[SerializeField]
		private AudioSetup _hitPerformed = new AudioSetup();
		[SerializeField]
		private AudioSetup _criticalHitPerformed = new AudioSetup();
		[SerializeField]
		private AudioSetup _shieldHitPerformed = new AudioSetup();
		[SerializeField]
		private AudioSetup _shieldBreakPerformed = new AudioSetup();

		[Header("Hit Feedback")]
		[SerializeField]
		private CanvasGroup _hitGroup;
		[SerializeField]
		private CanvasGroup _criticalHitGroup;
		[SerializeField]
		private CanvasGroup _fatalHitGroup;
		[SerializeField]
		private float _hitGroupFadeOutDuration = 0.22f;

		[Header("Dispersion")]
		[SerializeField]
		private float _sizeDispersion0 = 24f;
		[SerializeField]
		private float _sizeDispersion50 = 1000f;
		[SerializeField]
		private float _changeSpeed = 20f;

		private float _defaultSize;
		private int _lastSoundFrame;

		private Vector2 _targetSize;

		// PUBLIC METHODS

		public void HitPerformed(HitData hitData)
		{
			if (hitData.IsShieldBreak == true && _shieldBreakPerformed != null && _shieldBreakPerformed.Clips != null && _shieldBreakPerformed.Clips.Length > 0)
			{
				PlayEffect(_shieldBreakPerformed);
			}
			else if (hitData.IsCritical == true && _criticalHitPerformed != null && _criticalHitPerformed.Clips != null && _criticalHitPerformed.Clips.Length > 0)
			{
				PlayEffect(_criticalHitPerformed);
			}
			else if (hitData.IsShield == true && _shieldHitPerformed != null && _shieldHitPerformed.Clips != null && _shieldHitPerformed.Clips.Length > 0)
			{
				PlayEffect(_shieldHitPerformed);
			}
			else
			{
				PlayEffect(_hitPerformed);
			}

			var hitGroup = hitData.IsFatal == true ? _fatalHitGroup : (hitData.IsCritical == true ? _criticalHitGroup : _hitGroup);
			if (hitGroup == null) return;

			DOTween.Kill(hitGroup);
			DOTween.Kill(hitGroup.transform);

			// Instant hitmarker pop with scale punch (larger for crits and shield break)
			float punchScale = hitData.IsShieldBreak ? 1.6f : (hitData.IsCritical ? 1.45f : 1.3f);
			hitGroup.alpha = 1f;
			hitGroup.transform.localScale = Vector3.one * punchScale;
			hitGroup.transform.DOScale(1f, 0.07f).SetEase(Ease.OutQuad);

			// Snappy fade out
			hitGroup.DOFade(0f, _hitGroupFadeOutDuration).SetDelay(0.08f).SetEase(Ease.InQuad);
		}

		public void UpdateCrosshair(Agent agent)
		{
			var weapon = agent.Weapons.CurrentWeapon;
			float size = _defaultSize;

			bool weaponValid = weapon != null && weapon.Object.IsValid;

			if (weaponValid == true && weapon is FirearmWeapon firearmWeapon)
			{
				size = Mathf.Lerp(_sizeDispersion0, _sizeDispersion50, firearmWeapon.TotalDispersion / 50f);
			}

			_targetSize = new Vector2(size, size);
			_resizingGroup.sizeDelta = Vector2.Lerp(_resizingGroup.sizeDelta, _targetSize, Time.deltaTime * _changeSpeed);

			bool showScope = weaponValid == true && weapon.HitType == EHitType.Sniper && agent.Character.CharacterController.Data.Aim == true;

			_armedGroup.SetVisibility(showScope == false && weaponValid);
			_unarmedGroup.SetVisibility(weaponValid == false);

			_sniperScope.SetActive(showScope);

			bool showUndesiredFirePosition = weaponValid == true && agent.Interactions.IsUndesiredTargetPoint;
			_undesiredFirePosition.SetActive(showUndesiredFirePosition);

			if (showUndesiredFirePosition == true)
			{
				_undesiredFirePosition.transform.position = Context.Camera.Camera.WorldToScreenPoint(agent.Interactions.TargetPoint);
			}

			_crosshairRootGroup.alpha = Mathf.Lerp(_crosshairRootGroup.alpha, showUndesiredFirePosition == true ? _undesiredFireCrosshairAlpha : 1f, Time.deltaTime * 8f);
		}

		// MONOBEHAVIOUR

		private void Awake()
		{
			_defaultSize = _resizingGroup.sizeDelta.x;
		}

		// PRIVATE MEMBERS

		private void PlayEffect(AudioSetup setup)
		{
			if (Time.frameCount == _lastSoundFrame)
				return; // Play only one sound per frame

			SceneUI.PlaySound(setup);
			_lastSoundFrame = Time.frameCount;
		}
	}
}
