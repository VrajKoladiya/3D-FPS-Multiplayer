using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

namespace TPSBR.UI
{
	public enum EShopCategory
	{
		Agents,
		Weapons,
		Bundles
	}

	[Serializable]
	public class ShopItem
	{
		public string        ID;
		public string        DisplayName;
		public EShopCategory Category;
		public string        Description;
		public int           Price;
		public Sprite        Icon;
		public string        AssociatedAgentID;
	}

	public class UIShopView : UICloseView
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private CinemachineCamera _camera;

		[Header("Category Tabs")]
		[SerializeField]
		private UIButton _agentsTabButton;
		[SerializeField]
		private UIButton _weaponsTabButton;
		[SerializeField]
		private UIButton _bundlesTabButton;

		[Header("Currency & Header")]
		[SerializeField]
		private TextMeshProUGUI _playerCoinsText;
		[SerializeField]
		private TextMeshProUGUI _headerTitleText;

		[Header("Item Detail Panel")]
		[SerializeField]
		private TextMeshProUGUI _itemNameText;
		[SerializeField]
		private TextMeshProUGUI _itemCategoryText;
		[SerializeField]
		private TextMeshProUGUI _itemDescriptionText;
		[SerializeField]
		private TextMeshProUGUI _itemPriceText;
		[SerializeField]
		private UIButton _actionButton;
		[SerializeField]
		private TextMeshProUGUI _actionButtonText;

		[Header("Scroll / Items Container")]
		[SerializeField]
		private Transform _itemsContainer;
		[SerializeField]
		private GameObject _shopItemCardPrefab;

		[Header("Audio Feedback")]
		[SerializeField]
		private AudioSetup _purchaseSound;
		[SerializeField]
		private AudioSetup _equipSound;

		[Header("Item Icons")]
		[SerializeField]
		private Sprite _rifleIcon;
		[SerializeField]
		private Sprite _sniperIcon;
		[SerializeField]
		private Sprite _shotgunIcon;
		[SerializeField]
		private Sprite _smgIcon;
		[SerializeField]
		private Sprite _katanaIcon;
		[SerializeField]
		private Sprite _handgunIcon;
		[SerializeField]
		private Sprite _browningIcon;
		[SerializeField]
		private Sprite _fragIcon;
		[SerializeField]
		private Sprite _smokeIcon;
		[SerializeField]
		private Sprite _bundleIcon;

		private EShopCategory _currentCategory = EShopCategory.Agents;
		private ShopItem _selectedItem;
		private readonly List<ShopItem> _catalog = new List<ShopItem>();
		private readonly List<GameObject> _spawnedCards = new List<GameObject>();

		// UIVIEW INTERFACE

		protected override void OnInitialize()
		{
			base.OnInitialize();

			BuildCatalog();

			if (_agentsTabButton != null)
				_agentsTabButton.onClick.AddListener(() => SwitchCategory(EShopCategory.Agents));

			if (_weaponsTabButton != null)
				_weaponsTabButton.onClick.AddListener(() => SwitchCategory(EShopCategory.Weapons));

			if (_bundlesTabButton != null)
				_bundlesTabButton.onClick.AddListener(() => SwitchCategory(EShopCategory.Bundles));

			if (_actionButton != null)
				_actionButton.onClick.AddListener(OnActionButtonClicked);
		}

		protected override void OnDeinitialize()
		{
			if (_agentsTabButton != null)
				_agentsTabButton.onClick.RemoveAllListeners();

			if (_weaponsTabButton != null)
				_weaponsTabButton.onClick.RemoveAllListeners();

			if (_bundlesTabButton != null)
				_bundlesTabButton.onClick.RemoveAllListeners();

			if (_actionButton != null)
				_actionButton.onClick.RemoveAllListeners();

			base.OnDeinitialize();
		}

		protected override void OnOpen()
		{
			base.OnOpen();

			if (_camera != null)
			{
				_camera.enabled = true;
			}

			UpdateCurrencyDisplay();
			SwitchCategory(_currentCategory);
		}

		protected override void OnClose()
		{
			if (_camera != null)
			{
				_camera.enabled = false;
			}

			// Restore currently selected player agent preview
			if (Context != null && Context.PlayerPreview != null && Context.PlayerData != null)
			{
				Context.PlayerPreview.ShowAgent(Context.PlayerData.AgentID);
			}

			base.OnClose();
		}

		// PUBLIC METHODS

