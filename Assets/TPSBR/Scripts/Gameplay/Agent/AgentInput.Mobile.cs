namespace TPSBR
{
	using UnityEngine;
	using UnityEngine.InputSystem;
	using TPSBR.UI;

	public sealed partial class AgentInput
	{
		partial void ProcessMobileInput(bool isInputPoll)
		{
			if (_mobileInputView == null)
			{
				if (Context != null && Context.UI != null)
				{
					_mobileInputView = Context.UI.Get<UIMobileInputView>();
				}

				return;
			}

			const float mobileSensitivityMultiplier = 32.0f;

			Vector2 moveDirection = _mobileInputView.Move;
			if (moveDirection.sqrMagnitude > 1.0f)
			{
				moveDirection.Normalize();
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			// Allow keyboard fallback on Standalone/Editor builds
			Keyboard keyboard = Keyboard.current;
			if (keyboard != null)
			{
				Vector2 kbMove = Vector2.zero;
				if (keyboard.wKey.isPressed == true) { kbMove += Vector2.up;    }
				if (keyboard.sKey.isPressed == true) { kbMove += Vector2.down;  }
				if (keyboard.aKey.isPressed == true) { kbMove += Vector2.left;  }
				if (keyboard.dKey.isPressed == true) { kbMove += Vector2.right; }
				if (kbMove.sqrMagnitude > 0.001f)
				{
					moveDirection = kbMove.normalized;
				}
			}
#endif

			Vector2 lookInput = Vector2.zero;
			if (_mobileInputView.Look != Vector2.zero)
			{
				lookInput = new Vector2(-_mobileInputView.Look.y, _mobileInputView.Look.x) * mobileSensitivityMultiplier;
				_mobileInputView.Look = default;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			Mouse mouse = Mouse.current;
			if (mouse != null)
			{
				Vector2 mouseDelta = mouse.delta.ReadValue() * 0.075f;
				if (mouseDelta.sqrMagnitude > 0.00001f)
				{
					lookInput += new Vector2(-mouseDelta.y, mouseDelta.x);
				}
			}
#endif

			Vector2 lookRotationDelta = InputUtility.GetSmoothLookRotationDelta(
				_smoothLookRotationDelta,
				lookInput,
				Global.RuntimeSettings.Sensitivity,
				_lookResponsivity);

			if (_agent.Character.CharacterController.FixedData.Aim == true)
			{
				lookRotationDelta *= Global.RuntimeSettings.AimSensitivity;
			}

			_renderInput.MoveDirection     = moveDirection;
			_renderInput.LookRotationDelta = lookRotationDelta;
			_renderInput.Jump              = _mobileInputView.Jump;
			_renderInput.Aim               = _mobileInputView.Aim;
			_renderInput.Attack            = _mobileInputView.Fire;
			_renderInput.Reload            = _mobileInputView.Reload;
			_renderInput.Interact          = _mobileInputView.Interact;
			_renderInput.ToggleJetpack     = _mobileInputView.ToggleJetpack;
			_renderInput.Thrust            = _mobileInputView.Thrust || (_mobileInputView.Jump && _agent.Character.CharacterController.FixedData.IsGrounded == false);
			_renderInput.ToggleSide        = _mobileInputView.ToggleSide;

#if UNITY_EDITOR || UNITY_STANDALONE
			if (mouse != null)
			{
				_renderInput.Attack |= mouse.leftButton.isPressed;
				_renderInput.Aim    |= mouse.rightButton.isPressed;
			}

			if (keyboard != null)
			{
				_renderInput.Jump          |= keyboard.spaceKey.isPressed;
				_renderInput.Reload        |= keyboard.rKey.isPressed;
				_renderInput.Interact      |= keyboard.fKey.isPressed;
				_renderInput.ToggleJetpack |= keyboard.xKey.isPressed;
				_renderInput.Thrust        |= keyboard.spaceKey.isPressed;
				_renderInput.ToggleSide    |= keyboard.eKey.isPressed;

				byte kbWeapon = GetWeaponInput(keyboard);
				if (kbWeapon > 0)
				{
					_renderInput.Weapon = kbWeapon;
				}
			}
#endif

			if (_mobileInputView.ConsumeWeaponSwitch(out byte weaponCode))
			{
				if (weaponCode == byte.MaxValue)
				{
					// Fast switch
					_renderInput.Weapon = (byte)(_agent.Weapons.PreviousWeaponSlot + 1);
				}
				else if (weaponCode == 254)
				{
					// Cycle grenades
					int pendingWeapon   = _agent.Weapons.PendingWeaponSlot;
					int grenadesStart   = IsCyclingGrenades == true && pendingWeapon < 7 ? Mathf.Max(pendingWeapon, 4) : 4;
					int grenadeToSwitch = _agent.Weapons.GetNextWeaponSlot(grenadesStart, 4);

					_grenadesCyclingStartTime = Time.time;

					if (grenadeToSwitch > 0 && grenadeToSwitch != pendingWeapon)
					{
						_renderInput.Weapon = (byte)(grenadeToSwitch + 1);
					}
				}
				else
				{
					_renderInput.Weapon = weaponCode;
				}
			}
		}
	}
}
