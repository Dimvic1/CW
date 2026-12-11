// Модуль створює єдиний екранний інтерфейс меню та матчу; централізований Canvas прибирає накладання навчального HUD і не залежить від перспективи мапи.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class GameRuntimeBootstrap : MonoBehaviour
{
	private const string mainMenuSceneName = "MainMenu";
	private const string levelSelectSceneName = "LevelSelect";
	private static readonly Color overlayColor = new Color(0.025f, 0.04f, 0.07f, 0.86f);
	private static readonly Color cardColor = new Color(0.08f, 0.12f, 0.18f, 0.98f);
	private static readonly Color barColor = new Color(0.04f, 0.07f, 0.11f, 0.94f);
	private static readonly Color accentColor = new Color(0.95f, 0.68f, 0.23f, 1f);

	private Canvas screenCanvas;
	private UnityEngine.UI.Text coinsLabel;
	private UnityEngine.UI.Text baseHealthLabel;
	private UnityEngine.UI.Image baseHealthFill;
	private UnityEngine.UI.Text waveLabel;
	private UnityEngine.UI.Text incomingLabel;
	private UnityEngine.UI.Text nodeTitleLabel;
	private UnityEngine.UI.Text upgradeButtonLabel;
	private UnityEngine.UI.Text sellButtonLabel;
	private UnityEngine.UI.Text slotStatusLabel;
	private UnityEngine.UI.Button upgradeButton;
	private UnityEngine.UI.Button sellButton;
	private readonly List<UnityEngine.UI.Button> slotButtons = new List<UnityEngine.UI.Button>();

	private GameObject mainMenuPanel;
	private GameObject levelSelectPanel;
	private GameObject pausePanel;
	private GameObject pauseActionsPanel;
	private GameObject saveSlotPanel;
	private GameObject selectedNodePanel;
	private GameObject endPanel;
	private PauseMenu pauseMenu;
	private AdaptiveWaveDirector waveDirector;
	private BuildManager buildManager;
	private ulong configuredSceneHandle;
	private bool hasConfiguredScene;
	private bool slotActionIsSave;
	private bool slotPanelFromPause;
	private static Font regularUiFont;
	private static Font boldUiFont;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void InstallServices()
	{
		if (FindAnyObjectByType<GameRuntimeBootstrap>() != null) return;
		GameObject services = new GameObject("gameRuntimeServices");
		DontDestroyOnLoad(services);
		services.AddComponent<GameSaveService>();
		services.AddComponent<GameRuntimeBootstrap>();
	}

	private void Awake()
	{
		SceneManager.sceneLoaded += ConfigureScene;
	}

	private void Start()
	{
		ConfigureScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
	}

	private void OnDestroy()
	{
		SceneManager.sceneLoaded -= ConfigureScene;
	}

	private void ConfigureScene(Scene scene, LoadSceneMode mode)
	{
		ulong sceneHandle = scene.handle.GetRawData();
		if (hasConfiguredScene && sceneHandle == configuredSceneHandle) return;
		configuredSceneHandle = sceneHandle;
		hasConfiguredScene = true;
		Time.timeScale = 1f;
		ResetSceneReferences();
		DisableTutorialCanvases();
		DisableLegacyLaserShopItems();
		DisableTutorialPauseMenus();
		EnsureEventSystem();
		screenCanvas = CreateCanvas();

		if (scene.name == mainMenuSceneName)
		{
			BuildMainMenu();
			return;
		}

		if (scene.name == levelSelectSceneName)
		{
			BuildLevelSelect();
			return;
		}

		ConfigureGameScene();
	}

	private void Update()
	{
		if (coinsLabel == null || waveDirector == null) return;
		coinsLabel.text = "COINS  " + Mathf.Max(0, PlayerStats.money);
		int baseHealth = Mathf.Clamp(PlayerStats.lives, 0, PlayerStats.maximumBaseHealth);
		float healthRatio = (float)baseHealth / PlayerStats.maximumBaseHealth;
		baseHealthLabel.text = "BASE HP (" + baseHealth + ")";
		if (baseHealthFill != null)
		{
			baseHealthFill.fillAmount = healthRatio;
			baseHealthFill.color = GetBaseHealthColor(healthRatio);
		}
		int waveNumber = Mathf.Clamp(waveDirector.currentWaveNumber, 1, AdaptiveWaveDirector.totalWaveCount);
		string waveState = waveDirector.isWaveActive
			? "ACTIVE"
			: "NEXT IN  " + Mathf.Max(0f, waveDirector.countdown).ToString("0.0") + "s";
		waveLabel.text = "WAVE  " + waveNumber + "/" + AdaptiveWaveDirector.totalWaveCount + "  ·  " + waveState;
		incomingLabel.text = "INCOMING  " + waveDirector.incomingCount;
		UpdateSelectedNodePanel();
	}

	public void ShowEndGame(bool won)
	{
		if (endPanel != null) return;
		Time.timeScale = 0f;
		if (pausePanel != null) pausePanel.SetActive(false);
		if (saveSlotPanel != null) saveSlotPanel.SetActive(false);
		if (selectedNodePanel != null) selectedNodePanel.SetActive(false);
		if (pauseMenu != null) pauseMenu.inputLocked = true;

		endPanel = CreateScreenPanel("endGameScreen", new Color(0.015f, 0.025f, 0.045f, 0.93f));
		GameObject card = CreateCard(endPanel.transform, "endGameCard", new Vector2(600f, 380f));
		CreateLabel(card.transform, "endGameTitle", won ? "VICTORY" : "BASE LOST", new Vector2(0f, 105f), new Vector2(520f, 80f), 42, accentColor);
		string resultText = won
			? "All " + AdaptiveWaveDirector.totalWaveCount + " waves are complete."
			: "The base has run out of health.";
		CreateLabel(card.transform, "endGameMessage", resultText, new Vector2(0f, 35f), new Vector2(520f, 50f), 22, Color.white);
		CreateButton(card.transform, "returnToMenuButton", "MAIN MENU", new Vector2(0f, -75f), new Vector2(340f, 64f), ReturnToMainMenu);
	}

	private void ResetSceneReferences()
	{
		coinsLabel = null;
		baseHealthLabel = null;
		baseHealthFill = null;
		waveLabel = null;
		incomingLabel = null;
		nodeTitleLabel = null;
		upgradeButtonLabel = null;
		sellButtonLabel = null;
		slotStatusLabel = null;
		upgradeButton = null;
		sellButton = null;
		mainMenuPanel = null;
		levelSelectPanel = null;
		pausePanel = null;
		pauseActionsPanel = null;
		saveSlotPanel = null;
		selectedNodePanel = null;
		endPanel = null;
		pauseMenu = null;
		waveDirector = null;
		buildManager = null;
		slotButtons.Clear();
	}

	private void DisableTutorialCanvases()
	{
		foreach (Canvas sceneCanvas in FindObjectsByType<Canvas>())
		{
			if (sceneCanvas.GetComponentInParent<Enemy>() != null) continue;
			sceneCanvas.enabled = false;
		}
	}

	private void DisableLegacyLaserShopItems()
	{
		foreach (Transform sceneTransform in FindObjectsByType<Transform>(FindObjectsInactive.Include))
		{
			if (sceneTransform.name.IndexOf("LaserBeamerItem", System.StringComparison.OrdinalIgnoreCase) >= 0)
				sceneTransform.gameObject.SetActive(false);
		}
	}

	private void DisableTutorialPauseMenus()
	{
		foreach (PauseMenu scenePauseMenu in FindObjectsByType<PauseMenu>(FindObjectsInactive.Include))
		{
			if (scenePauseMenu.gameObject == gameObject) continue;
			scenePauseMenu.enabled = false;
		}

		PauseMenu runtimePauseMenu = GetComponent<PauseMenu>();
		if (runtimePauseMenu != null)
		{
			runtimePauseMenu.ui = null;
			runtimePauseMenu.inputLocked = true;
			runtimePauseMenu.enabled = false;
		}
	}

	private void EnsureEventSystem()
	{
		EventSystem[] eventSystems = FindObjectsByType<EventSystem>();
		if (eventSystems.Length == 0)
		{
			new GameObject("runtimeEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
			return;
		}

		for (int index = 1; index < eventSystems.Length; index++)
			eventSystems[index].gameObject.SetActive(false);
	}

	private void BuildMainMenu()
	{
		HideMenuBackgroundModel();
		mainMenuPanel = CreateScreenPanel("mainMenuScreen", overlayColor);
		GameObject card = CreateCard(mainMenuPanel.transform, "mainMenuCard", new Vector2(560f, 600f));
		CreateLabel(card.transform, "mainMenuTitle", "TOWER DEFENSE", new Vector2(0f, 190f), new Vector2(500f, 74f), 40, accentColor);
		CreateButton(card.transform, "startButton", "START", new Vector2(0f, 40f), new Vector2(360f, 68f), OpenLevelSelect);
		UnityEngine.UI.Button loadButton = CreateButton(card.transform, "loadButton", "LOAD GAME", new Vector2(0f, -52f), new Vector2(360f, 68f), OpenLoadSlots);
		loadButton.interactable = GameSaveService.HasAnySave();
		CreateButton(card.transform, "exitButton", "EXIT", new Vector2(0f, -144f), new Vector2(360f, 68f), ExitGame);
	}

	private void HideMenuBackgroundModel()
	{
		// Вимикає навчальну модель у меню, щоб залишити чистий екран для інтерфейсу.
		GameObject backgroundModel = GameObject.Find("StandardTurret");
		if (backgroundModel != null) backgroundModel.SetActive(false);
	}

	private void BuildLevelSelect()
	{
		levelSelectPanel = CreateScreenPanel("levelSelectScreen", overlayColor);
		GameObject card = CreateCard(levelSelectPanel.transform, "levelSelectCard", new Vector2(600f, 600f));
		CreateLabel(card.transform, "levelSelectTitle", "SELECT LEVEL", new Vector2(0f, 205f), new Vector2(520f, 74f), 38, accentColor);
		CreateButton(card.transform, "levelOneButton", "LEVEL 01", new Vector2(0f, 95f), new Vector2(380f, 68f), delegate { StartLevel("Level01"); });
		CreateButton(card.transform, "levelTwoButton", "LEVEL 02", new Vector2(0f, 5f), new Vector2(380f, 68f), delegate { StartLevel("Level02"); });
		CreateButton(card.transform, "backToMenuButton", "BACK", new Vector2(0f, -115f), new Vector2(300f, 60f), OpenMainMenu);
	}

	private void ConfigureGameScene()
	{
		WaveSpawner spawner = FindAnyObjectByType<WaveSpawner>();
		if (spawner == null) return;
		Shop sceneShop = FindAnyObjectByType<Shop>();
		if (sceneShop != null) ConfigureRapidFireTower(sceneShop);

		buildManager = BuildManager.instance;
		waveDirector = spawner.GetComponent<AdaptiveWaveDirector>();
		if (waveDirector == null) waveDirector = spawner.gameObject.AddComponent<AdaptiveWaveDirector>();
		waveDirector.Configure(spawner);

		GameManager gameManager = FindAnyObjectByType<GameManager>();
		if (gameManager != null)
		{
			if (gameManager.gameOverUI != null) gameManager.gameOverUI.SetActive(false);
			if (gameManager.completeLevelUI != null) gameManager.completeLevelUI.SetActive(false);
		}

		BuildGameHud();
		BuildPauseMenu();
	}

	private void ConfigureRapidFireTower(Shop sceneShop)
	{
		sceneShop.PrepareRapidFireBlueprint();
		GameObject rapidFirePrefab = Resources.Load<GameObject>("RapidFireTurret");
		GameObject upgradedRapidFirePrefab = Resources.Load<GameObject>("RapidFireTurret_Upgraded");
		GameObject standardTurretPrefab = sceneShop.standardTurret != null ? sceneShop.standardTurret.prefab : null;
		if (rapidFirePrefab == null) rapidFirePrefab = standardTurretPrefab;
		if (upgradedRapidFirePrefab == null && sceneShop.standardTurret != null)
			upgradedRapidFirePrefab = sceneShop.standardTurret.upgradedPrefab;
		if (upgradedRapidFirePrefab == null) upgradedRapidFirePrefab = rapidFirePrefab;
		if (rapidFirePrefab != null) rapidFirePrefab.name = "RapidFireTurret";
		if (upgradedRapidFirePrefab != null && upgradedRapidFirePrefab != rapidFirePrefab)
			upgradedRapidFirePrefab.name = "RapidFireTurret_Upgraded";
		sceneShop.rapidFire.prefab = rapidFirePrefab;
		sceneShop.rapidFire.upgradedPrefab = upgradedRapidFirePrefab;
		Turret standardTurret = standardTurretPrefab != null ? standardTurretPrefab.GetComponent<Turret>() : null;
		GameObject standardBulletPrefab = standardTurret != null ? standardTurret.bulletPrefab : null;
		Turret rapidFireTurret = rapidFirePrefab != null ? rapidFirePrefab.GetComponent<Turret>() : null;
		if (rapidFireTurret != null)
		{
			rapidFireTurret.useLaser = false;
			if (rapidFireTurret.lineRenderer != null) rapidFireTurret.lineRenderer.enabled = false;
			if (rapidFireTurret.impactLight != null) rapidFireTurret.impactLight.enabled = false;
			if (rapidFireTurret.impactEffect != null) rapidFireTurret.impactEffect.Stop();
			if (standardBulletPrefab != null) rapidFireTurret.bulletPrefab = standardBulletPrefab;
		}
		Turret upgradedRapidFireTurret = upgradedRapidFirePrefab != null ? upgradedRapidFirePrefab.GetComponent<Turret>() : null;
		if (upgradedRapidFireTurret != null)
		{
			upgradedRapidFireTurret.useLaser = false;
			if (upgradedRapidFireTurret.lineRenderer != null) upgradedRapidFireTurret.lineRenderer.enabled = false;
			if (upgradedRapidFireTurret.impactLight != null) upgradedRapidFireTurret.impactLight.enabled = false;
			if (upgradedRapidFireTurret.impactEffect != null) upgradedRapidFireTurret.impactEffect.Stop();
			if (standardBulletPrefab != null) upgradedRapidFireTurret.bulletPrefab = standardBulletPrefab;
		}
		if (sceneShop.rapidFire.cost <= 0) sceneShop.rapidFire.cost = 350;
		if (sceneShop.rapidFire.upgradeCost <= 0) sceneShop.rapidFire.upgradeCost = 300;
		sceneShop.rapidFire.fireRateMultiplier = 3f;
		sceneShop.rapidFire.projectileSpeedMultiplier = 3f;
		if (sceneShop.standardTurret != null)
		{
			sceneShop.standardTurret.fireRateMultiplier = 1f;
			sceneShop.standardTurret.projectileSpeedMultiplier = 1f;
		}
		if (sceneShop.missileLauncher != null)
		{
			sceneShop.missileLauncher.fireRateMultiplier = 1f;
			sceneShop.missileLauncher.projectileSpeedMultiplier = 1f;
		}
	}

	private void BuildGameHud()
	{
		GameObject topBar = CreateImage("gameStatusBar", screenCanvas.transform, barColor);
		SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 104f));

		GameObject gridObject = new GameObject("gameStatusGrid", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup));
		gridObject.transform.SetParent(topBar.transform, false);
		SetRect(gridObject.GetComponent<RectTransform>(), new Vector2(0.01f, 0.08f), new Vector2(0.90f, 0.92f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		UnityEngine.UI.GridLayoutGroup statusGrid = gridObject.GetComponent<UnityEngine.UI.GridLayoutGroup>();
		statusGrid.padding = new RectOffset(8, 8, 2, 2);
		statusGrid.cellSize = new Vector2(405f, 80f);
		statusGrid.spacing = new Vector2(12f, 0f);
		statusGrid.childAlignment = TextAnchor.MiddleCenter;
		statusGrid.startAxis = UnityEngine.UI.GridLayoutGroup.Axis.Horizontal;
		statusGrid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
		statusGrid.constraintCount = 4;

		GameObject coinsCell = CreateStatusCell(gridObject.transform, "coinsStatusCell");
		coinsLabel = CreateAnchoredLabel(coinsCell.transform, "coinsLabel", "COINS  200", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 22, accentColor);

		GameObject healthCell = CreateStatusCell(gridObject.transform, "baseHealthStatusCell");
		baseHealthLabel = CreateAnchoredLabel(healthCell.transform, "baseHealthLabel", "BASE HP (10)", new Vector2(0.05f, 0.46f), new Vector2(0.95f, 0.94f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 19, Color.white);
		GameObject healthTrack = CreateImage("baseHealthTrack", healthCell.transform, new Color(0.035f, 0.05f, 0.07f, 1f));
		SetRect(healthTrack.GetComponent<RectTransform>(), new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.32f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		GameObject healthFill = CreateImage("baseHealthFill", healthTrack.transform, new Color(0.24f, 0.78f, 0.46f, 1f));
		SetRect(healthFill.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
		baseHealthFill = healthFill.GetComponent<UnityEngine.UI.Image>();
		baseHealthFill.type = UnityEngine.UI.Image.Type.Filled;
		baseHealthFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
		baseHealthFill.fillAmount = 1f;

		GameObject waveCell = CreateStatusCell(gridObject.transform, "waveStatusCell");
		waveLabel = CreateAnchoredLabel(waveCell.transform, "waveLabel", "WAVE  01 / 10", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 20, Color.white);
		GameObject incomingCell = CreateStatusCell(gridObject.transform, "incomingStatusCell");
		incomingLabel = CreateAnchoredLabel(incomingCell.transform, "incomingLabel", "INCOMING  0", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 20, Color.white);

		CreateShopPanel();
		CreateSelectedNodePanel();
	}

	private GameObject CreateStatusCell(Transform parent, string objectName)
	{
		GameObject cell = CreateImage(objectName, parent, new Color(0.09f, 0.13f, 0.19f, 0.98f));
		UnityEngine.UI.Outline border = cell.AddComponent<UnityEngine.UI.Outline>();
		border.effectColor = new Color(1f, 1f, 1f, 0.08f);
		border.effectDistance = new Vector2(1f, -1f);
		return cell;
	}

	private void CreateShopPanel()
	{
		GameObject shopPanel = CreateImage("towerShopPanel", screenCanvas.transform, barColor);
		SetRect(shopPanel.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 132f));

		Shop sceneShop = FindAnyObjectByType<Shop>();
		if (sceneShop == null)
		{
			CreateAnchoredLabel(shopPanel.transform, "shopUnavailableLabel", "TOWER SHOP UNAVAILABLE", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(500f, 48f), 20, Color.white);
			return;
		}

		GameObject gridObject = new GameObject("towerShopGrid", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup));
		gridObject.transform.SetParent(shopPanel.transform, false);
		SetRect(gridObject.GetComponent<RectTransform>(), new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.92f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		UnityEngine.UI.GridLayoutGroup shopGrid = gridObject.GetComponent<UnityEngine.UI.GridLayoutGroup>();
		shopGrid.padding = new RectOffset(16, 16, 2, 2);
		shopGrid.cellSize = new Vector2(580f, 82f);
		shopGrid.spacing = new Vector2(14f, 0f);
		shopGrid.childAlignment = TextAnchor.MiddleCenter;
		shopGrid.startAxis = UnityEngine.UI.GridLayoutGroup.Axis.Horizontal;
		shopGrid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
		shopGrid.constraintCount = 3;

		CreateTowerButton(gridObject.transform, "standardTowerButton", "STANDARD TURRET", sceneShop.standardTurret);
		CreateTowerButton(gridObject.transform, "missileTowerButton", "MISSILE LAUNCHER", sceneShop.missileLauncher);
		CreateTowerButton(gridObject.transform, "rapidFireTowerButton", "RAPID-FIRE TURRET", sceneShop.rapidFire);
	}

	private void CreateTowerButton(Transform parent, string objectName, string displayName, TurretBlueprint blueprint)
	{
		string buttonText = blueprint != null
			? displayName + "\n" + blueprint.cost + " COINS"
			: displayName + "\nUNAVAILABLE";
		UnityEngine.UI.Button towerButton = CreateButton(parent, objectName, buttonText, Vector2.zero, new Vector2(580f, 82f), delegate { SelectTower(blueprint); });
		towerButton.interactable = blueprint != null && blueprint.prefab != null;
	}

	private void CreateSelectedNodePanel()
	{
		GameObject panel = CreateImage("selectedTowerPanel", screenCanvas.transform, cardColor);
		RectTransform panelRect = panel.GetComponent<RectTransform>();
		SetRect(panelRect, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 140f));
		panelRect.anchorMin = new Vector2(1f, 0f);
		panelRect.anchorMax = new Vector2(1f, 0f);
		panelRect.pivot = new Vector2(1f, 0f);
		panelRect.anchoredPosition = new Vector2(-28f, 146f);
		panel.SetActive(false);
		selectedNodePanel = panel;
		nodeTitleLabel = CreateAnchoredLabel(panel.transform, "selectedTowerLabel", "TOWER", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(400f, 42f), 19, accentColor);
		upgradeButton = CreateButton(panel.transform, "upgradeSelectedTowerButton", "UPGRADE", new Vector2(-105f, 35f), new Vector2(195f, 54f), UpgradeSelectedTower);
		sellButton = CreateButton(panel.transform, "sellSelectedTowerButton", "SELL", new Vector2(105f, 35f), new Vector2(195f, 54f), SellSelectedTower);
		upgradeButtonLabel = upgradeButton.GetComponentInChildren<UnityEngine.UI.Text>();
		sellButtonLabel = sellButton.GetComponentInChildren<UnityEngine.UI.Text>();
	}

	private void BuildPauseMenu()
	{
		pauseMenu = GetComponent<PauseMenu>();
		if (pauseMenu == null) pauseMenu = gameObject.AddComponent<PauseMenu>();
		pauseMenu.enabled = true;
		pauseMenu.sceneFader = null;
		pauseMenu.menuSceneName = mainMenuSceneName;
		pauseMenu.inputLocked = false;

		pausePanel = CreateScreenPanel("pauseScreen", new Color(0.015f, 0.025f, 0.045f, 0.83f));
		pausePanel.SetActive(false);
		pauseMenu.ui = pausePanel;

		GameObject card = CreateCard(pausePanel.transform, "pauseCard", new Vector2(520f, 500f));
		CreateLabel(card.transform, "pauseTitle", "PAUSED", new Vector2(0f, 170f), new Vector2(440f, 70f), 38, accentColor);
		pauseActionsPanel = new GameObject("pauseActions", typeof(RectTransform));
		pauseActionsPanel.transform.SetParent(card.transform, false);
		CreateButton(pauseActionsPanel.transform, "resumeButton", "RESUME", new Vector2(0f, 82f), new Vector2(340f, 62f), pauseMenu.Toggle);
		CreateButton(pauseActionsPanel.transform, "saveGameButton", "SAVE GAME", new Vector2(0f, 0f), new Vector2(340f, 62f), delegate { OpenSaveSlots(true, true); });
		CreateButton(pauseActionsPanel.transform, "mainMenuButton", "MAIN MENU", new Vector2(0f, -82f), new Vector2(340f, 62f), ReturnToMainMenu);

		UnityEngine.UI.Button pauseButton = CreateButton(screenCanvas.transform, "pauseButton", "PAUSE", new Vector2(-24f, -42f), new Vector2(150f, 54f), pauseMenu.Toggle);
		RectTransform pauseButtonRect = pauseButton.GetComponent<RectTransform>();
		pauseButtonRect.anchorMin = Vector2.one;
		pauseButtonRect.anchorMax = Vector2.one;
		pauseButtonRect.pivot = Vector2.one;
		pauseButtonRect.anchoredPosition = new Vector2(-24f, -15f);
	}

	private void UpdateSelectedNodePanel()
	{
		if (buildManager == null || selectedNodePanel == null) return;
		Node selectedNode = buildManager.currentSelectedNode;
		bool hasTower = selectedNode != null && selectedNode.turret != null && selectedNode.turretBlueprint != null;
		if (selectedNodePanel.activeSelf != hasTower) selectedNodePanel.SetActive(hasTower);
		if (!hasTower) return;

		string towerName = GetTowerDisplayName(selectedNode.turretBlueprint.prefab != null ? selectedNode.turretBlueprint.prefab.name : string.Empty);
		nodeTitleLabel.text = towerName + (selectedNode.isUpgraded ? "  ·  MAX LEVEL" : "  ·  SELECTED");
		bool canUpgrade = !selectedNode.isUpgraded && selectedNode.turretBlueprint.upgradedPrefab != null;
		upgradeButton.interactable = canUpgrade && PlayerStats.money >= selectedNode.turretBlueprint.upgradeCost;
		upgradeButtonLabel.text = canUpgrade
			? "UPGRADE  " + selectedNode.turretBlueprint.upgradeCost + " COINS"
			: "MAX LEVEL";
		sellButtonLabel.text = "SELL  " + selectedNode.turretBlueprint.GetSellAmount() + " COINS";
	}

	private string GetTowerDisplayName(string prefabName)
	{
		string normalizedName = prefabName.ToLowerInvariant();
		if (normalizedName.Contains("missile")) return "MISSILE LAUNCHER";
		if (normalizedName.Contains("rapid") || normalizedName.Contains("laser")) return "RAPID-FIRE TURRET";
		return "STANDARD TURRET";
	}

	private Color GetBaseHealthColor(float healthRatio)
	{
		Color red = new Color(0.91f, 0.28f, 0.27f, 1f);
		Color yellow = new Color(0.96f, 0.75f, 0.24f, 1f);
		Color green = new Color(0.24f, 0.78f, 0.46f, 1f);
		return healthRatio < 0.5f
			? Color.Lerp(red, yellow, Mathf.Clamp01(healthRatio * 2f))
			: Color.Lerp(yellow, green, Mathf.Clamp01((healthRatio - 0.5f) * 2f));
	}

	private void UpgradeSelectedTower()
	{
		Node selectedNode = buildManager != null ? buildManager.currentSelectedNode : null;
		if (selectedNode == null || selectedNode.turretBlueprint == null) return;
		selectedNode.UpgradeTurret();
		buildManager.DeselectNode();
	}

	private void SellSelectedTower()
	{
		Node selectedNode = buildManager != null ? buildManager.currentSelectedNode : null;
		if (selectedNode == null || selectedNode.turretBlueprint == null) return;
		selectedNode.SellTurret();
		buildManager.DeselectNode();
	}

	private void SelectTower(TurretBlueprint blueprint)
	{
		if (blueprint == null || BuildManager.instance == null) return;
		BuildManager.instance.SelectTurretToBuild(blueprint);
	}

	private void OpenMainMenu()
	{
		LoadScene(mainMenuSceneName);
	}

	private void OpenLevelSelect()
	{
		LoadScene(levelSelectSceneName);
	}

	private void StartLevel(string sceneName)
	{
		LoadScene(sceneName);
	}

	private void OpenLoadSlots()
	{
		OpenSaveSlots(false, false);
	}

	private void OpenSaveSlots(bool shouldSave, bool fromPause)
	{
		slotActionIsSave = shouldSave;
		slotPanelFromPause = fromPause;
		slotButtons.Clear();
		slotStatusLabel = null;
		if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
		if (pausePanel != null) pausePanel.SetActive(false);
		if (saveSlotPanel != null) Destroy(saveSlotPanel);
		if (pauseMenu != null) pauseMenu.inputLocked = true;

		saveSlotPanel = CreateScreenPanel("saveSlotScreen", new Color(0.015f, 0.025f, 0.045f, 0.92f));
		GameObject card = CreateCard(saveSlotPanel.transform, "saveSlotCard", new Vector2(820f, 720f));
		CreateLabel(card.transform, "saveSlotTitle", shouldSave ? "SAVE GAME" : "LOAD GAME", new Vector2(0f, 286f), new Vector2(660f, 70f), 36, accentColor);

		for (int slotNumber = 1; slotNumber <= GameSaveService.saveSlotCount; slotNumber++)
		{
			int selectedSlot = slotNumber;
			UnityEngine.UI.Button slotButton = CreateButton(card.transform, "saveSlotButton" + slotNumber, GameSaveService.GetSaveSlotLabel(slotNumber), new Vector2(0f, 172f - (slotNumber - 1) * 78f), new Vector2(650f, 62f), delegate { SelectSaveSlot(selectedSlot); });
			slotButton.interactable = shouldSave || GameSaveService.HasSave(slotNumber);
			slotButtons.Add(slotButton);
		}

		slotStatusLabel = CreateLabel(card.transform, "saveSlotStatus", string.Empty, new Vector2(0f, -238f), new Vector2(650f, 40f), 18, new Color(0.78f, 0.84f, 0.9f));
		CreateButton(card.transform, "backFromSaveSlotsButton", "BACK", new Vector2(0f, -300f), new Vector2(260f, 56f), CloseSaveSlots);
	}

	private void SelectSaveSlot(int slotNumber)
	{
		if (slotActionIsSave)
		{
			bool saved = GameSaveService.SaveCurrent(slotNumber);
			slotStatusLabel.text = saved ? "SAVED TO SLOT " + slotNumber : "SAVE FAILED";
			RefreshSlotButtons();
			return;
		}

		if (!GameSaveService.LoadSavedGame(slotNumber) && slotStatusLabel != null)
			slotStatusLabel.text = "COULD NOT LOAD THIS SLOT.";
	}

	private void RefreshSlotButtons()
	{
		for (int index = 0; index < slotButtons.Count; index++)
		{
			int slotNumber = index + 1;
			UnityEngine.UI.Text slotLabel = slotButtons[index].GetComponentInChildren<UnityEngine.UI.Text>();
			if (slotLabel != null) slotLabel.text = GameSaveService.GetSaveSlotLabel(slotNumber);
			if (!slotActionIsSave) slotButtons[index].interactable = GameSaveService.HasSave(slotNumber);
		}
	}

	private void CloseSaveSlots()
	{
		if (saveSlotPanel != null) saveSlotPanel.SetActive(false);
		if (slotPanelFromPause)
		{
			if (pausePanel != null) pausePanel.SetActive(true);
			if (pauseMenu != null) pauseMenu.inputLocked = false;
		}
		else if (mainMenuPanel != null)
		{
			mainMenuPanel.SetActive(true);
		}
	}

	private void ReturnToMainMenu()
	{
		if (pauseMenu != null) pauseMenu.inputLocked = false;
		LoadScene(mainMenuSceneName);
	}

	private void LoadScene(string sceneName)
	{
		Time.timeScale = 1f;
		GameManager.gameIsOver = false;
		GameSaveService.ClearPendingLoad();
		SceneManager.LoadScene(sceneName);
	}

	private void ExitGame()
	{
		Application.Quit();
	}

	private Canvas CreateCanvas()
	{
		GameObject canvasObject = new GameObject("runtimeScreenCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
		Canvas canvas = canvasObject.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.overrideSorting = true;
		canvas.sortingOrder = 100;
		UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
		scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.matchWidthOrHeight = 0.5f;
		return canvas;
	}

	private GameObject CreateScreenPanel(string objectName, Color color)
	{
		GameObject panel = CreateImage(objectName, screenCanvas.transform, color);
		RectTransform rect = panel.GetComponent<RectTransform>();
		SetRect(rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		return panel;
	}

	private GameObject CreateCard(Transform parent, string objectName, Vector2 size)
	{
		GameObject card = CreateImage(objectName, parent, cardColor);
		SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
		return card;
	}

	private GameObject CreateImage(string objectName, Transform parent, Color color)
	{
		GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
		imageObject.transform.SetParent(parent, false);
		imageObject.GetComponent<UnityEngine.UI.Image>().color = color;
		return imageObject;
	}

	private UnityEngine.UI.Button CreateButton(Transform parent, string objectName, string label, Vector2 position, Vector2 size, UnityAction action)
	{
		GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
		buttonObject.transform.SetParent(parent, false);
		SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
		UnityEngine.UI.Image buttonImage = buttonObject.GetComponent<UnityEngine.UI.Image>();
		buttonImage.color = new Color(0.12f, 0.25f, 0.36f, 1f);
		UnityEngine.UI.Button button = buttonObject.GetComponent<UnityEngine.UI.Button>();
		button.targetGraphic = buttonImage;
		button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
		button.colors = new UnityEngine.UI.ColorBlock
		{
			normalColor = Color.white,
			highlightedColor = new Color(1f, 0.88f, 0.58f, 1f),
			pressedColor = new Color(0.82f, 0.61f, 0.29f, 1f),
			selectedColor = Color.white,
			disabledColor = new Color(0.34f, 0.38f, 0.42f, 0.65f),
			colorMultiplier = 1f,
			fadeDuration = 0.12f
		};
		button.onClick.AddListener(action);

		UnityEngine.UI.Text buttonLabel = CreateLabel(buttonObject.transform, "buttonLabel", label, Vector2.zero, size - new Vector2(20f, 10f), 21, Color.white);
		buttonLabel.raycastTarget = false;
		return button;
	}

	private UnityEngine.UI.Text CreateLabel(Transform parent, string objectName, string value, Vector2 position, Vector2 size, int fontSize, Color color)
	{
		return CreateAnchoredLabel(parent, objectName, value, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size, fontSize, color);
	}

	private UnityEngine.UI.Text CreateAnchoredLabel(Transform parent, string objectName, string value, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, int fontSize, Color color)
	{
		GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Text));
		textObject.transform.SetParent(parent, false);
		SetRect(textObject.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, position, size);
		UnityEngine.UI.Text text = textObject.GetComponent<UnityEngine.UI.Text>();
		text.text = value;
		text.font = FindFont(fontSize >= 32);
		text.fontSize = fontSize;
		text.fontStyle = FontStyle.Normal;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = color;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.raycastTarget = false;
		UnityEngine.UI.Shadow textShadow = textObject.AddComponent<UnityEngine.UI.Shadow>();
		textShadow.effectColor = new Color(0f, 0f, 0f, 0.32f);
		textShadow.effectDistance = new Vector2(0.8f, -1.2f);
		return text;
	}

	private void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
	{
		rect.anchorMin = anchorMin;
		rect.anchorMax = anchorMax;
		rect.pivot = pivot;
		rect.anchoredPosition = position;
		rect.sizeDelta = size;
	}

	private Font FindFont(bool useBold)
	{
		if (regularUiFont == null) regularUiFont = Resources.Load<Font>("Roboto-Medium");
		if (boldUiFont == null) boldUiFont = Resources.Load<Font>("Roboto-Bold");
		Font selectedFont = useBold ? boldUiFont : regularUiFont;
		if (selectedFont != null) return selectedFont;
		return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
	}
}
