using Fusion;
using System;

namespace TPSBR
{
	using System.Collections;
	using System.Collections.Generic;
	using UnityEngine;

	public struct KillData : INetworkStruct
	{
		public PlayerRef KillerRef;
		public PlayerRef VictimRef;
		public byte      KillerBotID;
		public byte      VictimBotID;
		public byte      KillerTeamID;
		public byte      VictimTeamID;
		public EHitType  HitType;
		public bool      Headshot { get { return _flags.IsBitSet(0); } set { _flags.SetBit(0, value); } }

		private byte     _flags;
	}

	public struct RespawnRequest
	{
		public PlayerRef PlayerRef;
		public byte      BotID;
		public TickTimer Timer;
	}

	public enum EGameplayType
	{
		None,
		Deathmatch,
		Elimination,
		BattleRoyale,
	}

	public enum EMatchPhase
	{
		None,
		Warmup,
		Playing,
		Finished,
	}

	public abstract class GameplayMode : ContextBehaviour
	{
		public const float WARMUP_DURATION = 60f;
		public const byte  TEAM_NONE       = 0;
		public const byte  TEAM_BLUE       = 1;
		public const byte  TEAM_RED        = 2;

		public enum EState
		{
			None,
			Active,
			Finished,
		}

		public string GameplayName;

		public int    MaxPlayers;
		public short  ScorePerKill;
		public short  ScorePerDeath;
		public short  ScorePerSuicide;
		public float  RespawnTime;
		public float  TimeLimit;

		public Announcement[] Announcements;

		// PUBLIC MEMBERS

		public EGameplayType         Type                => _type;
		public float                 Time                => (Runner.Tick - _startTick) * Runner.DeltaTime;
		public float                 RemainingTime       => _endTimer.IsRunning == true ? (_endTimer.RemainingTime(Runner) ?? 0f) : 0f;
		public bool                  IsWarmup            => State == EState.Active && Phase == EMatchPhase.Warmup;
		public float                 WarmupRemainingTime => IsWarmup == true && _warmupTimer.IsRunning == true ? (_warmupTimer.RemainingTime(Runner) ?? 0f) : 0f;
		public int                   MaxRoomSlots        => IsTeamMode == true ? TeamSize * 2 : 1;

		[Networked, HideInInspector]
		public EState                State               { get; private set; }
		[Networked, HideInInspector]
		public EMatchPhase           Phase               { get; private set; }
		[Networked, HideInInspector]
		public int                   TeamSize            { get; private set; }
		[Networked, HideInInspector]
		public bool                  IsTeamMode          { get; private set; }
		[Networked, HideInInspector]
		public byte                  WinningTeam         { get; private set; }
		[Networked, HideInInspector]
		public int                   Team1Score          { get; private set; }
		[Networked, HideInInspector]
		public int                   Team2Score          { get; private set; }

		public List<SpawnPoint>      SpawnPoints         => _allSpawnPoints;
		public ShrinkingArea         ShrinkingArea       => _shrinkingArea;

		public Action<PlayerRef, byte> OnPlayerJoinedGame;
		public Action<string>          OnPlayerLeftGame;
		public Action<KillData>        OnAgentDeath;
		public Action<PlayerRef, byte> OnPlayerEliminated;
		public Action                  OnMatchPhaseStarted;

		// PROTECTED MEMBERS

		[Networked, HideInInspector]
		protected int _startTick { get; set; }
		[Networked, HideInInspector]
		protected TickTimer _endTimer { get; private set; }
		[Networked, HideInInspector]
		protected TickTimer _warmupTimer { get; private set; }
		[Networked, HideInInspector]
		protected ShrinkingArea _shrinkingArea { get; set; }

		// PRIVATE MEMBERS

		[SerializeField]
		private EGameplayType _type;
		[SerializeField]
		private bool _useShrinkingArea;
		[SerializeField]
		private float _maxKillInRowDelay = 3.5f;

		private Queue<RespawnRequest>    _respawnRequests       = new Queue<RespawnRequest>(16);

		private List<SpawnPoint>         _allSpawnPoints        = new List<SpawnPoint>();
		private List<SpawnPoint>         _availableSpawnPoints  = new List<SpawnPoint>();
		private List<SpawnPoint>         _team1SpawnPoints      = new List<SpawnPoint>();
		private List<SpawnPoint>         _team2SpawnPoints      = new List<SpawnPoint>();
		private DefaultPlayerComparer    _playerComparer        = new DefaultPlayerComparer();