		public void SelectItem(ShopItem item)
		{
			if (item == null) return;
			_selectedItem = item;

			// Update visual selection frame on all cards
			var items = _catalog.FindAll(t => t.Category == _currentCategory);
			for (int i = 0; i < _spawnedCards.Count && i < items.Count; i++)
			{
				UpdateCardSelectionState(_spawnedCards[i], items[i] == _selectedItem);
			}

			// 3D Live Character Preview if it's an agent
			if (item.Category == EShopCategory.Agents && item.AssociatedAgentID.HasValue())
			{
				if (Context != null && Context.PlayerPreview != null)
				{
					Context.PlayerPreview.ShowAgent(item.AssociatedAgentID);
				}
			}

			UpdateDetailPanel();
		}

		// PRIVATE METHODS

		private void SwitchCategory(EShopCategory category)
		{
			_currentCategory = category;
			RefreshItemsList();

			// Auto select first item in category
			var first = _catalog.Find(t => t.Category == _currentCategory);
			if (first != null)
			{
				SelectItem(first);
			}
		}

		private void RefreshItemsList()
		{
			// Clear previous cards
			for (int i = 0; i < _spawnedCards.Count; i++)
			{
				if (_spawnedCards[i] != null)
					Destroy(_spawnedCards[i]);
			}
			_spawnedCards.Clear();

			if (_itemsContainer == null) return;

			var items = _catalog.FindAll(t => t.Category == _currentCategory);
			foreach (var item in items)
			{
				GameObject card = null;
				if (_shopItemCardPrefab != null)
				{
					card = Instantiate(_shopItemCardPrefab, _itemsContainer);
				}
				else
				{
					card = CreateDefaultCard(item);
					card.transform.SetParent(_itemsContainer, false);
				}

				if (card != null)
				{
					SetupCard(card, item);
					_spawnedCards.Add(card);
				}
			}
		}

		private void SetupCard(GameObject card, ShopItem item)
		{
			var btn = card.GetComponentInChildren<Button>();
			if (btn != null)
			{
				btn.onClick.RemoveAllListeners();
				btn.onClick.AddListener(() => SelectItem(item));
			}

			// Update price badge
			var priceText = card.transform.Find("PriceBadge/Price")?.GetComponent<TextMeshProUGUI>();
			if (priceText != null)
			{
				priceText.text = item.Price == 0 ? "FREE" : $"{item.Price:N0}";
			}

			// Update icon
			var contentImg = card.transform.Find("Mask/Content")?.GetComponent<Image>();
			if (contentImg == null)
			{
				contentImg = card.GetComponentInChildren<Image>();
			}
			if (contentImg != null && item.Icon != null)
			{
				contentImg.sprite = item.Icon;
			}

			UpdateCardSelectionState(card, item == _selectedItem);
		}

		private void UpdateCardSelectionState(GameObject card, bool isSelected)
		{
			if (card == null) return;
			var sel = card.transform.Find("SelectedGroup")?.gameObject;
			var desel = card.transform.Find("DeselectedGroup")?.gameObject;

			if (sel != null) sel.SetActive(isSelected);
			if (desel != null) desel.SetActive(!isSelected);
		}

