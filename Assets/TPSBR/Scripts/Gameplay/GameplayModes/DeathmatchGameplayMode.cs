namespace TPSBR
{
	using System.Collections.Generic;
	using UnityEngine;

	public class DeathmatchGameplayMode : GameplayMode
	{
		// PUBLIC MEMBERS

		public int   ScoreLimit;

		// PRIVATE MEMBERS

		private DeathmatchComparer _playerComparer = new DeathmatchComparer();

		// PUBLIC METHODS

		public int GetEffectiveScoreLimit()
		{
			if (IsTeamMode == false)
				return ScoreLimit;

			int scaled = 100 + Mathf.Max(0, TeamSize - 1) * 50;
			return ScoreLimit > 0 ? Mathf.Min(ScoreLimit, scaled) : scaled;
		}

		// GameplayMode INTERFACE

		protected override void AgentDeath(ref PlayerStatistics victimStatistics, ref PlayerStatistics killerStatistics)
		{
			base.AgentDeath(ref victimStatistics, ref killerStatistics);

			if (Phase != EMatchPhase.Playing)
				return;

			int limit = GetEffectiveScoreLimit();
			if (limit <= 0)
				return;

			if (IsTeamMode == true)
			{
				if (Team1Score >= limit)
				{
					SetWinningTeam(TEAM_BLUE);
					FinishGameplay();
				}
				else if (Team2Score >= limit)
				{
					SetWinningTeam(TEAM_RED);
					FinishGameplay();
				}
				return;
			}

			if (killerStatistics.IsValid == true && victimStatistics.IsSame(killerStatistics) == false)
			{
				if (killerStatistics.Score >= limit)
				{
					FinishGameplay();
				}
			}
		}

		protected override void SortPlayers(List<PlayerStatistics> allStatistics)
		{
			allStatistics.Sort(_playerComparer);
		}

		protected override void CheckWinCondition()
		{
			if (Phase != EMatchPhase.Playing)
				return;

			int limit = GetEffectiveScoreLimit();
			if (limit <= 0)
				return;

			if (IsTeamMode == true)
			{
				if (Team1Score >= limit)
				{
					SetWinningTeam(TEAM_BLUE);
					FinishGameplay();
				}
				else if (Team2Score >= limit)
				{
					SetWinningTeam(TEAM_RED);
					FinishGameplay();
				}
				return;
			}

			foreach (var player in Context.NetworkGame.ActivePlayers)
			{
				if (player == null)
					continue;

				if (player.Statistics.Score >= limit)
				{
					FinishGameplay();
					return;
				}
			}
		}

		// HELPERS

		private class DeathmatchComparer : IComparer<PlayerStatistics>
		{
			public int Compare(PlayerStatistics x, PlayerStatistics y)
			{
				var result = y.Score.CompareTo(x.Score);
				if (result != 0)
					return result;

				result = y.Kills.CompareTo(x.Kills);
				if (result != 0)
					return result;

				return x.Deaths.CompareTo(y.Deaths);
			}
		}
	}
}