		private static readonly string[] BOT_CALLSIGNS = new string[]
		{
			"BOT Viper", "BOT Ghost", "BOT Titan", "BOT Reaper",
			"BOT Nova", "BOT Falcon", "BOT Cobra", "BOT Shadow"
		};

		// PUBLIC METHODS

		public void Activate()
		{
			if (Runner.IsServer == false)
				return;
			if (State != EState.None)
				return;

			bool isPractice = Runner.GameMode == GameMode.Single || (Runner.SessionInfo != null && Runner.SessionInfo.IsPracticeSession() == true);

			if (isPractice == true)
			{
				IsTeamMode = false;
				TeamSize = 0;
				Phase = EMatchPhase.Playing;
				_startTick = Runner.Tick;

				if (TimeLimit > 0f)
				{
					_endTimer = TickTimer.CreateFromSeconds(Runner, TimeLimit);
				}
			}
			else
			{
				TeamSize = Runner.SessionInfo != null ? Runner.SessionInfo.GetTeamSize() : 1;
				IsTeamMode = true;
				Phase = EMatchPhase.Warmup;
				_startTick = Runner.Tick;
				_warmupTimer = TickTimer.CreateFromSeconds(Runner, WARMUP_DURATION);
			}

			MaxPlayers = IsTeamMode == true ? TeamSize * 2 : 1;
			WinningTeam = TEAM_NONE;
			Team1Score = 0;
			Team2Score = 0;

			if (_useShrinkingArea == true && HasStateAuthority == true)
			{
				_shrinkingArea = Runner.SimulationUnityScene.GetComponent<ShrinkingArea>();
				if (_shrinkingArea != null && HasStateAuthority == true)
				{
					_shrinkingArea.Activate();

					_shrinkingArea.ShrinkingAnnounced += OnShrinkingAreaAnnounced;
				}
			}

			Runner.SimulationUnityScene.GetComponents(_allSpawnPoints);

			for (int i = 0; i < _allSpawnPoints.Count; i++)
			{
				if (_allSpawnPoints[i].SpawnEnabled == true)
				{
					_availableSpawnPoints.Add(_allSpawnPoints[i]);
				}
			}

			ComputeTeamSpawnPoints();

			if (_shrinkingArea != null && HasStateAuthority == true)
			{
				OnShrinkingAreaAnnounced(_shrinkingArea.Center, _shrinkingArea.Radius);
			}

			State = EState.Active;

			OnActivate();
		}

