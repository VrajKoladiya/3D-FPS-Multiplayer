using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TPSBR.UI
{
	public class UIGameOverView : UIView
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private UIBehaviour _winnerGroup;
		[SerializeField]
		private TextMeshProUGUI _winner;
		[SerializeField]
		private UIButton _restartButton;
		[SerializeField]
		private AudioSetup _openSound;

		// UIView INTERFACE

		protected override void OnInitialize()
		{
			base.OnInitialize();

			_restartButton.onClick.AddListener(OnRestartButton);
		}

		protected override void OnOpen()
		{
			base.OnOpen();

			var mode = Context.GameplayMode;
			if (mode != null && mode.IsTeamMode == true)
			{
				byte winTeam = mode.WinningTeam;
				if (winTeam == 0 && mode.Team1Score != mode.Team2Score)
				{
					winTeam = mode.Team1Score > mode.Team2Score ? GameplayMode.TEAM_BLUE : GameplayMode.TEAM_RED;
				}

				var localPlayer = Context.LocalPlayerRef.IsRealPlayer ? Context.NetworkGame.GetPlayer(Context.LocalPlayerRef) : null;
				_winner.richText = true;

				if (winTeam == GameplayMode.TEAM_BLUE || winTeam == GameplayMode.TEAM_RED)
				{
					string winTeamName = winTeam == GameplayMode.TEAM_BLUE
						? "<color=#4DA6FF>BLUE TEAM</color>"
						: "<color=#FF5555>RED TEAM</color>";

					string outcomePrefix = string.Empty;
					if (localPlayer != null && localPlayer.TeamID != 0)
					{
						outcomePrefix = localPlayer.TeamID == winTeam
							? "<color=#55FF88>VICTORY!</color>  "
							: "<color=#FF6666>DEFEAT!</color>  ";
					}

					string scoreSuffix = mode is DeathmatchGameplayMode
						? $" ({mode.Team1Score} - {mode.Team2Score})"
						: string.Empty;

					_winner.text = $"{outcomePrefix}{winTeamName} WINS!{scoreSuffix}";
				}
				else
				{
					_winner.text = mode is DeathmatchGameplayMode
						? $"MATCH DRAW ({mode.Team1Score} - {mode.Team2Score})"
						: "MATCH DRAW";
				}

				_winnerGroup.SetActive(true);
			}
			else
			{
				var winnerStatistics = GetWinner();
				Player winner = null;

				if (winnerStatistics.IsValid == true)
				{
					winner = Context.NetworkGame.GetPlayer(winnerStatistics);
				}

				if (winner != null)
				{
					_winner.text = $"Winner is {winner.Nickname}";
					_winnerGroup.SetActive(true);
				}
				else
				{
					_winnerGroup.SetActive(false);
				}
			}

			PlaySound(_openSound);

			Global.Networking.StopGameOnDisconnect();
		}

		protected override void OnDeinitialize()
		{
			_restartButton.onClick.RemoveListener(OnRestartButton);

			base.OnDeinitialize();
		}

		// PRIVATE MEMBERS

		private PlayerStatistics GetWinner()
		{
			foreach (var player in Context.NetworkGame.ActivePlayers)
			{
				if (player == null)
					continue;

				var statistics = player.Statistics;
				if (statistics.Position == 1)
				{
					return statistics;
				}
			}

			return default;
		}

		private void OnRestartButton()
		{
			Global.Networking.StopGame();
		}
	}
}
