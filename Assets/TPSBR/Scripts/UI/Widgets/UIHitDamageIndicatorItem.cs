using UnityEngine;
using TMPro;
using DG.Tweening;

namespace TPSBR.UI
{
	public class UIHitDamageIndicatorItem : UIBehaviour
	{
		// PUBLIC MEMBERS

		public Vector3 WorldPosition => _currentWorldPosition;
		public bool    IsFinished    => _isFinished;

		// PRIVATE MEMBERS

		[SerializeField]
		private TextMeshProUGUI _text;
		[SerializeField]
		private Vector3 _randomOffset = new Vector3(0.25f, 0.25f, 0.25f);
		[SerializeField]
		private float _duration = 0.72f;
		[SerializeField]
		private float _floatDistance = 0.7f;

		private Vector3 _currentWorldPosition;
		private bool    _isFinished;
		private Tween   _scaleTween;
		private Tween   _fadeTween;

		// PUBLIC METHODS

		public void Activate(HitData hitData, Vector3 worldPosition)
		{
			// Reset state
			_isFinished = false;
			KillTweens();

			// Add subtle 3D world scatter so stacked hits do not directly overlap
			_currentWorldPosition = worldPosition + new Vector3(
				Random.Range(-_randomOffset.x, _randomOffset.x),
				Random.Range(-_randomOffset.y, _randomOffset.y),
				Random.Range(-_randomOffset.z, _randomOffset.z)
			);

			int intValue = Mathf.RoundToInt(hitData.Amount);
			if (intValue == 0 && hitData.Amount != 0f)
			{
				intValue = hitData.Amount > 0f ? 1 : -1;
			}

			_text.fontStyle = FontStyles.Bold;
			_text.alignment = TextAlignmentOptions.Center;

			float startScale = 1.3f;

			if (hitData.IsFatal == true)
			{
				// Fatal elimination: Deep fiery red with KILL badge
				_text.color = new Color(1.0f, 0.22f, 0.22f, 1f);
				_text.fontSize = 32f;
				_text.text = $"<size=65%><color=#FF6060>KILL</color></size> {intValue}";
				startScale = 1.5f;
			}
			else if (hitData.IsShieldBreak == true)
			{
				// Shield broken: Electric cyan with CRACKED announcement
				_text.color = new Color(0.12f, 0.95f, 1.0f, 1f);
				_text.fontSize = 28f;
				_text.text = $"{intValue} <size=70%><color=#FFE53B>CRACKED!</color></size>";
				startScale = 1.55f;
			}
			else if (hitData.IsCritical == true)
			{
				// Headshot crit: Radiant golden yellow
				_text.color = new Color(1.0f, 0.85f, 0.12f, 1f);
				_text.fontSize = 29f;
				_text.text = $"<size=70%><color=#FFF066>CRIT</color></size> {intValue}";
				startScale = 1.4f;
			}
			else if (hitData.IsShield == true)
			{
				// Shield hit: Vivid electric cyan / sky blue
				_text.color = new Color(0.2f, 0.85f, 1.0f, 1f);
				_text.fontSize = 25f;
				_text.text = $"{intValue}";
				startScale = 1.25f;
			}
			else
			{
				// Normal body flesh hit: Pure clean white
				_text.color = Color.white;
				_text.fontSize = 25f;
				_text.text = intValue.ToString();
				startScale = 1.25f;
			}

			// Punch scale animation
			transform.localScale = Vector3.one * startScale;
			_scaleTween = transform.DOScale(1.0f, 0.12f).SetEase(Ease.OutBack);

			// Float and fade animation
			CanvasGroup.alpha = 1.0f;
			_fadeTween = CanvasGroup.DOFade(0f, 0.25f).SetDelay(_duration - 0.25f).SetEase(Ease.InQuad).OnComplete(() =>
			{
				_isFinished = true;
			});
		}

		public void UpdateFloat(float deltaTime)
		{
			// World position floats upward smoothly
			_currentWorldPosition.y += (_floatDistance / _duration) * deltaTime;
		}

		// MONOBEHAVIOUR

		private void OnDisable()
		{
			KillTweens();
			_isFinished = true;
		}

		private void KillTweens()
		{
			if (_scaleTween != null && _scaleTween.IsActive()) _scaleTween.Kill();
			if (_fadeTween != null && _fadeTween.IsActive()) _fadeTween.Kill();
		}
	}
}