		public void AgentDeath(Agent victim, HitData hitData)
		{
			if (Runner.IsServer == false)
				return;
			if (State != EState.Active || Phase != EMatchPhase.Playing)
				return;

			var victimRef        = victim.Object.InputAuthority;
			var victimBotID      = victim.BotID;
			var victimPlayer     = Context.NetworkGame.GetPlayerByAgent(victim);
			var victimStatistics = victimPlayer != null ? victimPlayer.Statistics : default;

			var respawnTime = GetRespawnTime(victimStatistics);
			if (respawnTime >= 0f)
			{
				var respawnTimer = TickTimer.CreateFromSeconds(Runner, respawnTime);
				victimStatistics.RespawnTimer = respawnTimer;
				_respawnRequests.Enqueue(new RespawnRequest()
				{
					PlayerRef = victimRef,
					BotID     = victimBotID,
					Timer     = respawnTimer,
				});
			}
			else
			{
				victimStatistics.IsEliminated = true;
			}

			victimStatistics.IsAlive           = false;
			victimStatistics.Deaths           += 1;
			victimStatistics.Score            += ScorePerDeath;
			victimStatistics.KillsWithoutDeath = 0;

			Player killerPlayer = null;
			if (hitData.InstigatorAgent != null)
			{
				killerPlayer = Context.NetworkGame.GetPlayerByAgent(hitData.InstigatorAgent.GetComponent<Agent>());
			}
			if (killerPlayer == null && (hitData.InstigatorRef.IsRealPlayer == true || hitData.InstigatorBotID > 0))
			{
				killerPlayer = Context.NetworkGame.GetPlayer(hitData.InstigatorRef, hitData.InstigatorBotID);
			}

			var killerStatistics = killerPlayer != null ? killerPlayer.Statistics : default;

			if (killerPlayer == victimPlayer || (hitData.InstigatorRef == victimRef && hitData.InstigatorBotID == victimBotID))
			{
				victimStatistics.Score += ScorePerSuicide;
			}
			else if (killerPlayer != null)
			{
				killerStatistics.Kills += 1;
				killerStatistics.Score += ScorePerKill;
				killerStatistics.KillsWithoutDeath += 1;

				if (killerStatistics.KillsInRowCooldown.Expired(Runner) == false)
				{
					killerStatistics.KillsInRow += 1;
				}
				else
				{
					killerStatistics.KillsInRow = 1;
				}

				killerStatistics.KillsInRowCooldown = TickTimer.CreateFromSeconds(Runner, _maxKillInRowDelay);

				if (IsTeamMode == true)
				{
					if (killerPlayer.TeamID == TEAM_BLUE)
					{
						Team1Score += ScorePerKill;
					}
					else if (killerPlayer.TeamID == TEAM_RED)
					{
						Team2Score += ScorePerKill;
					}
				}
			}

			AgentDeath(ref victimStatistics, ref killerStatistics);

			if (victimPlayer != null)
			{
				victimPlayer.UpdateStatistics(victimStatistics);
			}

			if (killerPlayer != null && killerPlayer != victimPlayer)
			{
				killerPlayer.UpdateStatistics(killerStatistics);
			}

			RecalculatePositions();

			var killData = new KillData()
			{
				KillerRef    = killerStatistics.PlayerRef,
				KillerBotID  = killerStatistics.BotID,
				KillerTeamID = killerStatistics.TeamID,
				VictimRef    = victimStatistics.PlayerRef,
				VictimBotID  = victimStatistics.BotID,
				VictimTeamID = victimStatistics.TeamID,
				Headshot     = hitData.IsCritical,
				HitType      = hitData.HitType,
			};

			RPC_AgentDeath(killData);

			if (victimStatistics.IsEliminated == true)
			{
				RPC_PlayerEliminated(victimRef, victimBotID);
			}

			CheckWinCondition();
		}

		public Transform GetRandomSpawnPoint(float minDistanceFromAgents)
		{
			if (_availableSpawnPoints.SafeCount() == 0)
				return null;

			while (minDistanceFromAgents > 1.0f)
			{
				float minSqrDistanceFromAgents = minDistanceFromAgents * minDistanceFromAgents;

				for (int i = 0, count = Mathf.Min(5 + _availableSpawnPoints.Count, 25); i < count; ++i)
				{
					Transform spawnPoint = _availableSpawnPoints.GetRandom().transform;
					bool      isValid    = true;

					foreach (var player in Context.NetworkGame.ActivePlayers)
					{
						if (player == null)
							continue;

						var agent = player.ActiveAgent;
						if (agent == null)
							continue;

						if (Vector3.SqrMagnitude(agent.transform.position - spawnPoint.position) < minSqrDistanceFromAgents)
						{
							isValid = false;
							break;
						}
					}

					if (isValid == true)
						return spawnPoint;
				}

				minDistanceFromAgents *= 0.5f;
			}

			return _availableSpawnPoints.GetRandom().transform;
		}

		public void TeleportAgentToSafeSpawn(Agent agent)
		{
			if (HasStateAuthority == false || agent == null)
				return;

			Transform spawnPoint = GetRandomSpawnPointForTeam(agent.TeamID, 20f);
			if (spawnPoint != null)
			{
				agent.Character.CharacterController.SetPosition(spawnPoint.position);
				agent.Character.CharacterController.SetLookRotation(spawnPoint.rotation);
			}
		}

