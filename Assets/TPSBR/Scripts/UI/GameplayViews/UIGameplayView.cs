using UnityEngine;
using Fusion;
using TMPro;

namespace TPSBR.UI
{
	public class UIGameplayView : UIView
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private UIPlayer _player;
		[SerializeField]
		private UICrosshair _crosshair;
		[SerializeField]
		private UIHealth _health;
		[SerializeField]
		private UIWeapons _weapons;
		[SerializeField]
		private UIGameplayInteractions _interactions;
		[SerializeField]
		private UIAgentEffects _effects;
		[SerializeField]
		private UIGameplayEvents _events;
		[SerializeField]
		private UIShrinkingArea _shrinkingArea;
		[SerializeField]
		private UIKillFeed _killFeed;
		[SerializeField]
		private UIBehaviour _spectatingGroup;
		[SerializeField]
		private TextMeshProUGUI _spectatingText;
		[SerializeField]
		private UIHitDamageIndicator _hitDamage;
		[SerializeField]
		private UIJetpack _jetpack;
		[SerializeField]
		private UICompass _compass;
		[SerializeField]
		private UIButton _menuButton;

		[Header("Gameplay Modes")]
		[SerializeField]
		private UIBattleRoyale _battleRoyale;

		[Header("Events Setup")]
		[SerializeField]
		private Color _enemyKilledColor = Color.red;
		[SerializeField]
		private Color _playerDeathColor = Color.yellow;
		[SerializeField]
		private AudioSetup _enemyKilledSound;
		[SerializeField]
		private AudioSetup _playerDeathSound;
		[SerializeField]
		private Color _interactionFailedColor = Color.white;
		[SerializeField]
		private AudioSetup _interactionFailedSound;

		private Agent              _localAgent;
		private NetworkBehaviourId _localAgentId;

		// UIView INTERFACE

		private UnityEngine.GameObject _matchHudRoot;
		private TMPro.TextMeshProUGUI _matchHudPrimaryText;
		private TMPro.TextMeshProUGUI _matchHudSecondaryText;
		private EMatchPhase _lastObservedPhase;
		private UnityEngine.RectTransform _teammateMarkersRoot;
		private readonly System.Collections.Generic.List<TMPro.TextMeshProUGUI> _teammateMarkers = new System.Collections.Generic.List<TMPro.TextMeshProUGUI>(8);
		private TMPro.TMP_FontAsset _cachedHudFont;

		protected override void OnInitialize()
		{
			base.OnInitialize();

			ClearLocalAgent();

			Context.GameplayMode.OnAgentDeath       += OnAgentDeath;
			Context.GameplayMode.OnPlayerEliminated += OnPlayerEliminated;
			Context.GameplayMode.OnPlayerJoinedGame += OnPlayerJoined;
			Context.GameplayMode.OnPlayerLeftGame   += OnPlayerLeft;

			EnsureTeamMatchHud();
			_lastObservedPhase = Context.GameplayMode.Phase;
			UpdateTeamMatchHud();

			if (Context.Announcer != null)
			{
				Context.Announcer.Announce += OnAnnounce;
			}

			_battleRoyale.SetActive(Context.GameplayMode is BattleRoyaleGameplayMode);

			if ((Application.isMobilePlatform == false || Application.isEditor == true) && Context.Settings.SimulateMobileInput == false)
			{
				_menuButton.SetActive(false);
			}

			if (_menuButton != null)
			{
				_menuButton.onClick.AddListener(OnMenuButton);
			}
		}

		protected override void OnDeinitialize()
		{
			base.OnDeinitialize();

			Context.GameplayMode.OnAgentDeath       -= OnAgentDeath;
			Context.GameplayMode.OnPlayerEliminated -= OnPlayerEliminated;
			Context.GameplayMode.OnPlayerJoinedGame -= OnPlayerJoined;
			Context.GameplayMode.OnPlayerLeftGame   -= OnPlayerLeft;

			if (Context.Announcer != null)
			{
				Context.Announcer.Announce -= OnAnnounce;
			}

			if (_menuButton != null)
			{
				_menuButton.onClick.RemoveListener(OnMenuButton);
			}
		}

