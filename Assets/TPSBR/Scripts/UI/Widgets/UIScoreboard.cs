namespace TPSBR.UI
{
	using UnityEngine;
	using System.Collections.Generic;
	using TMPro;

	public class UIScoreboard : UIWidget
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private UIScoreboardItem _item;
		[SerializeField]
		private TextMeshProUGUI  _livesHeader;
		[SerializeField]
		private UIValue          _totalPlayers;

		[SerializeField]
		private RectTransform    _recordsGapSeparator;

		[SerializeField]
		private int              _maxShownRecords = 10;
		[SerializeField]
		private int              _fixedFirstPlaces = 3;


		private ElementCache<UIScoreboardItem>           _items;
		private float                                    _refreshTimer;
		private static readonly PlayerStatisticsComparer _playerStatisticsComparer = new PlayerStatisticsComparer();

		// UIView INTERFAFCE

		protected override void OnInitialize()
		{
			base.OnInitialize();

			_items = new ElementCache<UIScoreboardItem>(_item, 16);
			_refreshTimer = default;
		}

		protected override void OnVisible()
		{
			base.OnVisible();

			Refresh();
		}

		protected override void OnTick()
		{
			base.OnTick();

			_refreshTimer -= Time.deltaTime;

			if (_refreshTimer > 0f)
				return;

			Refresh();
		}

		// PRIVATE METHODS

		private void Refresh()
		{
			if (Context.Runner == null || Context.Runner.Exists(Context.GameplayMode.Object) == false)
				return;

			var allStatistics       = ListPool.Get<PlayerStatistics>(200);
			var localPlayerPosition = 0;

			int playersCount = 0;

			foreach (var player in Context.NetworkGame.ActivePlayers)
			{
				if (player == null)
					continue;

				var statistics = player.Statistics;

				allStatistics.Add(statistics);

				if (statistics.IsBot == false && statistics.PlayerRef.IsRealPlayer && statistics.PlayerRef == Context.LocalPlayerRef)
				{
					localPlayerPosition = statistics.Position;
				}

				playersCount++;
			}

			_totalPlayers.SetValue(playersCount);
			UpdateTeamSummaryHeader();

			allStatistics.Sort(_playerStatisticsComparer);

			var showLives = Context.GameplayMode is EliminationGameplayMode;
			_livesHeader.SetActive(showLives);

			if (localPlayerPosition <= _maxShownRecords)
			{
				var i = 0;
				var count = Mathf.Min(_maxShownRecords, allStatistics.Count);
				for (; i < count; i++)
				{
					SetScoreboardItem(i, allStatistics[i], showLives);
				}

				_items.HideAll(i);

				_recordsGapSeparator.SetActive(allStatistics.Count > _maxShownRecords);
				_recordsGapSeparator.SetSiblingIndex(count + 2);
			}
			else
			{
				var i = 0;
				for (int count = _fixedFirstPlaces; i < count; i++)
				{
					SetScoreboardItem(i, allStatistics[i], showLives);
				}

				_recordsGapSeparator.SetSiblingIndex(i + 2);
				_recordsGapSeparator.SetActive(true);

				var aroundPlayer      = _maxShownRecords - _fixedFirstPlaces;
				var secondsBlockStart = localPlayerPosition - aroundPlayer / 2 - 1;

				if (secondsBlockStart + aroundPlayer > allStatistics.Count)
				{
					secondsBlockStart -= secondsBlockStart + aroundPlayer - allStatistics.Count;
				}

				for (int y = secondsBlockStart; y < secondsBlockStart + aroundPlayer; i++, y++)
				{
					SetScoreboardItem(i, allStatistics[y], showLives);
				}

				_items.HideAll(i);
			}


			ListPool.Return(allStatistics);

			_refreshTimer = Context.GameplayMode.State == GameplayMode.EState.Finished ? 9999f : 1f;
		}

		// HELPERS

		private TextMeshProUGUI _teamSummaryText;

		private void SetScoreboardItem(int itemIndex, PlayerStatistics statistics, bool showLives)
		{
			if (itemIndex < 0)
				return;

			var player = Context.NetworkGame.GetPlayer(statistics);
			if (player == null)
				return;

			bool isLocal = statistics.IsBot == false && statistics.PlayerRef.IsRealPlayer && statistics.PlayerRef == Context.LocalPlayerRef;
			byte teamId  = Context.GameplayMode != null && Context.GameplayMode.IsTeamMode == true ? player.TeamID : (byte)0;

			_items[itemIndex].SetData(statistics, player.Nickname, showLives, isLocal, teamId);
		}

		private void UpdateTeamSummaryHeader()
		{
			if (Context.GameplayMode == null)
				return;

			if (_teamSummaryText == null)
			{
				var go = new GameObject("TeamSummaryHeader");
				var rt = go.AddComponent<RectTransform>();
				rt.SetParent(transform, false);
				rt.anchorMin        = new Vector2(0.5f, 1f);
				rt.anchorMax        = new Vector2(0.5f, 1f);
				rt.pivot            = new Vector2(0.5f, 1f);
				rt.anchoredPosition = new Vector2(0f, -8f);
				rt.sizeDelta        = new Vector2(520f, 28f);

				_teamSummaryText = go.AddComponent<TextMeshProUGUI>();
				if (_livesHeader != null && _livesHeader.font != null)
				{
					_teamSummaryText.font = _livesHeader.font;
				}
				_teamSummaryText.fontSize      = 16f;
				_teamSummaryText.fontStyle     = FontStyles.Bold;
				_teamSummaryText.alignment     = TextAlignmentOptions.Center;
				_teamSummaryText.richText      = true;
				_teamSummaryText.raycastTarget = false;
			}

			var mode = Context.GameplayMode;
			if (mode.IsWarmup == true)
			{
				_teamSummaryText.gameObject.SetActive(true);
				_teamSummaryText.text = $"<color=#FFB800>WARMUP ROOM ({mode.TeamSize}v{mode.TeamSize})  •  BOTS FILL ON START</color>";
				return;
			}

			if (mode.IsTeamMode == false)
			{
				_teamSummaryText.gameObject.SetActive(false);
				return;
			}

			_teamSummaryText.gameObject.SetActive(true);

			if (mode is DeathmatchGameplayMode)
			{
				_teamSummaryText.text = $"<color=#4DA6FF>BLUE TEAM: {mode.Team1Score}</color>     |     <color=#FF5555>RED TEAM: {mode.Team2Score}</color>";
			}
			else
			{
				int blueAlive = 0;
				int redAlive  = 0;
				var players   = Context.NetworkGame.ActivePlayers;
				for (int i = 0; i < players.Count; i++)
				{
					var p = players[i];
					if (p == null || p.Statistics.IsAlive == false || p.Statistics.IsEliminated == true)
						continue;

					if (p.TeamID == GameplayMode.TEAM_BLUE) blueAlive++;
					else if (p.TeamID == GameplayMode.TEAM_RED) redAlive++;
				}

				_teamSummaryText.text = $"<color=#4DA6FF>BLUE ALIVE: {blueAlive}</color>     |     <color=#FF5555>RED ALIVE: {redAlive}</color>";
			}
		}

		private class PlayerStatisticsComparer : IComparer<PlayerStatistics>
		{
			int IComparer<PlayerStatistics>.Compare(PlayerStatistics x, PlayerStatistics y)
			{
				return x.Position.CompareTo(y.Position);
			}
		}
	}
}