		public void ChangeSpectatorTarget(bool next)
		{
			var activePlayers = Context.NetworkGame.ActivePlayers;
			if (activePlayers.Count == 0)
				return;

			var localPlayer = Context.NetworkGame.GetPlayer(Context.LocalPlayerRef);
			if (localPlayer == null)
				return;

			var candidates = ListPool.Get<Player>(16);
			for (int i = 0; i < activePlayers.Count; i++)
			{
				var p = activePlayers[i];
				if (p == null || p.Statistics.IsEliminated == true)
					continue;

				candidates.Add(p);
			}

			if (candidates.Count == 0)
			{
				ListPool.Return(candidates);
				return;
			}

			int currentIndex = candidates.FindIndex(p =>
				(Context.ObservedAgent != null && p.ActiveAgent == Context.ObservedAgent) ||
				(p.IsBot == false && p.Object.InputAuthority == Context.ObservedPlayerRef));

			int nextIndex = currentIndex < 0 ? 0 : (currentIndex + (next ? 1 : -1) + candidates.Count) % candidates.Count;
			var target = candidates[nextIndex];

			localPlayer.SetObservedPlayer(target.Object.InputAuthority, target.BotID);
			ListPool.Return(candidates);
		}

		public void PlayerJoined(Player player)
		{
			if (IsTeamMode == true && player.TeamID == TEAM_NONE)
			{
				byte assignedTeam = PickBalancedTeamForNewPlayer();
				player.SetTeam(assignedTeam);
			}

			var statistics = player.Statistics;
			statistics.TeamID = player.TeamID;
			statistics.BotID = player.BotID;

			if (Phase == EMatchPhase.Playing)
			{
				PreparePlayerStatistics(ref statistics);
			}

			player.UpdateStatistics(statistics);

			if (statistics.IsEliminated == false)
			{
				TrySpawnAgent(player);
			}

			RecalculatePositions();

			RPC_PlayerJoinedGame(player.Object.InputAuthority, player.BotID);
		}

		public void PlayerLeft(Player player)
		{
			if (Runner.IsServer == false)
				return;
			if (State == EState.Finished)
				return;

			player.DespawnAgent();

			RecalculatePositions();

			string nickname = player.Nickname;
			if (nickname.HasValue() == false)
			{
				nickname = "Unknown";
			}

			RPC_PlayerLeftGame(player.Object.InputAuthority, nickname);

			if (Phase == EMatchPhase.Playing)
			{
				CheckWinCondition();
			}
		}

		public void StopGame()
		{
			if (HasStateAuthority == false)
			{
				Global.Networking.StopGame();
				return;
			}

			StartCoroutine(StopGameCoroutine());
		}

		// NetworkBehaviour INTERFACE

		public override void Spawned()
		{
			Context.GameplayMode = this;
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			if (_shrinkingArea != null)
			{
				_shrinkingArea.ShrinkingAnnounced -= OnShrinkingAreaAnnounced;
			}
		}

		public override void FixedUpdateNetwork()
		{
			if (HasStateAuthority == false)
				return;

			switch (State)
			{
				case EState.Active:   FixedUpdateNetwork_Active();   break;
				case EState.Finished: FixedUpdateNetwork_Finished(); break;
			}
		}

		// GameplayMode INTERFACE

		protected virtual void OnActivate() { }
		protected virtual void OnMatchStarted()
		{
			SpawnAllTeamsAtMatchStart();
		}

		protected virtual void TrySpawnAgent(Player player)
		{
			Transform spawnPoint = Phase == EMatchPhase.Playing && IsTeamMode == true
				? GetRandomSpawnPointForTeam(player.TeamID, 40.0f)
				: GetRandomSpawnPoint(60.0f);

			var spawnPosition = spawnPoint != null ? spawnPoint.position : Vector3.zero;
			var spawnRotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

			SpawnAgent(player, spawnPosition, spawnRotation);
		}

		protected virtual void AgentDeath(ref PlayerStatistics victimStatistics, ref PlayerStatistics killerStatistics)
		{
		}

		protected virtual void PreparePlayerStatistics(ref PlayerStatistics playerStatistics)
		{
		}

		protected virtual void SortPlayers(List<PlayerStatistics> allStatistics)
		{
			allStatistics.Sort(_playerComparer);
		}

		protected virtual float GetRespawnTime(PlayerStatistics playerStatistics)
		{
			return RespawnTime;
		}

		protected abstract void CheckWinCondition();

		// PROTECTED METHODS

		protected Agent SpawnAgent(PlayerRef playerRef, Vector3 position, Quaternion rotation)
		{
			var player = Context.NetworkGame.GetPlayer(playerRef);
			return SpawnAgent(player, position, rotation);
		}