		protected override void OnTick()
		{
			base.OnTick();

			if (Context.Runner == null || Context.Runner.IsRunning == false)
				return;
			if (Context.GameplayMode == null || Context.Runner.Exists(Context.GameplayMode.Object) == false)
				return;

			if (_localAgent != Context.ObservedAgent || (Context.ObservedAgent != null && _localAgentId != Context.ObservedAgent.Id))
			{
				if (Context.ObservedAgent == null)
				{
					ClearLocalAgent();
				}
				else
				{
					var player = Context.NetworkGame.GetPlayerByAgent(Context.ObservedAgent);
					if (player == null)
					{
						ClearLocalAgent();
					}
					else
					{
						bool isLocalPlayer = player.IsBot == false && Context.LocalPlayerRef.IsRealPlayer && player.Statistics.PlayerRef == Context.LocalPlayerRef;
						SetLocalAgent(SceneUI.Context.ObservedAgent, player, isLocalPlayer);
					}
				}
			}

			UpdateTeamMatchHud();
			UpdateTeammateMarkers();

			var shrinkingArea = Context.GameplayMode.ShrinkingArea;
			if (shrinkingArea != null && shrinkingArea.IsActive == true && shrinkingArea.IsPaused == false)
			{
				_shrinkingArea.SetActive(true);
				_shrinkingArea.UpdateArea(Context.Runner, shrinkingArea);
			}
			else
			{
				_shrinkingArea.SetActive(false);
			}

			if (_localAgent == null)
				return;

			if (_compass != null)
			{
				float heading = (Context.Camera != null && Context.Camera.Camera != null) ? Context.Camera.Camera.transform.eulerAngles.y : _localAgent.transform.eulerAngles.y;
				_compass.UpdateCompass(heading);
			}

			_health.UpdateHealth(_localAgent.Health);
			_effects.UpdateEffects(_localAgent);
			_weapons.UpdateWeapons(_localAgent.Weapons, _localAgent.AgentInput);
			_crosshair.UpdateCrosshair(_localAgent);
			_interactions.UpdateInteractions(Context, _localAgent);
			_jetpack.UpdateJetpack(_localAgent.Jetpack);
		}

		// PRIVATE MEMBERS

		private void OnHitPerformed(HitData hitData)
		{
			_crosshair.HitPerformed(hitData);
			_hitDamage.HitPerformed(hitData);
		}

