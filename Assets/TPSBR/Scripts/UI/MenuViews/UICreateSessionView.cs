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

			int teamSize = GetSelectedTeamSize();
			int maxPlayers = teamSize * 2;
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
				_matchFormat.RefreshShownValue();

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
					_matchFormat.RefreshShownValue();
				}

				if (_maxPlayers != null)
				{
					_maxPlayers.SetTextWithoutNotify((teamSize * 2).ToString());
				}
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

			Transform parent = _gameplay.transform.parent;
			GameObject clone = Instantiate(_gameplay.gameObject, parent);
			clone.name = "MatchFormat";

			RectTransform maxPlayersRt = _maxPlayers != null ? _maxPlayers.GetComponent<RectTransform>() : null;
			RectTransform gameplayRt   = _gameplay.GetComponent<RectTransform>();
			RectTransform formatRt     = clone.GetComponent<RectTransform>();

			if (formatRt != null)
			{
				if (maxPlayersRt != null)
				{
					formatRt.anchorMin        = maxPlayersRt.anchorMin;
					formatRt.anchorMax        = maxPlayersRt.anchorMax;
					formatRt.pivot            = maxPlayersRt.pivot;
					formatRt.sizeDelta        = maxPlayersRt.sizeDelta;
					formatRt.anchoredPosition = maxPlayersRt.anchoredPosition;
				}
				else if (gameplayRt != null)
				{
					formatRt.anchorMin        = gameplayRt.anchorMin;
					formatRt.anchorMax        = gameplayRt.anchorMax;
					formatRt.pivot            = gameplayRt.pivot;
					formatRt.sizeDelta        = gameplayRt.sizeDelta;
					formatRt.anchoredPosition = new Vector2(gameplayRt.anchoredPosition.x, -80f);
				}
			}

			if (_maxPlayers != null)
			{
				clone.transform.SetSiblingIndex(_maxPlayers.transform.GetSiblingIndex());
				_maxPlayers.gameObject.SetActive(false);
			}
			else
			{
				clone.transform.SetSiblingIndex(_gameplay.transform.GetSiblingIndex());
			}

			_matchFormat = clone.GetComponent<TMP_Dropdown>();

			// Fix labels in the cloned dropdown
			var allTexts = clone.GetComponentsInChildren<TextMeshProUGUI>(true);
			foreach (var tmp in allTexts)
			{
				if (_matchFormat != null && (tmp == _matchFormat.captionText || tmp == _matchFormat.itemText))
					continue;

				string txt = tmp.text ?? string.Empty;
				if (txt.IndexOf("select", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
				    txt.IndexOf("gameplay", System.StringComparison.OrdinalIgnoreCase) >= 0)
				{
					if (_matchFormat != null && _matchFormat.template != null && tmp.transform.IsChildOf(_matchFormat.template))
					{
						tmp.text = string.Empty;
						tmp.gameObject.SetActive(false);
					}
					else
					{
						tmp.text = "Match Mode";
					}
				}
			}

			// Adjust template height for 4 options so it fits cleanly
			if (_matchFormat != null && _matchFormat.template != null)
			{
				var templateRt = _matchFormat.template.GetComponent<RectTransform>();
				if (templateRt != null)
				{
					templateRt.sizeDelta = new Vector2(templateRt.sizeDelta.x, 200f);
				}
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
			if (_maxPlayers != null)
			{
				_maxPlayers.SetTextWithoutNotify((teamSize * 2).ToString());
			}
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