		protected Agent SpawnAgent(Player player, Vector3 position, Quaternion rotation)
		{
			if (player == null || player.AgentPrefab.IsValid == false)
			{
				throw new InvalidOperationException(nameof(player.AgentPrefab));
			}

			PlayerRef inputAuthority = player.IsBot == true ? PlayerRef.None : player.Object.InputAuthority;
			byte botId = player.BotID;
			byte teamId = player.TeamID;

			var agentObject = Runner.Spawn(player.AgentPrefab, position, rotation, inputAuthority, onBeforeSpawned: (runner, obj) =>
			{
				var spawnedAgent = obj.GetComponent<Agent>();
				spawnedAgent.BotID = botId;
				spawnedAgent.TeamID = teamId;
			});

			var agent = agentObject.GetComponent<Agent>();

			if (inputAuthority.IsRealPlayer == true)
			{
				Runner.SetPlayerAlwaysInterested(inputAuthority, agentObject, true);
			}

			var statistics          = player.Statistics;
			statistics.IsAlive      = true;
			statistics.RespawnTimer = default;
			statistics.TeamID       = teamId;
			statistics.BotID        = botId;

			player.UpdateStatistics(statistics);
			player.SetActiveAgent(agent);

			return agent;
		}

		protected void SetWinningTeam(byte teamId)
		{
			if (HasStateAuthority == true)
			{
				WinningTeam = teamId;
			}
		}

		protected void FinishGameplay()
		{
			if (State != EState.Active)
				return;
			if (Runner.IsServer == false)
				return;

			if (IsTeamMode == true && WinningTeam == TEAM_NONE)
			{
				if (Team1Score > Team2Score) WinningTeam = TEAM_BLUE;
				else if (Team2Score > Team1Score) WinningTeam = TEAM_RED;
			}

			Phase = EMatchPhase.Finished;
			State = EState.Finished;
			if (Runner.SessionInfo != null && Runner.SessionInfo.IsValid == true)
			{
				Runner.SessionInfo.IsOpen = false;
			}

			if (Application.isBatchMode == true)
			{
				StartCoroutine(ShutdownCoroutine());
			}
		}

		protected void SetSpectatorTargetToBestPlayer(Player spectatorPlayer)
		{
			var bestPlayer = PlayerRef.None;
			byte bestBotId = 0;
			int bestPosition = int.MaxValue;

			foreach (var player in Context.NetworkGame.ActivePlayers)
			{
				if (player == null)
					continue;

				var statistics = player.Statistics;
				if (statistics.IsEliminated == true)
					continue;

				bool sameTeam = IsTeamMode == true && spectatorPlayer.TeamID > 0 && player.TeamID == spectatorPlayer.TeamID;
				int position = (statistics.Position > 0 ? statistics.Position : 1000) - (sameTeam ? 500 : 0);

				if (position < bestPosition)
				{
					bestPlayer = statistics.PlayerRef;
					bestBotId = statistics.BotID;
					bestPosition = position;
				}
			}

			spectatorPlayer.SetObservedPlayer(bestPlayer, bestBotId);
		}

		// PRIVATE METHODS

		private void FixedUpdateNetwork_Active()
		{
			if (Phase == EMatchPhase.Warmup)
			{
				if (_warmupTimer.ExpiredOrNotRunning(Runner) == true)
				{
					StartRealMatch();
				}

				return;
			}

			while (_respawnRequests.Count > 0)
			{
				var respawnRequest = _respawnRequests.Peek();
				if (respawnRequest.Timer.Expired(Runner) == false)
					break;

				_respawnRequests.Dequeue();
				Respawn(respawnRequest.PlayerRef, respawnRequest.BotID);
			}

			if (_endTimer.Expired(Runner) == true)
			{
				FinishGameplay();
			}
		}

		private void FixedUpdateNetwork_Finished()
		{
		}

		private void Respawn(PlayerRef playerRef, byte botId)
		{
			var player = Context.NetworkGame.GetPlayer(playerRef, botId);
			if (player == null)
				return; // Player is not present anymore

			player.DespawnAgent();

			TrySpawnAgent(player);
		}