		private void OnAgentDeath(KillData killData)
		{
			var victimPlayer = Context.NetworkGame.GetPlayer(killData.VictimRef, killData.VictimBotID);
			var killerPlayer = Context.NetworkGame.GetPlayer(killData.KillerRef, killData.KillerBotID);
			var localPlayer  = GetLocalPlayerSafe();
			byte localTeam   = localPlayer != null ? localPlayer.TeamID : (byte)0;

			bool victimIsLocal = killData.VictimBotID == 0 && killData.VictimRef.IsRealPlayer && killData.VictimRef == Context.LocalPlayerRef;
			bool killerIsLocal = killData.KillerBotID == 0 && killData.KillerRef.IsRealPlayer && killData.KillerRef == Context.LocalPlayerRef;
			bool victimIsAlly  = victimIsLocal == false && localTeam != 0 && killData.VictimTeamID == localTeam;
			bool killerIsAlly  = killerIsLocal == false && localTeam != 0 && killData.KillerTeamID == localTeam;

			_killFeed.ShowFeed(new KillFeedData
			{
				Killer        = killerPlayer != null ? killerPlayer.Nickname : "",
				Victim        = victimPlayer != null ? victimPlayer.Nickname : "",
				IsHeadshot    = killData.Headshot,
				DamageType    = killData.HitType,
				VictimIsLocal = victimIsLocal,
				KillerIsLocal = killerIsLocal,
				VictimIsAlly  = victimIsAlly,
				KillerIsAlly  = killerIsAlly,
			});

			var observedPlayer = Context.ObservedAgent != null ? Context.NetworkGame.GetPlayerByAgent(Context.ObservedAgent) : null;
			bool victimIsObserved = observedPlayer != null && victimPlayer == observedPlayer;
			bool killerIsObserved = observedPlayer != null && killerPlayer == observedPlayer;

			if (victimIsObserved == true)
			{
				bool eliminated = victimPlayer != null ? victimPlayer.Statistics.IsEliminated : false;

				_events.ShowEvent(new GameplayEventData
				{
					Name        = eliminated == true ? "YOU WERE ELIMINATED" : "YOU WERE KILLED",
					Description = killerPlayer != null ? $"Eliminated by {killerPlayer.Nickname}" : "",
					Color       = _playerDeathColor,
					Sound       = _playerDeathSound,
				});
			}
			else if (killerIsObserved == true)
			{
				bool eliminated = victimPlayer != null ? victimPlayer.Statistics.IsEliminated : false;

				_events.ShowEvent(new GameplayEventData
				{
					Name        = eliminated == true ? "ENEMY ELIMINATED" : "ENEMY KILLED",
					Description = victimPlayer != null ? victimPlayer.Nickname : "",
					Color       = _enemyKilledColor,
					Sound       = _enemyKilledSound,
				});
			}
		}

		private void OnPlayerEliminated(PlayerRef playerRef, byte botId)
		{
			var player = Context.NetworkGame.GetPlayer(playerRef, botId);
			if (player == null)
				return;

			_killFeed.ShowFeed(new EliminationFeedData
			{
				Nickname = player.Nickname,
			});
		}

		private void OnPlayerJoined(PlayerRef playerRef, byte botId)
		{
			var player = Context.NetworkGame.GetPlayer(playerRef, botId);
			if (player == null)
				return;

			_killFeed.ShowFeed(new JoinedLeftFeedData
			{
				Joined   = true,
				Nickname = player.Nickname,
			});
		}

		private Player GetLocalPlayerSafe()
		{
			if (Context == null || Context.NetworkGame == null || Context.LocalPlayerRef.IsRealPlayer == false)
				return null;

			return Context.NetworkGame.GetPlayer(Context.LocalPlayerRef);
		}

