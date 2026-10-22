namespace TPSBR
{
	using UnityEngine;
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

			Vector2 lookRotationDelta = InputUtility.GetSmoothLookRotationDelta(
				_smoothLookRotationDelta,
				new Vector2(-_mobileInputView.Look.y, _mobileInputView.Look.x) * mobileSensitivityMultiplier,
				Global.RuntimeSettings.Sensitivity,
				_lookResponsivity);

			_mobileInputView.Look = default;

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