		private void StartRealMatch()
		{
			Phase = EMatchPhase.Playing;
			_startTick = Runner.Tick;
			_respawnRequests.Clear();

			Team1Score = 0;
			Team2Score = 0;
			WinningTeam = TEAM_NONE;

			if (TimeLimit > 0f)
			{
				_endTimer = TickTimer.CreateFromSeconds(Runner, TimeLimit);
			}

			if (Runner.SessionInfo != null && Runner.SessionInfo.IsValid == true && Runner.GameMode != GameMode.Single)
			{
				Runner.SessionInfo.IsOpen = false;
			}

			// Collect connected human players and reset warmup agents
			var humans = ListPool.Get<Player>(16);
			foreach (var p in Context.NetworkGame.ActivePlayers)
			{
				if (p == null) continue;
				p.DespawnAgent();
				if (p.IsBot == false && p.Object != null && p.Object.InputAuthority.IsRealPlayer == true)
				{
					humans.Add(p);
				}
			}

			// Distribute human players evenly between Team Blue (1) and Team Red (2)
			int team1Count = 0;
			int team2Count = 0;

			for (int i = 0; i < humans.Count; i++)
			{
				byte team = (i % 2 == 0) ? TEAM_BLUE : TEAM_RED;
				if (team == TEAM_BLUE && team1Count >= TeamSize) team = TEAM_RED;
				if (team == TEAM_RED && team2Count >= TeamSize) team = TEAM_BLUE;

				humans[i].SetTeam(team);
				if (team == TEAM_BLUE) team1Count++;
				else team2Count++;
			}

			ListPool.Return(humans);

			// Fill empty slots on both teams with AI Bots
			int team1BotsNeeded = Mathf.Max(0, TeamSize - team1Count);
			int team2BotsNeeded = Mathf.Max(0, TeamSize - team2Count);

			byte nextBotId = 1;
			for (int i = 0; i < team1BotsNeeded; i++)
			{
				SpawnTeamBot(nextBotId++, TEAM_BLUE);
			}

			for (int i = 0; i < team2BotsNeeded; i++)
			{
				SpawnTeamBot(nextBotId++, TEAM_RED);
			}

			// Refresh ActivePlayers list after bot spawning and reset all stats cleanly
			var allParticipants = ListPool.Get<Player>(16);
			Runner.GetAllBehaviours<Player>(allParticipants);

			for (int i = 0; i < allParticipants.Count; i++)
			{
				var p = allParticipants[i];
				if (p == null || (p.IsBot == false && p.IsSynchronized == false))
					continue;

				var stats = new PlayerStatistics();
				stats.PlayerRef = p.IsBot ? PlayerRef.None : p.Object.InputAuthority;
				stats.BotID     = p.BotID;
				stats.TeamID    = p.TeamID;

				PreparePlayerStatistics(ref stats);
				p.UpdateStatistics(stats);
			}

			ListPool.Return(allParticipants);

			RecalculatePositions();

			OnMatchStarted();

			RPC_MatchStarted();
		}

		private void SpawnTeamBot(byte botId, byte teamId)
		{
			string nickname = BOT_CALLSIGNS[(botId - 1) % BOT_CALLSIGNS.Length];
			NetworkPrefabRef botAgentPrefab = PickBotAgentPrefab(botId);

			var botPlayer = Context.NetworkGame.SpawnBot(botId, nickname, botAgentPrefab, teamId);
			if (botPlayer != null && Context.NetworkGame.ActivePlayers.Contains(botPlayer) == false)
			{
				Context.NetworkGame.ActivePlayers.Add(botPlayer);
				Context.NetworkGame.ActivePlayerCount = Context.NetworkGame.ActivePlayers.Count;
			}
		}

		private NetworkPrefabRef PickBotAgentPrefab(byte botId)
		{
			var agents = Context.Settings.Agent.Agents;
			var validSetups = ListPool.Get<AgentSetup>(8);

			for (int i = 0; i < agents.Length; i++)
			{
				var setup = agents[i];
				if (setup == null || setup.AgentPrefab.IsValid == false)
					continue;

				// Avoid using ultra-heavy 2.5M poly Hi3D mesh for bots to preserve smooth multiplayer framerate
				if (setup.ID == "Agent.Hi3D")
					continue;

				validSetups.Add(setup);
			}

			NetworkPrefabRef chosen = default;
			if (validSetups.Count > 0)
			{
				chosen = validSetups[(botId - 1 + UnityEngine.Random.Range(0, validSetups.Count)) % validSetups.Count].AgentPrefab;
			}
			else if (agents.Length > 0)
			{
				chosen = agents[0].AgentPrefab;
			}

			ListPool.Return(validSetups);
			return chosen;
		}

