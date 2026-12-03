using Fusion;

namespace TPSBR
{
	public static class SessionInfoExtensions
	{
		public static string GetDisplayName(this SessionInfo info)
		{
			if (info == null)
				return string.Empty;

			if (info.Properties != null && info.Properties.TryGetValue(Networking.DISPLAY_NAME_KEY, out SessionProperty name) == true)
				return name;

			return info.Name;
		}

		public static bool HasMap(this SessionInfo info)
		{
			return info != null && info.Properties != null && info.Properties.ContainsKey(Networking.MAP_KEY);
		}

		public static MapSetup GetMapSetup(this SessionInfo info)
		{
			if (info == null || info.Properties == null)
				return null;

			if (info.Properties.TryGetValue(Networking.MAP_KEY, out SessionProperty mapIndex) == false)
				return null;

			return mapIndex >= 0 ? Global.Settings.Map.Maps[mapIndex] : null;
		}

		public static EGameplayType GetGameplayType(this SessionInfo info)
		{
			if (info == null || info.Properties == null)
				return EGameplayType.None;

			if (info.Properties.TryGetValue(Networking.TYPE_KEY, out SessionProperty type) == false)
				return EGameplayType.None;

			return (EGameplayType)(int)type;
		}

		public static GameMode GetGameMode(this SessionInfo info)
		{
			if (info == null || info.Properties == null)
				return default;

			if (info.Properties.TryGetValue(Networking.MODE_KEY, out SessionProperty mode) == false)
				return default;

			return (GameMode)(int)mode;
		}

		public static int GetTeamSize(this SessionInfo info)
		{
			if (info == null)
				return 1;

			if (info.Properties != null && info.Properties.TryGetValue(Networking.TEAM_SIZE_KEY, out SessionProperty teamSize) == true)
				return UnityEngine.Mathf.Clamp((int)teamSize, 1, 4);

			int maxPlayers = info.MaxPlayers;
			if (info.GetGameMode() == GameMode.Server && maxPlayers > 1)
			{
				maxPlayers -= 1;
			}

			return UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Max(1, maxPlayers / 2), 1, 4);
		}

		public static bool IsPracticeSession(this SessionInfo info)
		{
			if (info == null || info.Properties == null)
				return false;

			if (info.Properties.TryGetValue(Networking.PRACTICE_KEY, out SessionProperty practice) == true)
				return (int)practice != 0;

			return false;
		}
	}
}