		private void EnsureTeamMatchHud()
		{
			if (_cachedHudFont == null)
			{
				var sampleText = GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
				if (sampleText != null)
				{
					_cachedHudFont = sampleText.font;
				}
			}

			if (_teammateMarkersRoot == null)
			{
				var markersGO = new UnityEngine.GameObject("TeammateMarkers");
				_teammateMarkersRoot = markersGO.AddComponent<UnityEngine.RectTransform>();
				_teammateMarkersRoot.SetParent(transform, false);
				_teammateMarkersRoot.SetAsFirstSibling();
				_teammateMarkersRoot.anchorMin = UnityEngine.Vector2.zero;
				_teammateMarkersRoot.anchorMax = UnityEngine.Vector2.one;
				_teammateMarkersRoot.offsetMin = UnityEngine.Vector2.zero;
				_teammateMarkersRoot.offsetMax = UnityEngine.Vector2.zero;
			}

			if (_matchHudRoot == null)
			{
				_matchHudRoot = new UnityEngine.GameObject("TeamWarmupHud");
				var rootRect = _matchHudRoot.AddComponent<UnityEngine.RectTransform>();
				rootRect.SetParent(transform, false);
				rootRect.anchorMin        = new UnityEngine.Vector2(0.5f, 1f);
				rootRect.anchorMax        = new UnityEngine.Vector2(0.5f, 1f);
				rootRect.pivot            = new UnityEngine.Vector2(0.5f, 1f);
				rootRect.anchoredPosition = new UnityEngine.Vector2(0f, -12f);
				rootRect.sizeDelta        = new UnityEngine.Vector2(500f, 58f);

				var bg = _matchHudRoot.AddComponent<UnityEngine.UI.Image>();
				bg.color         = new UnityEngine.Color(0.04f, 0.07f, 0.13f, 0.78f);
				bg.raycastTarget = false;

				var accentGO = new UnityEngine.GameObject("AccentBar");
				var accentRect = accentGO.AddComponent<UnityEngine.RectTransform>();
				accentRect.SetParent(rootRect, false);
				accentRect.anchorMin = new UnityEngine.Vector2(0f, 1f);
				accentRect.anchorMax = new UnityEngine.Vector2(1f, 1f);
				accentRect.pivot     = new UnityEngine.Vector2(0.5f, 1f);
				accentRect.sizeDelta = new UnityEngine.Vector2(0f, 2f);
				var accentImg = accentGO.AddComponent<UnityEngine.UI.Image>();
				accentImg.color         = new UnityEngine.Color(0.18f, 0.78f, 1f, 0.9f);
				accentImg.raycastTarget = false;

				_matchHudPrimaryText   = CreateHudText(rootRect, "PrimaryText", 20f, TMPro.FontStyles.Bold, new UnityEngine.Vector2(10f, 22f), new UnityEngine.Vector2(-10f, -4f));
				_matchHudSecondaryText = CreateHudText(rootRect, "SecondaryText", 12f, TMPro.FontStyles.Normal, new UnityEngine.Vector2(10f, 4f), new UnityEngine.Vector2(-10f, -34f));
			}
		}

		private TMPro.TextMeshProUGUI CreateHudText(UnityEngine.RectTransform parent, string name, float fontSize, TMPro.FontStyles style, UnityEngine.Vector2 offsetMin, UnityEngine.Vector2 offsetMax)
		{
			var go = new UnityEngine.GameObject(name);
			var rt = go.AddComponent<UnityEngine.RectTransform>();
			rt.SetParent(parent, false);
			rt.anchorMin = UnityEngine.Vector2.zero;
			rt.anchorMax = UnityEngine.Vector2.one;
			rt.offsetMin = offsetMin;
			rt.offsetMax = offsetMax;

			var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
			if (_cachedHudFont != null)
			{
				tmp.font = _cachedHudFont;
			}
			tmp.fontSize      = fontSize;
			tmp.fontStyle     = style;
			tmp.alignment     = TMPro.TextAlignmentOptions.Center;
			tmp.color         = UnityEngine.Color.white;
			tmp.raycastTarget = false;
			return tmp;
		}

		private void UpdateTeamMatchHud()
		{
			if (_matchHudRoot == null || Context.GameplayMode == null)
				return;

			var mode = Context.GameplayMode;

			if (_lastObservedPhase == EMatchPhase.Warmup && mode.Phase == EMatchPhase.Playing)
			{
				_events.ShowEvent(new GameplayEventData
				{
					Name        = "MATCH STARTED!",
					Description = $"{mode.TeamSize}v{mode.TeamSize}  •  BOTS DEPLOYED TO FILL SLOTS",
					Color       = _enemyKilledColor,
					Sound       = _enemyKilledSound,
				});
			}
			_lastObservedPhase = mode.Phase;

			if (mode.IsWarmup == true)
			{
				_matchHudRoot.SetActive(true);

				int remaining = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.CeilToInt(mode.WarmupRemainingTime));
				int mins = remaining / 60;
				int secs = remaining % 60;

				int humanCount = 0;
				var activePlayers = Context.NetworkGame.ActivePlayers;
				for (int i = 0; i < activePlayers.Count; i++)
				{
					var p = activePlayers[i];
					if (p != null && p.IsBot == false)
					{
						humanCount++;
					}
				}

				_matchHudPrimaryText.text   = $"<color=#FFB800>WARMUP</color>  •  START IN {mins:00}:{secs:00}";
				_matchHudSecondaryText.text = $"PLAYERS: {humanCount}/{mode.MaxRoomSlots} ({mode.TeamSize}v{mode.TeamSize})  •  PRACTICE FREELY - BOTS JOIN ON START";
				return;
			}