		private void SpawnAllTeamsAtMatchStart()
		{
			var allPlayers = ListPool.Get<Player>(16);
			Runner.GetAllBehaviours<Player>(allPlayers);

			int team1Slot = 0;
			int team2Slot = 0;

			for (int i = 0; i < allPlayers.Count; i++)
			{
				var p = allPlayers[i];
				if (p == null || (p.IsBot == false && p.IsSynchronized == false))
					continue;

				if (p.Statistics.IsEliminated == true)
					continue;

				Transform sp;
				if (p.TeamID == TEAM_RED)
				{
					sp = GetTeamSpawnPoint(TEAM_RED, team2Slot++);
				}
				else
				{
					sp = GetTeamSpawnPoint(TEAM_BLUE, team1Slot++);
				}

				Vector3 pos = sp != null ? sp.position : Vector3.zero;
				Quaternion rot = sp != null ? sp.rotation : Quaternion.identity;

				// Slight lateral spread when multiple teammates share a spawn point
				int slotInTeam = (p.TeamID == TEAM_RED ? team2Slot - 1 : team1Slot - 1);
				if (slotInTeam > 0)
				{
					float angle = slotInTeam * 1.57f;
					pos += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.5f;
				}

				SpawnAgent(p, pos, rot);
			}

			ListPool.Return(allPlayers);
		}

		private byte PickBalancedTeamForNewPlayer()
		{
			int team1Count = 0;
			int team2Count = 0;

			foreach (var p in Context.NetworkGame.ActivePlayers)
			{
				if (p == null || p.IsBot == true)
					continue;

				if (p.TeamID == TEAM_BLUE) team1Count++;
				else if (p.TeamID == TEAM_RED) team2Count++;
			}

			return team1Count <= team2Count ? TEAM_BLUE : TEAM_RED;
		}

		private void ComputeTeamSpawnPoints()
		{
			_team1SpawnPoints.Clear();
			_team2SpawnPoints.Clear();

			if (_availableSpawnPoints.Count == 0)
				return;

			if (_availableSpawnPoints.Count == 1)
			{
				_team1SpawnPoints.Add(_availableSpawnPoints[0]);
				_team2SpawnPoints.Add(_availableSpawnPoints[0]);
				return;
			}

			int bestA = 0;
			int bestB = 1;
			float maxDistSqr = -1f;

			for (int i = 0; i < _availableSpawnPoints.Count; i++)
			{
				Vector3 posI = _availableSpawnPoints[i].transform.position;
				for (int j = i + 1; j < _availableSpawnPoints.Count; j++)
				{
					Vector3 delta = _availableSpawnPoints[j].transform.position - posI;
					delta.y = 0f;
					float d = delta.sqrMagnitude;
					if (d > maxDistSqr)
					{
						maxDistSqr = d;
						bestA = i;
						bestB = j;
					}
				}
			}

			Vector3 anchorA = _availableSpawnPoints[bestA].transform.position;
			Vector3 anchorB = _availableSpawnPoints[bestB].transform.position;

			for (int i = 0; i < _availableSpawnPoints.Count; i++)
			{
				var sp = _availableSpawnPoints[i];
				Vector3 deltaA = sp.transform.position - anchorA;
				deltaA.y = 0f;
				Vector3 deltaB = sp.transform.position - anchorB;
				deltaB.y = 0f;
				float dA = deltaA.sqrMagnitude;
				float dB = deltaB.sqrMagnitude;

				if (dA <= dB) _team1SpawnPoints.Add(sp);
				else _team2SpawnPoints.Add(sp);
			}

			if (_team1SpawnPoints.Count == 0) _team1SpawnPoints.Add(_availableSpawnPoints[bestA]);
			if (_team2SpawnPoints.Count == 0) _team2SpawnPoints.Add(_availableSpawnPoints[bestB]);
		}

