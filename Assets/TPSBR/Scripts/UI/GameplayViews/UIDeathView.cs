namespace TPSBR.UI
{
	using UnityEngine;
	using UnityEngine.InputSystem;
	using TMPro;

	public class UIDeathView : UIView
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private Transform       _respawnGroup;
		[SerializeField]
		private TextMeshProUGUI _respawnTime;

		[SerializeField]
		private Transform       _spectatorGroup;

		// PUBLIC METHODS

		public void NextSpectatorTarget()
		{
			if (Context != null && Context.GameplayMode != null)
			{
				Context.GameplayMode.ChangeSpectatorTarget(true);
			}
		}

		public void PreviousSpectatorTarget()
		{
			if (Context != null && Context.GameplayMode != null)
			{
				Context.GameplayMode.ChangeSpectatorTarget(false);
			}
		}

		// UIView INTERAFCE

		protected override void OnOpen()
		{
			base.OnOpen();

			Refresh();
		}

		protected override void OnTick()
		{
			base.OnTick();

			Refresh();
		}

		private void Refresh()
		{
			if (Context.Runner == null || Context.Runner.Exists(Context.GameplayMode.Object) == false)
				return;

			var player = Context.NetworkGame.GetPlayer(Context.LocalPlayerRef);
			var statistics = player != null ? player.Statistics : default;

			if (statistics.IsEliminated == false)
			{
				_respawnGroup.SetActive(true);
				float? remaining = statistics.RespawnTimer.RemainingTime(Context.Runner);
				_respawnTime.text = remaining.HasValue ? $"{remaining.Value:F1} s" : "Ready";

				_spectatorGroup.SetActive(false);
			}
			else
			{
				_respawnGroup.SetActive(false);
				_spectatorGroup.SetActive(true);

				if (Keyboard.current != null)
				{
					if (Keyboard.current.xKey.wasPressedThisFrame == true)
					{
						Context.GameplayMode.ChangeSpectatorTarget(true);
					}
					else if (Keyboard.current.zKey.wasPressedThisFrame == true)
					{
						Context.GameplayMode.ChangeSpectatorTarget(false);
					}
				}

				if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame == true)
				{
					Vector2 touchPos = Touchscreen.current.primaryTouch.position.ReadValue();
					Context.GameplayMode.ChangeSpectatorTarget(touchPos.x > Screen.width * 0.5f);
				}
			}
		}
	}
}
