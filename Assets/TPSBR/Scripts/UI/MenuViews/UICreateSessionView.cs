using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Fusion;

namespace TPSBR.UI
{
	public class UICreateSessionView : UICloseView
	{
		// PROTECTED MEMBERS

		[SerializeField]
		private UIMapList _maps;
		[SerializeField]
		private UIMap _mapDetail;
		[SerializeField]
		private TMP_InputField _gameName;
		[SerializeField]
		private TMP_Dropdown _gameplay;
		[SerializeField]
		private TMP_Dropdown _matchFormat;
		[SerializeField]
		private TMP_InputField _maxPlayers;
		[SerializeField]
		private UIToggle _dedicatedServer;
		[SerializeField]
		private GameObject _dedicatedServerWarning;
		[SerializeField]
		private UIButton _createButton;

		private List<MapSetup> _mapSetups = new List<MapSetup>(8);

		// PRIVATE MEMBERS

		private bool _uiPrepared;

		// UIView INTERFACE

		protected override void OnInitialize()
		{
			base.OnInitialize();

			_maps.UpdateContent += OnUpdateMapContent;
			_maps.SelectionChanged += OnMapSelectionChanged;

			_createButton.onClick.AddListener(OnCreateButton);

			EnsureMatchFormatDropdown();

			if (_maxPlayers != null)
			{
				_maxPlayers.characterLimit = 1;
				_maxPlayers.onValueChanged.AddListener(OnMaxPlayersValueChanged);
				_maxPlayers.onEndEdit.AddListener(OnMaxPlayersEndEdit);

				foreach (var label in _maxPlayers.GetComponentsInChildren<TextMeshProUGUI>(true))
				{
					if (label != _maxPlayers.textComponent && label.gameObject != _maxPlayers.placeholder?.gameObject &&
						label.text.Contains("Max Players"))
					{
						label.text = "Max Players (Max 8)";
						break;
					}
				}
			}

			if (_matchFormat != null)
			{
				_matchFormat.onValueChanged.AddListener(OnMatchFormatChanged);
			}

			PrepareMapData();
		}

		protected override void OnDeinitialize()
		{
			_maps.UpdateContent -= OnUpdateMapContent;
			_maps.SelectionChanged -= OnMapSelectionChanged;

			_createButton.onClick.RemoveListener(OnCreateButton);

			if (_maxPlayers != null)
			{
				_maxPlayers.onValueChanged.RemoveListener(OnMaxPlayersValueChanged);
				_maxPlayers.onEndEdit.RemoveListener(OnMaxPlayersEndEdit);
			}

			if (_matchFormat != null)
			{
				_matchFormat.onValueChanged.RemoveListener(OnMatchFormatChanged);
			}

			base.OnDeinitialize();
		}

		protected override void OnOpen()
		{
			base.OnOpen();

			if (_uiPrepared == false)
			{
				UpdateDropdowns();

				_maps.Refresh(_mapSetups.Count);
				_maps.Selection = 0;

				OnMapSelectionChanged(0);

				if (_gameName.text.Length < 5)
				{
					_gameName.text = $"{Context.PlayerData.Nickname}'s Game";
				}

				_dedicatedServer.SetIsOnWithoutNotify(false);

				_uiPrepared = true;
			}
		}

		protected override void OnTick()
		{
			base.OnTick();

			_createButton.interactable = CanCreateGame();
			_dedicatedServerWarning.SetActive(_dedicatedServer.isOn);
		}

		// PRIVATE METHODS

		private void OnCreateButton()
		{
			int teamSize = GetSelectedTeamSize();
			int maxPlayers = teamSize * 2;
			if (System.Int32.TryParse(_maxPlayers.text, out int parsedMax))
			{
				maxPlayers = Mathf.Clamp(parsedMax, 2, Networking.MAX_ROOM_PLAYERS);
				teamSize = Mathf.Clamp(maxPlayers / 2, 1, 4);
				maxPlayers = teamSize * 2;
			}

			GameMode gameMode = _dedicatedServer.isOn == true ? GameMode.Server : GameMode.Host;

			var request = new SessionRequest
			{
				DisplayName  = _gameName.text,
				GameMode     = gameMode,
				GameplayType = (EGameplayType)(_gameplay.value + 1),
				MaxPlayers   = maxPlayers,
				TeamSize     = teamSize,
				IsPractice   = false,
				ScenePath    = _mapSetups[_maps.Selection].ScenePath,
			};

			Context.Matchmaking.CreateSession(request);
		}

		private bool CanCreateGame()
		{
			if (_maps.Selection < 0)
				return false;

			var mapSetup = _mapSetups[_maps.Selection];

			if (mapSetup == null)
				return false;

			if (System.Int32.TryParse(_maxPlayers.text, out int maxPlayers) == false)
				return false;

			int allowedMax = Mathf.Min(mapSetup.MaxPlayers, Networking.MAX_ROOM_PLAYERS);
			if (maxPlayers < 2 || maxPlayers > allowedMax)
				return false;

			if (_gameName.text.Length < 5)
				return false;

			return true;
		}