		private Transform GetTeamSpawnPoint(byte teamId, int slotIndex)
		{
			var list = teamId == TEAM_RED ? _team2SpawnPoints : _team1SpawnPoints;
			if (list.Count == 0) list = _availableSpawnPoints;
			if (list.Count == 0) return null;

			return list[Mathf.Abs(slotIndex) % list.Count].transform;
		}

		private Transform GetRandomSpawnPointForTeam(byte teamId, float minDistanceFromEnemies)
		{
			var list = teamId == TEAM_RED ? _team2SpawnPoints : _team1SpawnPoints;
			if (list.Count == 0) list = _availableSpawnPoints;
			if (list.Count == 0) return null;

			while (minDistanceFromEnemies > 1.0f)
			{
				float minSqr = minDistanceFromEnemies * minDistanceFromEnemies;
				for (int i = 0, count = Mathf.Min(5 + list.Count, 20); i < count; ++i)
				{
					Transform sp = list.GetRandom().transform;
					bool valid = true;

					foreach (var p in Context.NetworkGame.ActivePlayers)
					{
						if (p == null || p.ActiveAgent == null) continue;
						if (teamId != TEAM_NONE && p.TeamID == teamId) continue;

						if (Vector3.SqrMagnitude(p.ActiveAgent.transform.position - sp.position) < minSqr)
						{
							valid = false;
							break;
						}
					}

					if (valid) return sp;
				}

				minDistanceFromEnemies *= 0.5f;
			}

			return list.GetRandom().transform;
		}

		private void RecalculatePositions()
		{
			var allStatistics = ListPool.Get<PlayerStatistics>(byte.MaxValue);

			foreach (var player in Context.NetworkGame.ActivePlayers)
			{
				if (player == null)
					continue;

				var statistics = player.Statistics;
				if (statistics.IsValid == false)
					continue;

				allStatistics.Add(statistics);
			}

			SortPlayers(allStatistics);

			for (int i = 0; i < allStatistics.Count; i++)
			{
				var statistics = allStatistics[i];

				statistics.Position = (byte)(i + 1);
				var player = Context.NetworkGame.GetPlayer(statistics);
				if (player != null)
				{
					player.UpdateStatistics(statistics);
				}
			}

			ListPool.Return(allStatistics);
		}

		private void OnShrinkingAreaAnnounced(Vector3 center, float radius)
		{
			_availableSpawnPoints.Clear();

			var radiusSqr = radius * radius;

			foreach (var spawnPoint in _allSpawnPoints)
			{
				if (spawnPoint.SpawnEnabled == false)
					continue;

				var direction = spawnPoint.transform.position - center;
				direction.y   = 0f;

				if (direction.sqrMagnitude <= radiusSqr)
				{
					_availableSpawnPoints.Add(spawnPoint);
				}
			}
		}

		private IEnumerator StopGameCoroutine()
		{
			RPC_StopGame();

			yield return new WaitForSecondsRealtime(0.25f);

			Global.Networking.StopGame();
		}

		private IEnumerator ShutdownCoroutine()
		{
			yield return new WaitForSecondsRealtime(20.0f);

			Debug.LogWarning("Shutting down...");
			Application.Quit();
		}

		// RPCs

		[Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
		public void RPC_AgentDeath(KillData killData)
		{
			OnAgentDeath?.Invoke(killData);
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
		public void RPC_PlayerEliminated(PlayerRef playerRef, byte botId)
		{
			OnPlayerEliminated?.Invoke(playerRef, botId);
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
		public void RPC_PlayerJoinedGame(PlayerRef playerRef, byte botId)
		{
			OnPlayerJoinedGame?.Invoke(playerRef, botId);
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
		public void RPC_MatchStarted()
		{
			OnMatchPhaseStarted?.Invoke();
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
		public void RPC_PlayerLeftGame(PlayerRef playerRef, string nickname)
		{
			OnPlayerLeftGame?.Invoke(nickname);
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.Proxies, Channel = RpcChannel.Reliable)]
		public void RPC_StopGame()
		{
			Global.Networking.StopGame(Networking.STATUS_SERVER_CLOSED);
		}

		// HELPERS

		private class DefaultPlayerComparer : IComparer<PlayerStatistics>
		{
			public int Compare(PlayerStatistics x, PlayerStatistics y)
			{
				return y.Score.CompareTo(x.Score);
			}
		}
	}
}