		private GameObject CreateDefaultCard(ShopItem item)
		{
			GameObject root = new GameObject($"Card_{item.ID}", typeof(RectTransform), typeof(Image), typeof(Button));
			var rt = root.GetComponent<RectTransform>();
			rt.sizeDelta = new Vector2(220, 110);

			var img = root.GetComponent<Image>();
			img.color = new Color(0.12f, 0.16f, 0.22f, 0.9f);

			GameObject textObj = new GameObject("Text_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
			textObj.transform.SetParent(root.transform, false);
			var titleTxt = textObj.GetComponent<TextMeshProUGUI>();
			titleTxt.text = $"{item.DisplayName}\n<size=70%>{(item.Price == 0 ? "FREE" : item.Price + " COINS")}</size>";
			titleTxt.alignment = TextAlignmentOptions.Center;
			titleTxt.fontSize = 20;
			titleTxt.color = Color.white;

			var textRt = textObj.GetComponent<RectTransform>();
			textRt.anchorMin = Vector2.zero;
			textRt.anchorMax = Vector2.one;
			textRt.offsetMin = Vector2.zero;
			textRt.offsetMax = Vector2.zero;

			return root;
		}

		private void UpdateDetailPanel()
		{
			if (_selectedItem == null) return;

			if (_itemNameText != null)
				_itemNameText.text = _selectedItem.DisplayName;

			if (_itemCategoryText != null)
				_itemCategoryText.text = _selectedItem.Category.ToString().ToUpper();

			if (_itemDescriptionText != null)
				_itemDescriptionText.text = _selectedItem.Description;

			bool isUnlocked = IsItemUnlocked(_selectedItem);
			bool isEquipped = IsItemEquipped(_selectedItem);

			if (_itemPriceText != null)
			{
				if (isEquipped)
					_itemPriceText.text = "<color=#4CD964>CURRENTLY EQUIPPED</color>";
				else if (isUnlocked)
					_itemPriceText.text = "<color=#5AC8FA>OWNED / UNLOCKED</color>";
				else
					_itemPriceText.text = _selectedItem.Price == 0 ? "<color=#4CD964>FREE</color>" : $"<color=#FFCC00>{_selectedItem.Price} COINS</color>";
			}

			if (_actionButtonText != null)
			{
				if (isEquipped)
				{
					_actionButtonText.text = "EQUIPPED";
					if (_actionButton != null) _actionButton.interactable = false;
				}
				else if (isUnlocked)
				{
					_actionButtonText.text = "EQUIP";
					if (_actionButton != null) _actionButton.interactable = true;
				}
				else
				{
					int playerCoins = Context != null && Context.PlayerData != null ? Context.PlayerData.Coins : 0;
					if (playerCoins >= _selectedItem.Price)
					{
						_actionButtonText.text = $"BUY ({_selectedItem.Price} COINS)";
						if (_actionButton != null) _actionButton.interactable = true;
					}
					else
					{
						_actionButtonText.text = "NOT ENOUGH COINS";
						if (_actionButton != null) _actionButton.interactable = false;
					}
				}
			}
		}

		private void OnActionButtonClicked()
		{
			if (_selectedItem == null || Context == null || Context.PlayerData == null) return;

			bool isUnlocked = IsItemUnlocked(_selectedItem);

			if (!isUnlocked)
			{
				// Purchase
				if (Context.PlayerData.SpendCoins(_selectedItem.Price))
				{
					if (_selectedItem.Category == EShopCategory.Agents)
					{
						Context.PlayerData.UnlockAgent(_selectedItem.AssociatedAgentID);
					}

					UpdateCurrencyDisplay();
					UpdateDetailPanel();
					RefreshItemsList();
				}
			}
			else
			{
				// Equip
				if (_selectedItem.Category == EShopCategory.Agents && _selectedItem.AssociatedAgentID.HasValue())
				{
					Context.PlayerData.AgentID = _selectedItem.AssociatedAgentID;
					UpdateDetailPanel();
					RefreshItemsList();
				}
			}
		}

		private bool IsItemUnlocked(ShopItem item)
		{
			if (item == null) return false;
			if (item.Price == 0) return true;
			if (Context == null || Context.PlayerData == null) return false;

			if (item.Category == EShopCategory.Agents)
			{
				return Context.PlayerData.IsAgentUnlocked(item.AssociatedAgentID);
			}

			// Weapons and bundles unlock check
			return true;
		}

		private bool IsItemEquipped(ShopItem item)
		{
			if (item == null || Context == null || Context.PlayerData == null) return false;

			if (item.Category == EShopCategory.Agents)
			{
				return Context.PlayerData.AgentID == item.AssociatedAgentID;
			}

			return false;
		}

		private void UpdateCurrencyDisplay()
		{
			int coins = Context != null && Context.PlayerData != null ? Context.PlayerData.Coins : 2500;
			if (_playerCoinsText != null)
			{
				_playerCoinsText.text = $"<color=#FFCC00><size=120%>✪</size></color> <b>{coins:N0}</b> COINS";
			}
		}

		private void BuildCatalog()
		{
			_catalog.Clear();

			// 1. Agents / Characters
			_catalog.Add(new ShopItem {
				ID = "shop_agent_marine",
				DisplayName = "Marine (The Beast)",
				Category = EShopCategory.Agents,
				Description = "Veteran war conflict survivor with high explosive specialization. Equipped with standard tactical battle armor.",
				Price = 0,
				AssociatedAgentID = "Agent.Marine"
			});

			_catalog.Add(new ShopItem {
				ID = "shop_agent_heretic",
				DisplayName = "The Heretic",
				Category = EShopCategory.Agents,
				Description = "Cinematic digital operative equipped with cybernetic prosthetic arm, tactical side pouch, and stealth agility.",
				Price = 1500,
				AssociatedAgentID = "Agent.TheHeretic"
			});

			_catalog.Add(new ShopItem {
				ID = "shop_agent_vanguard",
				DisplayName = "Vanguard Unit",
				Category = EShopCategory.Agents,
				Description = "Commander of the Frontline Tactical Strike Unit. Heavily armored in state-of-the-art ballistic composite plates.",
				Price = 1000,
				AssociatedAgentID = "Agent.Vanguard"
			});

			_catalog.Add(new ShopItem {
				ID = "shop_agent_exogray",
				DisplayName = "Exo Gray",
				Category = EShopCategory.Agents,
				Description = "Next-gen cybernetic operative fused with high-strength titanium exosuit and hyper-dense armor weaving.",
				Price = 2000,
				AssociatedAgentID = "Agent.Specter"
			});

			_catalog.Add(new ShopItem {
				ID = "shop_agent_soldier66",
				DisplayName = "Soldier 66",
				Category = EShopCategory.Agents,
				Description = "High-profile experimental hitman, half human and half machine, known for lethal unpredictable tactics.",
				Price = 1200,
				AssociatedAgentID = "Agent.Soldier"
			});

			// Populate Agent Icons from settings
			if (Context != null && Context.Settings != null && Context.Settings.Agent != null && Context.Settings.Agent.Agents != null)
			{
				foreach (var agentSetup in Context.Settings.Agent.Agents)
				{
					var item = _catalog.Find(t => t.AssociatedAgentID == agentSetup.ID);
					if (item != null)
					{
						item.Icon = agentSetup.Icon;
					}
				}
			}

			// 2. Weapons
			_catalog.Add(new ShopItem {
				ID = "shop_wpn_rifle",
				DisplayName = "Automatic Rifle 05-2",
				Category = EShopCategory.Weapons,
				Description = "Standard high-velocity military combat assault rifle. Reliable mid-range stopping power.",
				Price = 0,
				Icon = _rifleIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_sniper",
				DisplayName = "High-Caliber Sniper Rifle",
				Category = EShopCategory.Weapons,
				Description = "Heavy tactical sniper rifle with variable zoom scope. One-shot headshot lethal potential.",
				Price = 1800,
				Icon = _sniperIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_shotgun",
				DisplayName = "Combat Shotgun",
				Category = EShopCategory.Weapons,
				Description = "12-Gauge tactical combat shotgun with 8-pellet buckshot spread. Lethal point-blank room clearer.",
				Price = 1200,
				Icon = _shotgunIcon != null ? _shotgunIcon : _rifleIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_smg",
				DisplayName = "Tactical SMG",
				Category = EShopCategory.Weapons,
				Description = "880 RPM high-cadence rapid fire submachine gun. Blistering close-quarters shredder.",
				Price = 1000,
				Icon = _smgIcon != null ? _smgIcon : _rifleIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_tactical_handgun",
				DisplayName = "TAC-9 Combat Handgun",
				Category = EShopCategory.Weapons,
				Description = "Military 9x19mm tactical handgun with 15-round double-stack magazine, MIL-STD-1913 Picatinny rail, slide blowback recoil, and glowing tritium night sights.",
				Price = 800,
				Icon = _handgunIcon != null ? _handgunIcon : _smgIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_browning_hipower",
				DisplayName = "Browning Hi-Power Practical 9mm",
				Category = EShopCategory.Weapons,
				Description = "Iconic military sidearm featuring two-tone satin chrome frame, blued slide, external hammer strike action, tilting barrel lockup, and 13-round double-stack magazine.",
				Price = 950,
				Icon = _browningIcon != null ? _browningIcon : (_handgunIcon != null ? _handgunIcon : _smgIcon)
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_katana",
				DisplayName = "Tactical Katana",
				Category = EShopCategory.Weapons,
				Description = "Hand-forged folded Japanese Damascus steel with razor Hamon temper line and 2x2 twill carbon-fiber hilt. Devastating silent close-combat blade.",
				Price = 1500,
				Icon = _katanaIcon != null ? _katanaIcon : _rifleIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_frag",
				DisplayName = "Frag Grenades (x3)",
				Category = EShopCategory.Weapons,
				Description = "3x High-explosive fragmentation lethal grenades. Deals massive area-of-effect damage.",
				Price = 500,
				Icon = _fragIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_wpn_smoke",
				DisplayName = "Tactical Smoke Screen",
				Category = EShopCategory.Weapons,
				Description = "Instant smoke deployment grenade for repositioning, reviving teammates, and breaking line-of-sight.",
				Price = 350,
				Icon = _smokeIcon
			});

			// 3. Bundles
			_catalog.Add(new ShopItem {
				ID = "shop_bundle_starter",
				DisplayName = "Special Ops Starter Bundle",
				Category = EShopCategory.Bundles,
				Description = "Includes The Heretic Operative + High-Caliber Sniper Rifle + 500 Bonus Combat Coins.",
				Price = 2500,
				Icon = _bundleIcon != null ? _bundleIcon : _rifleIcon
			});

			_catalog.Add(new ShopItem {
				ID = "shop_bundle_crate",
				DisplayName = "Tactical Mystery Crate",
				Category = EShopCategory.Bundles,
				Description = "Contains a chance for rare weapons, unique hero skins, and exclusive combat badges.",
				Price = 750,
				Icon = _bundleIcon != null ? _bundleIcon : _fragIcon
			});
		}
	}
}