		private void UpdateDropdowns()
		{
			var options = ListPool.Get<string>(16);

			int defaultOption = 0;
			int i = 0;
			foreach (EGameplayType value in System.Enum.GetValues(typeof(EGameplayType)))
			{
				if (value == EGameplayType.None)
					continue;

				if (value == EGameplayType.BattleRoyale)
				{
					options.Add("Battle Royale");
				}
				else
				{
					options.Add(value.ToString());
				}

				if (value == EGameplayType.Deathmatch)
				{
					defaultOption = i;
				}

				i++;
			}

			_gameplay.ClearOptions();
			_gameplay.AddOptions(options);
			_gameplay.SetValueWithoutNotify(defaultOption);

			ListPool.Return(options);

			if (_matchFormat != null)
			{
				var formatOptions = ListPool.Get<string>(4);
				formatOptions.Add("1v1 (2 Players)");
				formatOptions.Add("2v2 (4 Players)");
				formatOptions.Add("3v3 (6 Players)");
				formatOptions.Add("4v4 (8 Players)");

				_matchFormat.ClearOptions();
				_matchFormat.AddOptions(formatOptions);
				_matchFormat.SetValueWithoutNotify(0); // Default 1v1

				ListPool.Return(formatOptions);
			}
		}

		private void OnMapSelectionChanged(int index)
		{
			if (index >= 0)
			{
				var mapSetup = _mapSetups[index];

				_mapDetail.SetData(mapSetup);
				_mapDetail.SetActive(true);

				int teamSize = GetSelectedTeamSize();
				int maxAllowedTeamSize = Mathf.Clamp(Mathf.Min(mapSetup.MaxPlayers, Networking.MAX_ROOM_PLAYERS) / 2, 1, 4);
				teamSize = Mathf.Clamp(teamSize, 1, maxAllowedTeamSize);

				if (_matchFormat != null)
				{
					_matchFormat.SetValueWithoutNotify(teamSize - 1);
				}

				_maxPlayers.SetTextWithoutNotify((teamSize * 2).ToString());
			}
			else
			{
				_mapDetail.SetActive(false);
			}
		}

		private void EnsureMatchFormatDropdown()
		{
			if (_matchFormat != null || _gameplay == null)
				return;

			GameObject clone = Instantiate(_gameplay.gameObject, _gameplay.transform.parent);
			clone.name = "MatchFormat";

			if (clone.TryGetComponent(out RectTransform formatRt) && _gameplay.TryGetComponent(out RectTransform gameplayRt))
			{
				formatRt.anchorMin = gameplayRt.anchorMin;
				formatRt.anchorMax = gameplayRt.anchorMax;
				formatRt.pivot     = gameplayRt.pivot;
				formatRt.sizeDelta = gameplayRt.sizeDelta;
				formatRt.anchoredPosition = gameplayRt.anchoredPosition + new Vector2(0f, -80f);
			}

			clone.transform.SetSiblingIndex(_gameplay.transform.GetSiblingIndex() + 1);

			_matchFormat = clone.GetComponent<TMP_Dropdown>();

			foreach (var tmp in clone.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				if (_matchFormat != null && tmp == _matchFormat.captionText)
					continue;
				if (_matchFormat != null && tmp == _matchFormat.itemText)
					continue;

				if (tmp.text.Contains("Gameplay"))
				{
					tmp.text = "Match Mode";
				}
			}

			if (_dedicatedServer != null && _dedicatedServer.TryGetComponent(out RectTransform dsRt))
			{
				dsRt.anchoredPosition += new Vector2(0f, -80f);
			}

			if (_dedicatedServerWarning != null && _dedicatedServerWarning.TryGetComponent(out RectTransform warnRt))
			{
				warnRt.anchoredPosition += new Vector2(0f, -80f);
			}
		}

		private int GetSelectedTeamSize()
		{
			if (_matchFormat == null)
				return 1;

			return Mathf.Clamp(_matchFormat.value + 1, 1, 4);
		}

		private void OnMatchFormatChanged(int optionIndex)
		{
			int teamSize = Mathf.Clamp(optionIndex + 1, 1, 4);
			_maxPlayers.SetTextWithoutNotify((teamSize * 2).ToString());
		}

		private void OnMaxPlayersValueChanged(string rawValue)
		{
			if (string.IsNullOrEmpty(rawValue))
				return;

			if (System.Int32.TryParse(rawValue, out int parsed))
			{
				if (parsed > Networking.MAX_ROOM_PLAYERS)
				{
					parsed = Networking.MAX_ROOM_PLAYERS;
					_maxPlayers.SetTextWithoutNotify(parsed.ToString());
				}
				else if (parsed < 1)
				{
					parsed = 2;
					_maxPlayers.SetTextWithoutNotify(parsed.ToString());
				}

				int teamSize = Mathf.Clamp((parsed + 1) / 2, 1, 4);
				if (_matchFormat != null)
				{
					_matchFormat.SetValueWithoutNotify(teamSize - 1);
				}
			}
		}

		private void OnMaxPlayersEndEdit(string rawValue)
		{
			int teamSize = 1;
			if (System.Int32.TryParse(rawValue, out int parsed))
			{
				parsed = Mathf.Clamp(parsed, 2, Networking.MAX_ROOM_PLAYERS);
				teamSize = Mathf.Clamp((parsed + 1) / 2, 1, 4);
			}

			if (_matchFormat != null)
			{
				_matchFormat.SetValueWithoutNotify(teamSize - 1);
			}

			_maxPlayers.SetTextWithoutNotify((teamSize * 2).ToString());
		}

		private void OnUpdateMapContent(int index, UIMap content)
		{
			content.SetData(_mapSetups[index]);
		}

		private void PrepareMapData()
		{
			_mapSetups.Clear();

			var allMapSetups = Context.Settings.Map.Maps;

			for (int i = 0; i < allMapSetups.Length; i++)
			{
				var mapSetup = allMapSetups[i];

				if (mapSetup.ShowInMapSelection == true)
				{
					_mapSetups.Add(mapSetup);
				}
			}
		}
	}
}
