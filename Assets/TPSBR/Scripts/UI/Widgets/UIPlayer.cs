using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TPSBR.UI
{
	public class UIPlayer : UIBehaviour
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private TextMeshProUGUI _playerName;
		[SerializeField]
		private Image _playerIcon;

		// PUBLIC MEMBERS

		public void SetData(SceneContext context, IPlayer player)
		{
			if (player != null)
			{
				_playerName.text = player.Nickname;
			}

			if (_playerIcon != null)
			{
				AgentSetup agentSetup = null;
				if (player != null && context != null && context.Settings != null && context.Settings.Agent != null)
				{
					agentSetup = context.Settings.Agent.GetAgentSetup(player.AgentPrefab);

					if (agentSetup == null && context.PlayerData != null)
					{
						agentSetup = context.Settings.Agent.GetAgentSetup(context.PlayerData.AgentPrefab);
						if (agentSetup == null && context.PlayerData.AgentID.HasValue())
						{
							agentSetup = context.Settings.Agent.GetAgentSetup(context.PlayerData.AgentID);
						}
					}
				}

				if (agentSetup == null && context != null && context.Settings != null && context.Settings.Agent != null)
				{
					agentSetup = context.Settings.Agent.GetAgentSetup("Agent.Marine");
				}

				Sprite sprite = agentSetup != null ? agentSetup.Icon : null;

				_playerIcon.sprite = sprite;
				_playerIcon.SetActive(sprite != null);

				// Ensure the parent avatar container (Player / Mask) is active so the character's face (modhu) is clearly visible on the HUD!
				Transform parent = _playerIcon.transform.parent;
				while (parent != null && parent != transform)
				{
					parent.gameObject.SetActive(sprite != null);
					parent = parent.parent;
				}
			}
		}
	}
}