			if (mode.IsTeamMode == false || mode.Phase == EMatchPhase.Finished)
			{
				_matchHudRoot.SetActive(false);
				return;
			}

			_matchHudRoot.SetActive(true);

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

			var localPlayer = GetLocalPlayerSafe();
			string teamTag = localPlayer != null && localPlayer.TeamID == GameplayMode.TEAM_RED
				? "YOU: <color=#FF5555>RED TEAM</color>"
				: "YOU: <color=#4DA6FF>BLUE TEAM</color>";

			if (mode is DeathmatchGameplayMode)
			{
				_matchHudPrimaryText.text   = $"<color=#4DA6FF>BLUE {mode.Team1Score}</color>   <color=#99AABB>VS</color>   <color=#FF5555>{mode.Team2Score} RED</color>";
				_matchHudSecondaryText.text = $"{teamTag}  •  {mode.TeamSize}v{mode.TeamSize}  •  ALIVE {blueAlive} vs {redAlive}";
			}
			else
			{
				_matchHudPrimaryText.text   = $"<color=#4DA6FF>BLUE {blueAlive}</color>   <color=#99AABB>ALIVE</color>   <color=#FF5555>{redAlive} RED</color>";
				_matchHudSecondaryText.text = $"{teamTag}  •  {mode.TeamSize}v{mode.TeamSize}";
			}
		}

		private void UpdateTeammateMarkers()
		{
			if (_teammateMarkersRoot == null || Context.GameplayMode == null || Context.Camera == null || Context.Camera.Camera == null)
				return;

			bool showMarkers = Context.GameplayMode.IsTeamMode == true;
			var observedPlayer = Context.ObservedAgent != null ? Context.NetworkGame.GetPlayerByAgent(Context.ObservedAgent) : GetLocalPlayerSafe();
			byte myTeam = observedPlayer != null ? observedPlayer.TeamID : (byte)0;

			if (showMarkers == false || myTeam == 0)
			{
				for (int i = 0; i < _teammateMarkers.Count; i++)
				{
					_teammateMarkers[i].gameObject.SetActive(false);
				}
				return;
			}

			var cam = Context.Camera.Camera;
			var canvas = GetComponentInParent<UnityEngine.Canvas>();
			var uiCam = (canvas != null && canvas.renderMode != UnityEngine.RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
			var allyColor = myTeam == GameplayMode.TEAM_BLUE
				? new UnityEngine.Color(0.30f, 0.78f, 1.0f, 0.95f)
				: new UnityEngine.Color(1.0f, 0.42f, 0.36f, 0.95f);

			int used = 0;
			var players = Context.NetworkGame.ActivePlayers;
			for (int i = 0; i < players.Count; i++)
			{
				var p = players[i];
				if (p == null || p == observedPlayer || p.TeamID != myTeam || p.ActiveAgent == null || p.Statistics.IsAlive == false)
					continue;

				UnityEngine.Vector3 worldPos = p.ActiveAgent.transform.position + UnityEngine.Vector3.up * 2.15f;
				float sqrDist = (worldPos - cam.transform.position).sqrMagnitude;
				if (sqrDist > 65f * 65f)
					continue;

				UnityEngine.Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
				if (screenPos.z <= 0f || screenPos.x < 0f || screenPos.x > UnityEngine.Screen.width || screenPos.y < 0f || screenPos.y > UnityEngine.Screen.height)
					continue;

				if (UnityEngine.RectTransformUtility.ScreenPointToLocalPointInRectangle(_teammateMarkersRoot, new UnityEngine.Vector2(screenPos.x, screenPos.y), uiCam, out UnityEngine.Vector2 localPt) == false)
					continue;

				while (_teammateMarkers.Count <= used)
				{
					var go = new UnityEngine.GameObject($"AllyMarker_{_teammateMarkers.Count}");
					var rt = go.AddComponent<UnityEngine.RectTransform>();
					rt.SetParent(_teammateMarkersRoot, false);
					rt.sizeDelta = new UnityEngine.Vector2(180f, 24f);
					var label = go.AddComponent<TMPro.TextMeshProUGUI>();
					if (_cachedHudFont != null)
					{
						label.font = _cachedHudFont;
					}
					label.fontSize      = 12f;
					label.fontStyle     = TMPro.FontStyles.Bold;
					label.alignment     = TMPro.TextAlignmentOptions.Center;
					label.raycastTarget = false;
					_teammateMarkers.Add(label);
				}

				var marker = _teammateMarkers[used++];
				marker.gameObject.SetActive(true);
				marker.rectTransform.anchoredPosition = localPt;
				marker.color = allyColor;
				marker.text  = $"▼ {p.Nickname}";
			}

			for (int i = used; i < _teammateMarkers.Count; i++)
			{
				_teammateMarkers[i].gameObject.SetActive(false);
			}
		}

		private void OnPlayerLeft(string nickname)
		{
			_killFeed.ShowFeed(new JoinedLeftFeedData
			{
				Joined   = false,
				Nickname = nickname,
			});
		}

		private void OnAnnounce(AnnouncementData announcement)
		{
			if (announcement.FeedMessage.HasValue() == false)
				return;

			_killFeed.ShowFeed(new AnnouncementFeedData
			{
				Announcement = announcement.FeedMessage,
				Color = announcement.Color,
			});
		}

		private void OnMenuButton()
		{
			Context.Input.TrigggerBackAction();
		}

		private void SetLocalAgent(Agent agent, Player player, bool isLocalPlayer)
		{
			if (_localAgent != null)
			{
				_localAgent.Health.HitPerformed -= OnHitPerformed;
				_localAgent.Health.HitTaken -= OnHitTaken;

				_localAgent.Interactions.InteractionFailed -= OnInteractionFailed;
			}

			_localAgent   = agent;
			_localAgentId = agent.Id;

			_health.SetActive(true);
			_crosshair.SetActive(true);
			_interactions.SetActive(true);
			_effects.SetActive(true);
			_spectatingGroup.SetActive(isLocalPlayer == false);
			_jetpack.SetActive(true);
			_weapons.SetActive(true);
			if (_compass != null) _compass.SetActive(true);

			_player.SetData(Context, player);

			if (isLocalPlayer == false)
			{
				_spectatingText.text = player.Nickname;
			}

			agent.Health.HitPerformed += OnHitPerformed;
			agent.Health.HitTaken += OnHitTaken;
			agent.Interactions.InteractionFailed += OnInteractionFailed;
		}

		private void ClearLocalAgent()
		{
			_health.SetActive(false);
			_weapons.SetActive(false);
			_crosshair.SetActive(false);
			_interactions.SetActive(false);
			_effects.SetActive(false);
			_spectatingGroup.SetActive(false);
			_jetpack.SetActive(false);
			if (_compass != null) _compass.SetActive(false);

			if (_localAgent != null)
			{
				_localAgent.Health.HitPerformed -= OnHitPerformed;
				_localAgent.Health.HitTaken -= OnHitTaken;
				_localAgent.Interactions.InteractionFailed -= OnInteractionFailed;

				_localAgent   = null;
				_localAgentId = default;
			}
		}

		private void OnHitTaken(HitData hitData)
		{
			_effects.OnHitTaken(hitData);
		}

		private void OnInteractionFailed(string reason)
		{
			_events.ShowEvent(new GameplayEventData
			{
				Name        = string.Empty,
				Description = reason,
				Color       = _interactionFailedColor,
				Sound       = _interactionFailedSound,
			}, false, true);
		}

	}
}
