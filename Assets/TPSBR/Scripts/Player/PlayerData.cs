using System;
using System.Diagnostics;
using Fusion;
using UnityEngine;

namespace TPSBR
{
	public interface IPlayer
	{
		string           UserID      { get; }
		string           Nickname    { get; }
		NetworkPrefabRef AgentPrefab { get; }
	}

	public class PlayerData : IPlayer
	{
		// PUBLIC MEMBERS

		public string           UserID          => _userID;
		public NetworkPrefabRef AgentPrefab     => GetAgentPrefab();
		public string           Nickname        { get { return _nickname; } set { _nickname = value; IsDirty = true; } }
		public string           AgentID         { get { return _agentID; } set { _agentID = value; IsDirty = true; } }
		public int              Coins           { get { return _coins > 0 ? _coins : 2500; } set { _coins = value; IsDirty = true; } }
		public string           UnlockedAgents  { get { return _unlockedAgents.HasValue() ? _unlockedAgents : "Agent.Marine"; } set { _unlockedAgents = value; IsDirty = true; } }

		public bool             IsDirty         { get; private set; }

		// PRIVATE MEMBERS

		[SerializeField]
		private string _userID;
		[SerializeField]
		private string _nickname;
		[SerializeField]
		private string _agentID;
		[SerializeField]
		private int _coins = 2500;
		[SerializeField]
		private string _unlockedAgents = "Agent.Marine";

		[SerializeField]
		private bool _isLocked;
		[SerializeField]
		private int _lastProcessID;

		// CONSTRUCTORS

		public PlayerData(string userID)
		{
			_userID = userID;
		}

		// PUBLIC METHODS

		public bool IsAgentUnlocked(string agentID)
		{
			if (agentID.HasValue() == false)
				return false;
			if (agentID == "Agent.Marine")
				return true;
			return UnlockedAgents.Contains(agentID);
		}

		public void UnlockAgent(string agentID)
		{
			if (IsAgentUnlocked(agentID) == true)
				return;
			UnlockedAgents = $"{UnlockedAgents},{agentID}";
		}

		public bool SpendCoins(int amount)
		{
			if (Coins < amount)
				return false;
			Coins -= amount;
			return true;
		}

		public void AddCoins(int amount)
		{
			Coins += amount;
		}

		public void ClearDirty()
		{
			IsDirty = false;
		}

		public bool IsLocked(bool checkProcess = true)
		{
			if (_isLocked == false)
				return false;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
			if (checkProcess == true)
			{
				try
				{
					var process = Process.GetProcessById(_lastProcessID);
				}
				catch (Exception)
				{
					// Process not running
					return false;
				}
			}

			return true;
#else
			// Process.GetProcessById is not supported on IL2CPP outside Windows (the SafeHandle
			// finalizer crashes the player), so assume the previous instance is no longer running
			return false;
#endif
		}

		public void Lock()
		{
			// When running multiple instances of the game on same machine we want to lock used player data

			_isLocked = true;
			_lastProcessID = Process.GetCurrentProcess().Id;
		}

		public void Unlock()
		{
			_isLocked = false;
		}

		// PRIVATE METHODS

		private NetworkPrefabRef GetAgentPrefab()
		{
			if (_agentID.HasValue() == false)
				return default;

			var setup = Global.Settings.Agent.GetAgentSetup(_agentID);
			return setup != null ? setup.AgentPrefab : default;
		}
	}
}
