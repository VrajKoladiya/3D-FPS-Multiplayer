namespace TPSBR.UI
{
	using System.Collections.Generic;
	using UnityEngine;
	using UnityEngine.EventSystems;
	using UnityEngine.InputSystem;
	using UnityEngine.InputSystem.Controls;
	using UnityEngine.InputSystem.Utilities;

	using TouchPhase = UnityEngine.InputSystem.TouchPhase;

	public sealed class UIMobileInputView : UIView
	{
		// PUBLIC MEMBERS

		public Vector2 Move          { get; private set; }
		public Vector2 Look          { get; set; }
		public bool    Fire          { get; private set; }
		public bool    Aim           { get; private set; }
		public bool    Jump          { get; private set; }
		public bool    Reload        { get; private set; }
		public bool    Interact      { get; private set; }
		public bool    ToggleJetpack { get; private set; }
		public bool    Thrust        { get; private set; }
		public bool    ToggleSide    { get; private set; }

		// PRIVATE MEMBERS

		[Header("Joystick Settings")]
		[SerializeField]
		private float         _joystickRadius = 140.0f;
		[SerializeField]
		private bool          _moveJoystickOrigin = true;
		[SerializeField]
		private bool          _resetMoveJoystickAfterMove = true;

		[Header("References")]
		[SerializeField]
		private UIBehaviour   _root;
		[SerializeField]
		private RectTransform _moveZone;
		[SerializeField]
		private RectTransform _lookZone;
		[SerializeField]
		private RectTransform _joystick;
		[SerializeField]
		private UIBehaviour   _joystickOrigin;

		[Header("Action Buttons")]
		[SerializeField]
		private UIMobileButton _fireButton;
		[SerializeField]
		private UIMobileButton _leftFireButton;
		[SerializeField]
		private UIMobileButton _aimButton;
		[SerializeField]
		private UIMobileButton _jumpButton;
		[SerializeField]
		private UIMobileButton _reloadButton;
		[SerializeField]
		private UIMobileButton _interactButton;
		[SerializeField]
		private UIMobileButton _jetpackButton;
		[SerializeField]
		private UIMobileButton _toggleSideButton;
		[SerializeField]
		private UIMobileButton _quickSwapButton;
		[SerializeField]
		private UIMobileButton _scoreboardButton;

		private int     _movePointerID = -1;
		private Vector2 _movePosition;
		private Vector2 _moveOrigin;

		private int     _lookPointerID = -1;
		private Vector2 _lookPosition;
		private Vector2 _lookDelta;

		private Vector2 _joystickInitialPosition;

		private Rect    _moveRect;
		private Rect    _lookRect;

		private byte    _pendingWeaponSwitch;
		private bool    _requestFastSwitch;
		private bool    _requestCycleGrenades;

		private List<int> _activeTouches   = new List<int>();
		private List<int> _inactiveTouches = new List<int>();

		// PUBLIC METHODS

		public void RequestWeaponSwitch(byte weaponSlot)
		{
			_pendingWeaponSwitch = weaponSlot;
		}

		public void RequestFastSwitch()
		{
			_requestFastSwitch = true;
		}

		public void RequestCycleGrenades()
		{
			_requestCycleGrenades = true;
		}

		public bool ConsumeWeaponSwitch(out byte weaponSlot)
		{
			if (_pendingWeaponSwitch > 0)
			{
				weaponSlot = _pendingWeaponSwitch;
				_pendingWeaponSwitch = 0;
				return true;
			}

			if (_requestFastSwitch == true)
			{
				_requestFastSwitch = false;
				weaponSlot = byte.MaxValue; // Special code for fast switch
				return true;
			}

			if (_requestCycleGrenades == true)
			{
				_requestCycleGrenades = false;
				weaponSlot = 254; // Special code for grenade cycle
				return true;
			}

			weaponSlot = 0;
			return false;
		}

		// UIView INTERFACE

		protected override void OnInitialize()
		{
			if (_joystick != null)
			{
				_joystickInitialPosition = _joystick.position;
			}

			if (_joystickOrigin != null && _joystickOrigin.CanvasGroup != null)
			{
				_joystickOrigin.CanvasGroup.alpha = 0.0f;
			}

			if (_quickSwapButton != null)
			{
				_quickSwapButton.OnPressed += RequestFastSwitch;
			}

			if (_scoreboardButton != null)
			{
				_scoreboardButton.OnPressed += OnScoreboardToggled;
			}

			ToggleState(false);
		}

		protected override void OnDeinitialize()
		{
			if (_quickSwapButton != null)
			{
				_quickSwapButton.OnPressed -= RequestFastSwitch;
			}

			if (_scoreboardButton != null)
			{
				_scoreboardButton.OnPressed -= OnScoreboardToggled;
			}

			base.OnDeinitialize();
		}

		protected override void OnVisible()
		{
			_activeTouches.Clear();
			_inactiveTouches.Clear();

			UpdateTouchRects();

			_pendingWeaponSwitch  = 0;
			_requestFastSwitch    = false;
			_requestCycleGrenades = false;
		}

		protected override void OnTick()
		{
			bool isMobile = Application.isMobilePlatform == true && Application.isEditor == false;
			bool simulate = Context != null && Context.Settings != null && Context.Settings.SimulateMobileInput == true;

			if (isMobile == false && simulate == false)
			{
				ToggleState(false);
				return;
			}

			UpdateTouchRects();
			ProcessTouches();
			ProcessMouse();

			if (_root != null && _root.CanvasGroup != null)
			{
				bool hasAliveAgent = Context != null && Context.ObservedAgent != null && Context.ObservedAgent.Health != null && Context.ObservedAgent.Health.IsAlive;
				bool isObservingLocal = Context != null && Context.LocalPlayerRef == Context.ObservedPlayerRef && Context.LocalPlayerRef.IsRealPlayer == true && hasAliveAgent;
				if (_root.CanvasGroup.IsActive() == false && isObservingLocal == true)
				{
					ToggleState(true);
				}
				else if (_root.CanvasGroup.IsActive() == true && isObservingLocal == false)
				{
					ToggleState(false);
				}
			}

			// Movement calculation
			if (_movePointerID >= 0)
			{
				Vector2 direction = _movePosition - _moveOrigin;
				float scaledRadius = _joystickRadius * transform.lossyScale.x;
				if (scaledRadius > 0.001f)
				{
					float magnitude = direction.magnitude;
					Vector2 normalizedDir = magnitude > 0.0001f ? direction / magnitude : Vector2.zero;
					float normalizedMag = Mathf.Clamp01(magnitude / scaledRadius);
					Move = normalizedDir * normalizedMag;
				}
				else
				{
					Move = Vector2.zero;
				}
			}
			else
			{
				Move = Vector2.zero;
			}

			// Look rotation calculation
			if (_lookPointerID >= 0)
			{
				Look += InputUtility.PixelsToCentimeters(_lookDelta);
				_lookDelta = default;
			}

			// Add any drag from shoot buttons (PUBG Mobile style)
			if (_fireButton != null && _fireButton.DragDelta != Vector2.zero)
			{
				Look += InputUtility.PixelsToCentimeters(_fireButton.DragDelta);
				_fireButton.ResetDragDelta();
			}

			// Read buttons
			Fire          = (_fireButton != null && _fireButton.IsPressed) || (_leftFireButton != null && _leftFireButton.IsPressed);
			Aim           = _aimButton != null && _aimButton.IsToggled;
			Jump          = _jumpButton != null && _jumpButton.IsPressed;
			Reload        = _reloadButton != null && (_reloadButton.WasPressedThisFrame || _reloadButton.IsPressed);
			Interact      = _interactButton != null && (_interactButton.WasPressedThisFrame || _interactButton.IsPressed);
			ToggleJetpack = _jetpackButton != null && _jetpackButton.WasPressedThisFrame;
			Thrust        = _jetpackButton != null && _jetpackButton.IsPressed;
			ToggleSide    = _toggleSideButton != null && _toggleSideButton.WasPressedThisFrame;
		}

		// PRIVATE METHODS

		private void OnScoreboardToggled()
		{
			if (Context != null && Context.UI != null)
			{
				var scoreboard = Context.UI.Get<UIScoreboardView>();
				if (scoreboard != null)
				{
					scoreboard.ToggleMobileScoreboard();
				}
			}
		}

		private void UpdateTouchRects()
		{
			if (_moveZone != null)
			{
				_moveRect = GetScreenSpaceRect(_moveZone);
			}
			else
			{
				// Default to left 45% of screen
				_moveRect = new Rect(0, 0, Screen.width * 0.45f, Screen.height * 0.85f);
			}

			if (_lookZone != null)
			{
				_lookRect = GetScreenSpaceRect(_lookZone);
			}
			else
			{
				// Default to right 55% of screen
				_lookRect = new Rect(Screen.width * 0.45f, 0, Screen.width * 0.55f, Screen.height * 0.85f);
			}
		}

		private void ProcessTouches()
		{
			Touchscreen touchscreen = Touchscreen.current;
			if (touchscreen == null)
				return;

			_inactiveTouches.Clear();
			_inactiveTouches.AddRange(_activeTouches);

			ReadOnlyArray<TouchControl> touches = touchscreen.touches;
			for (int i = 0, count = touches.Count; i < count; i++)
			{
				TouchControl touch   = touches[i];
				TouchPhase   phase   = touch.phase.ReadValue();
				int          touchID = touch.touchId.ReadValue();

				_inactiveTouches.Remove(touchID);

				if (phase == TouchPhase.None)
				{
					// Nothing
				}
				else if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
				{
					ProcessTouchEnded(touchID);
				}
				else
				{
					if (_activeTouches.Contains(touchID) == false)
					{
						_activeTouches.Add(touchID);
						ProcessTouchBegan(touchID, touch.position.ReadValue());
					}
					else
					{
						ProcessTouchMoved(touchID, touch.position.ReadValue());
					}
				}
			}

			for (int i = 0; i < _inactiveTouches.Count; ++i)
			{
				ProcessTouchEnded(_inactiveTouches[i]);
			}
			_inactiveTouches.Clear();
		}

		private void ProcessMouse()
		{
#if UNITY_EDITOR || UNITY_STANDALONE
			if (Cursor.lockState == CursorLockMode.Locked)
				return;

			Mouse mouse = Mouse.current;
			if (mouse == null)
				return;

			if (mouse.leftButton.wasPressedThisFrame == true)
			{
				ProcessTouchBegan(int.MaxValue, mouse.position.ReadValue());
			}
			else if (mouse.leftButton.isPressed == true)
			{
				ProcessTouchMoved(int.MaxValue, mouse.position.ReadValue());
			}
			else if (mouse.leftButton.wasReleasedThisFrame == true)
			{
				ProcessTouchEnded(int.MaxValue);
			}
#endif
		}

		private bool IsPointerOverButton(Vector2 position)
		{
			if (EventSystem.current == null)
				return false;

			var pointerEventData = new PointerEventData(EventSystem.current) { position = position };
			var results = new List<RaycastResult>();
			EventSystem.current.RaycastAll(pointerEventData, results);

			for (int i = 0; i < results.Count; i++)
			{
				var go = results[i].gameObject;
				if (go == null) continue;
				if (go == _moveZone?.gameObject || go == _lookZone?.gameObject || go == gameObject || go == _root?.gameObject)
					continue;

				// If it has a button or mobile button, consider it interactive
				if (go.GetComponentInParent<UIMobileButton>() != null || go.GetComponentInParent<UnityEngine.UI.Button>() != null)
				{
					return true;
				}
			}

			return false;
		}

		private void ProcessTouchBegan(int touchID, Vector2 touchPosition)
		{
			// If touch is on an interactive button, do not treat it as movement or camera look
			if (IsPointerOverButton(touchPosition) == true)
				return;

			if (_movePointerID < 0 && _moveRect.Contains(touchPosition) == true)
			{
				_movePointerID = touchID;
				_movePosition  = touchPosition;
				_moveOrigin    = _movePosition;

				if (_joystick != null)
				{
					_joystick.position = _movePosition;
				}

				if (_joystickOrigin != null)
				{
					_joystickOrigin.RectTransform.position = _movePosition;
					if (_joystickOrigin.CanvasGroup != null)
					{
						_joystickOrigin.CanvasGroup.alpha = 1.0f;
					}
				}
			}
			else if (_lookPointerID < 0 && _lookRect.Contains(touchPosition) == true)
			{
				_lookPointerID = touchID;
				_lookPosition  = touchPosition;
				_lookDelta     = default;
			}
		}

		private void ProcessTouchMoved(int touchID, Vector2 touchPosition)
		{
			if (touchID == _movePointerID)
			{
				_movePosition = touchPosition;

				Vector2 direction    = _movePosition - _moveOrigin;
				float   scaledRadius = _joystickRadius * transform.lossyScale.x;

				if (scaledRadius > 0.0f && direction.sqrMagnitude > scaledRadius * scaledRadius)
				{
					if (_moveJoystickOrigin == true && _joystickOrigin != null)
					{
						_moveOrigin                        = _movePosition - scaledRadius * direction.normalized;
						_joystickOrigin.transform.position = _moveOrigin;
						if (_joystick != null)
						{
							_joystick.position = _movePosition;
						}
					}
					else if (_joystick != null)
					{
						_joystick.position = _moveOrigin + direction.normalized * scaledRadius;
					}
				}
				else if (_joystick != null)
				{
					_joystick.position = _movePosition;
				}
			}
			else if (touchID == _lookPointerID)
			{
				Vector2 position = touchPosition;
				_lookDelta      += position - _lookPosition;
				_lookPosition    = position;
			}
		}

		private void ProcessTouchEnded(int touchID)
		{
			if (touchID == _movePointerID)
			{
				_movePointerID = -1;

				if (_joystick != null)
				{
					if (_resetMoveJoystickAfterMove == true)
					{
						_joystick.position = _joystickInitialPosition;
					}
					else
					{
						_joystick.position = _moveOrigin;
					}
				}

				if (_joystickOrigin != null && _joystickOrigin.CanvasGroup != null)
				{
					_joystickOrigin.CanvasGroup.alpha = 0.0f;
				}

				Move = default;
			}
			else if (touchID == _lookPointerID)
			{
				_lookPointerID = -1;
				_lookDelta     = default;
			}
		}

		private void ToggleState(bool isActive)
		{
			if (_joystick != null)
			{
				_joystick.position = _joystickInitialPosition;
			}

			_movePointerID = -1;
			_movePosition  = default;
			_moveOrigin    = default;

			_lookPointerID = -1;
			_lookPosition  = default;
			_lookDelta     = default;

			Move = default;
			Look = default;

			if (_root != null && _root.CanvasGroup != null)
			{
				_root.CanvasGroup.SetActive(isActive);
			}
		}

		private Rect GetScreenSpaceRect(RectTransform transform)
		{
			if (transform == null)
				return default;

			Canvas canvas = transform.GetComponent<Canvas>();
			if (canvas == null)
			{
				canvas = transform.GetComponentInParent<Canvas>();
			}

			if (canvas == null)
				return default;

			Rect rect  = transform.rect;
			rect.size *= canvas.scaleFactor;

			if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera != null)
			{
				rect.center = canvas.worldCamera.WorldToScreenPoint(transform.position);
			}
			else
			{
				rect.center = transform.position;
			}

			return rect;
		}
	}
}
