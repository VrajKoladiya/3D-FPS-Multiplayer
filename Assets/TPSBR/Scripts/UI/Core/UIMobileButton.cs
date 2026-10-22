namespace TPSBR.UI
{
	using System;
	using UnityEngine;
	using UnityEngine.EventSystems;
	using UnityEngine.UI;

	public class UIMobileButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IDragHandler
	{
		// PUBLIC MEMBERS

		public bool IsPressed             => _isPressed;
		public bool IsToggled             => _isToggled;
		public bool WasPressedThisFrame   => _wasPressedThisFrame;
		public bool WasReleasedThisFrame  => _wasReleasedThisFrame;
		public Vector2 DragDelta          => _dragDelta;

		public bool  IsToggle;
		public bool  AllowDragToLook;
		public float DragSensitivity = 1.0f;

		public event Action       OnPressed;
		public event Action       OnReleased;
		public event Action<bool> OnToggled;

		// PRIVATE MEMBERS

		[SerializeField]
		private Graphic _targetGraphic;
		[SerializeField]
		private Graphic _iconGraphic;
		[SerializeField]
		private Color _normalColor = Color.white;
		[SerializeField]
		private Color _pressedColor = new Color(0.7f, 0.7f, 0.7f, 1.0f);
		[SerializeField]
		private Color _toggledColor = new Color(0.3f, 0.85f, 1.0f, 1.0f);
		[SerializeField]
		private Vector3 _pressedScale = new Vector3(0.92f, 0.92f, 1.0f);

		private bool    _isPressed;
		private bool    _isToggled;
		private bool    _wasPressedThisFrame;
		private bool    _wasReleasedThisFrame;
		private Vector3 _initialScale;
		private Vector2 _lastDragPos;
		private Vector2 _dragDelta;
		private int     _pointerId = -1;

		// PUBLIC METHODS

		public void SetToggled(bool value)
		{
			if (_isToggled == value)
				return;

			_isToggled = value;
			UpdateVisuals();
			OnToggled?.Invoke(_isToggled);
		}

		public void ResetDragDelta()
		{
			_dragDelta = Vector2.zero;
		}

		public void ResetFrameStates()
		{
			_wasPressedThisFrame  = false;
			_wasReleasedThisFrame = false;
		}

		// MONOBEHAVIOUR

		protected virtual void Awake()
		{
			_initialScale = transform.localScale;

			if (_targetGraphic == null)
			{
				_targetGraphic = GetComponent<Graphic>();
			}

			UpdateVisuals();
		}

		protected virtual void OnDisable()
		{
			_isPressed = false;
			_dragDelta = Vector2.zero;
			_pointerId = -1;
			transform.localScale = _initialScale;
			UpdateVisuals();
		}

		protected virtual void LateUpdate()
		{
			// Clear frame-specific flags at the end of the frame
			_wasPressedThisFrame  = false;
			_wasReleasedThisFrame = false;
		}

		// IPointerDownHandler INTERFACE

		public void OnPointerDown(PointerEventData eventData)
		{
			_pointerId            = eventData.pointerId;
			_isPressed            = true;
			_wasPressedThisFrame  = true;
			_lastDragPos          = eventData.position;
			_dragDelta            = Vector2.zero;

			if (IsToggle == true)
			{
				_isToggled = !_isToggled;
				OnToggled?.Invoke(_isToggled);
			}

			transform.localScale = Vector3.Scale(_initialScale, _pressedScale);
			UpdateVisuals();
			OnPressed?.Invoke();
		}

		// IPointerUpHandler INTERFACE

		public void OnPointerUp(PointerEventData eventData)
		{
			if (_isPressed == false)
				return;

			_isPressed            = false;
			_wasReleasedThisFrame = true;
			_dragDelta            = Vector2.zero;
			_pointerId            = -1;

			transform.localScale = _initialScale;
			UpdateVisuals();
			OnReleased?.Invoke();
		}

		// IPointerExitHandler INTERFACE

		public void OnPointerExit(PointerEventData eventData)
		{
			if (_pointerId == eventData.pointerId && AllowDragToLook == false)
			{
				OnPointerUp(eventData);
			}
		}

		// IDragHandler INTERFACE

		public void OnDrag(PointerEventData eventData)
		{
			if (_isPressed == true && AllowDragToLook == true)
			{
				Vector2 currentPos = eventData.position;
				_dragDelta += (currentPos - _lastDragPos) * DragSensitivity;
				_lastDragPos = currentPos;
			}
		}

		// PRIVATE METHODS

		private void UpdateVisuals()
		{
			Graphic graphic = _iconGraphic != null ? _iconGraphic : _targetGraphic;
			if (graphic == null)
				return;

			if (_isPressed == true)
			{
				graphic.color = _pressedColor;
			}
			else if (IsToggle == true && _isToggled == true)
			{
				graphic.color = _toggledColor;
			}
			else
			{
				graphic.color = _normalColor;
			}
		}
	}
}
