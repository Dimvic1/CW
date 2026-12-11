// Модуль формує хвилі за складом оборони та результатами минулого раунду; окремий контролер не змішує баланс із рухом ворогів.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class AdaptiveWaveDirector : MonoBehaviour
{
	public const int totalWaveCount = 10;
	public Transform secondSpawnPoint;
	public Waypoints secondWaypoints;

	private WaveSpawner sourceSpawner;
	private readonly List<Transform> routeSpawns = new List<Transform>();
	private readonly List<Transform[]> routePoints = new List<Transform[]>();
	private readonly List<string> spawnQueue = new List<string>();
	private readonly Dictionary<string, GameObject> enemyPrefabs = new Dictionary<string, GameObject>();
	private int waveIndex;
	private int spawnCursor;
	private float intermissionCountdown = 2f;
	private float spawnCountdown;
	private int livesAtWaveStart;
	private int consecutivePerfectWaves;
	private int lastWaveDamage;
	private bool waveActive;
	private bool hasConfigured;

	public int currentWaveNumber { get { return waveIndex + 1; } }
	public float countdown { get { return intermissionCountdown; } }
	public bool isWaveActive { get { return waveActive; } }
	public int incomingCount { get { return Mathf.Max(0, spawnQueue.Count - spawnCursor); } }

	public void Configure(WaveSpawner spawner)
	{
		sourceSpawner = spawner;
		if (sourceSpawner == null) return;
		sourceSpawner.enabled = false;
		if (sourceSpawner.gameManager == null)
			sourceSpawner.gameManager = FindAnyObjectByType<GameManager>();
		BuildEnemyCatalog();
		BuildRoutes();
		intermissionCountdown = 2f;
		hasConfigured = true;
	}

	private void Start()
	{
		if (sourceSpawner == null)
			Configure(GetComponent<WaveSpawner>());
	}

	private void Update()
	{
		if (!hasConfigured || GameManager.gameIsOver || Time.timeScale == 0f) return;
		if (waveActive)
		{
			UpdateActiveWave();
			return;
		}

		if (WaveSpawner.enemiesAlive > 0) return;
		if (sourceSpawner.waves == null || sourceSpawner.waves.Length == 0 || waveIndex >= totalWaveCount)
		{
			if (sourceSpawner.gameManager != null) sourceSpawner.gameManager.WinLevel();
			return;
		}

		intermissionCountdown = Mathf.Max(0f, intermissionCountdown - Time.deltaTime);
		UpdateCountdownLabel();
		if (intermissionCountdown <= 0f) BeginWave();
	}

	private void UpdateActiveWave()
	{
		if (spawnCursor < spawnQueue.Count)
		{
			spawnCountdown -= Time.deltaTime;
			if (spawnCountdown <= 0f)
			{
				SpawnEnemy(spawnQueue[spawnCursor]);
				spawnCursor++;
				Wave wave = sourceSpawner.waves[Mathf.Min(waveIndex, sourceSpawner.waves.Length - 1)];
				spawnCountdown = 1f / Mathf.Max(0.1f, wave.rate);
			}
			return;
		}

		if (WaveSpawner.enemiesAlive > 0) return;
		FinishWave();
	}

	private void BeginWave()
	{
		if (sourceSpawner.waves.Length == 0) return;
		Wave template = sourceSpawner.waves[Mathf.Min(waveIndex, sourceSpawner.waves.Length - 1)];
		livesAtWaveStart = PlayerStats.lives;
		PlayerStats.rounds = waveIndex + 1;
		int enemyCount = CalculateEnemyCount(template.count);
		BuildSpawnQueue(enemyCount);
		spawnCursor = 0;
		spawnCountdown = 0f;
		waveActive = true;
		WaveSpawner.enemiesAlive = spawnQueue.Count;
		UpdateCountdownLabel();
	}

	private int CalculateEnemyCount(int baseCount)
	{
		float progression = 1f + waveIndex * 0.05f;
		float adaptation = consecutivePerfectWaves >= 2 ? 1.1f : 1f;
		int criticalDamage = Mathf.Max(3, Mathf.CeilToInt(PlayerStats.lives * 0.2f));
		if (lastWaveDamage >= criticalDamage) adaptation *= 0.8f;
		float variation = UnityEngine.Random.Range(0.94f, 1.07f);
		return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, baseCount) * progression * adaptation * variation));
	}

	private void BuildSpawnQueue(int enemyCount)
	{
		spawnQueue.Clear();
		if (enemyPrefabs.Count == 0) return;

		string counterType = GetCounterTypeForDominantTower();
		int towerCount = CountBuiltTowers();
		float counterShare = 0.25f;
		if (consecutivePerfectWaves >= 2) counterShare = 0.4f;
		if (lastWaveDamage >= Mathf.Max(3, Mathf.CeilToInt(PlayerStats.lives * 0.2f))) counterShare = 0.15f;
		int counterCount = enemyPrefabs.ContainsKey(counterType) && towerCount > 0
			? Mathf.RoundToInt(enemyCount * counterShare)
			: 0;

		for (int index = 0; index < counterCount; index++)
			spawnQueue.Add(counterType);

		List<string> balancedTypes = new List<string>(enemyPrefabs.Keys);
		if (!string.IsNullOrEmpty(counterType)) balancedTypes.Remove(counterType);
		if (balancedTypes.Count == 0) balancedTypes.AddRange(enemyPrefabs.Keys);
		while (spawnQueue.Count < enemyCount)
			spawnQueue.Add(balancedTypes[UnityEngine.Random.Range(0, balancedTypes.Count)]);
		ShuffleQueue();
	}

	private string GetCounterTypeForDominantTower()
	{
		int standardCount = 0;
		int missileCount = 0;
		int rapidFireCount = 0;
		foreach (Node node in FindObjectsByType<Node>())
		{
			if (node.turret == null || node.turretBlueprint == null || node.turretBlueprint.prefab == null) continue;
			string towerName = node.turretBlueprint.prefab.name.ToLowerInvariant();
			if (towerName.Contains("missile")) missileCount++;
			else if (towerName.Contains("rapid") || towerName.Contains("laser")) rapidFireCount++;
			else standardCount++;
		}

		if (standardCount == 0 && missileCount == 0 && rapidFireCount == 0) return string.Empty;
		if (missileCount >= rapidFireCount && missileCount >= standardCount) return FindTypeContaining("tough");
		if (rapidFireCount >= standardCount) return FindTypeContaining("simple");
		return FindTypeContaining("fast");
	}

	private string FindTypeContaining(string fragment)
	{
		foreach (string typeId in enemyPrefabs.Keys)
			if (typeId.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0) return typeId;
		return string.Empty;
	}

	private int CountBuiltTowers()
	{
		int count = 0;
		foreach (Node node in FindObjectsByType<Node>())
			if (node.turret != null) count++;
		return count;
	}

	private void ShuffleQueue()
	{
		for (int index = spawnQueue.Count - 1; index > 0; index--)
		{
			int swapIndex = UnityEngine.Random.Range(0, index + 1);
			string savedType = spawnQueue[index];
			spawnQueue[index] = spawnQueue[swapIndex];
			spawnQueue[swapIndex] = savedType;
		}
	}

	private void SpawnEnemy(string typeId)
	{
		GameObject prefab;
		if (!enemyPrefabs.TryGetValue(typeId, out prefab) || prefab == null || routeSpawns.Count == 0) return;
		int routeIndex = ChooseRoute();
		Transform spawn = routeSpawns[routeIndex];
		GameObject enemyObject = Instantiate(prefab, spawn.position, spawn.rotation);
		Enemy enemy = enemyObject.GetComponent<Enemy>();
		if (enemy != null) enemy.SetTypeId(typeId);
		EnemyMovement movement = enemyObject.GetComponent<EnemyMovement>();
		if (movement != null) movement.SetRoute(routePoints[routeIndex], routeIndex, 0);
	}

	private int ChooseRoute()
	{
		if (routeSpawns.Count < 2) return 0;
		if (SceneManager.GetActiveScene().name == "Level02") return (spawnCursor + waveIndex) % 2;
		int firstCoverage = CountRouteCoverage(0);
		int secondCoverage = CountRouteCoverage(1);
		if (firstCoverage == secondCoverage) return UnityEngine.Random.Range(0, routeSpawns.Count);
		int exposedRoute = firstCoverage < secondCoverage ? 0 : 1;
		return UnityEngine.Random.value < 0.65f ? exposedRoute : 1 - exposedRoute;
	}

	private int CountRouteCoverage(int routeIndex)
	{
		int coverage = 0;
		foreach (Node node in FindObjectsByType<Node>())
		{
			if (node.turret == null) continue;
			float nearestDistance = float.MaxValue;
			Transform[] points = routePoints[routeIndex];
			for (int pointIndex = 0; pointIndex < points.Length; pointIndex++)
				nearestDistance = Mathf.Min(nearestDistance, Vector3.Distance(node.transform.position, points[pointIndex].position));
			if (nearestDistance <= 12f) coverage++;
		}
		return coverage;
	}

	private void FinishWave()
	{
		lastWaveDamage = Mathf.Max(0, livesAtWaveStart - PlayerStats.lives);
		consecutivePerfectWaves = lastWaveDamage == 0 ? consecutivePerfectWaves + 1 : 0;
		waveIndex++;
		waveActive = false;
		spawnQueue.Clear();
		spawnCursor = 0;
		intermissionCountdown = Mathf.Max(1f, sourceSpawner.timeBetweenWaves);
	}

	private void UpdateCountdownLabel()
	{
		Text label = sourceSpawner != null ? sourceSpawner.waveCountdownText : null;
		if (label != null)
			label.text = waveActive ? "INCOMING: " + Mathf.Max(0, spawnQueue.Count - spawnCursor) : string.Format("{0:00.0}", intermissionCountdown);
	}

	private void BuildEnemyCatalog()
	{
		enemyPrefabs.Clear();
		if (sourceSpawner.waves == null) return;
		foreach (Wave wave in sourceSpawner.waves)
		{
			if (wave == null || wave.enemy == null) continue;
			string typeId = Enemy.GetPrefabId(wave.enemy.name);
			if (!enemyPrefabs.ContainsKey(typeId)) enemyPrefabs.Add(typeId, wave.enemy);
		}
	}

	private void BuildRoutes()
	{
		routeSpawns.Clear();
		routePoints.Clear();
		Waypoints[] waypointRoots = FindObjectsByType<Waypoints>();
		Waypoints primaryRoot = null;
		foreach (Waypoints root in waypointRoots)
		{
			Transform[] points = root.GetPoints();
			if (points == null || points.Length == 0) continue;
			if (primaryRoot == null || (sourceSpawner.spawnPoint != null && Vector3.Distance(sourceSpawner.spawnPoint.position, points[0].position) < Vector3.Distance(sourceSpawner.spawnPoint.position, primaryRoot.GetPoints()[0].position)))
				primaryRoot = root;
		}

		Transform[] primaryPoints = primaryRoot != null ? primaryRoot.GetPoints() : Waypoints.points;
		Transform primarySpawn = sourceSpawner.spawnPoint != null ? sourceSpawner.spawnPoint : (primaryPoints != null && primaryPoints.Length > 0 ? primaryPoints[0] : null);
		if (SceneManager.GetActiveScene().name == "Level02" && TryBuildLevelTwoRoutes(primarySpawn, waypointRoots))
			return;

		if (primarySpawn != null && primaryPoints != null && primaryPoints.Length > 0)
		{
			routeSpawns.Add(primarySpawn);
			routePoints.Add(primaryPoints);
		}

		if (secondSpawnPoint != null && secondWaypoints != null && secondWaypoints.GetPoints().Length > 0)
		{
			AddRoute(secondSpawnPoint, secondWaypoints.GetPoints());
			return;
		}

		foreach (Waypoints root in waypointRoots)
		{
			Transform[] points = root.GetPoints();
			if (root == primaryRoot || points == null || points.Length == 0) continue;
			Transform spawn = FindSpawnNear(points[0]);
			if (spawn != null && spawn != primarySpawn) AddRoute(spawn, points);
		}
	}

	private bool TryBuildLevelTwoRoutes(Transform primarySpawn, Waypoints[] waypointRoots)
	{
		if (primarySpawn == null) return false;
		List<Transform> upRoute = new List<Transform>();
		List<Transform> downRoute = new List<Transform>();
		foreach (Waypoints root in waypointRoots)
		{
			Transform[] points = root.GetPoints();
			if (points == null) continue;
			foreach (Transform point in points)
			{
				if (point.name.StartsWith("WaypointUp", StringComparison.OrdinalIgnoreCase))
					upRoute.Add(point);
				else if (point.name.StartsWith("WaypointDown", StringComparison.OrdinalIgnoreCase) ||
					point.name.Equals("Waypoint", StringComparison.OrdinalIgnoreCase) ||
					point.name.StartsWith("Waypoint (", StringComparison.OrdinalIgnoreCase))
					downRoute.Add(point);
			}
		}

		if (upRoute.Count == 0 || downRoute.Count == 0) return false;
		upRoute.Sort(CompareWaypointOrder);
		downRoute.Sort(CompareWaypointOrder);
		Transform endPoint = FindEndPoint();
		AppendSharedEnd(upRoute, endPoint);
		AppendSharedEnd(downRoute, endPoint);
		Transform secondSpawn = FindSpawnNear(downRoute[0], primarySpawn);
		if (secondSpawn == null) return false;

		AddRoute(primarySpawn, upRoute.ToArray());
		AddRoute(secondSpawn, downRoute.ToArray());
		return routeSpawns.Count == 2;
	}

	private int CompareWaypointOrder(Transform first, Transform second)
	{
		int firstOrder = GetWaypointOrder(first.name);
		int secondOrder = GetWaypointOrder(second.name);
		if (firstOrder != secondOrder) return firstOrder.CompareTo(secondOrder);
		return first.GetSiblingIndex().CompareTo(second.GetSiblingIndex());
	}

	private int GetWaypointOrder(string waypointName)
	{
		int openingBracket = waypointName.LastIndexOf('(');
		int closingBracket = waypointName.LastIndexOf(')');
		if (openingBracket < 0 || closingBracket <= openingBracket) return 0;
		int order;
		return int.TryParse(waypointName.Substring(openingBracket + 1, closingBracket - openingBracket - 1), out order)
			? order + 1
			: 0;
	}

	private Transform FindEndPoint()
	{
		foreach (Transform candidate in FindObjectsByType<Transform>())
			if (candidate.name.Equals("END", StringComparison.OrdinalIgnoreCase)) return candidate;
		return null;
	}

	private void AppendSharedEnd(List<Transform> route, Transform endPoint)
	{
		if (endPoint != null && route[route.Count - 1] != endPoint)
			route.Add(endPoint);
	}

	private Transform FindSpawnNear(Transform routeStart, Transform excludedSpawn = null)
	{
		Transform[] allTransforms = FindObjectsByType<Transform>();
		Transform bestSpawn = null;
		float bestDistance = float.MaxValue;
		foreach (Transform candidate in allTransforms)
		{
			bool isSpawnMarker = candidate.name.IndexOf("spawn", StringComparison.OrdinalIgnoreCase) >= 0 ||
				candidate.name.IndexOf("start", StringComparison.OrdinalIgnoreCase) >= 0;
			if (candidate == sourceSpawner.spawnPoint || candidate == excludedSpawn || !isSpawnMarker) continue;
			float distance = Vector3.Distance(candidate.position, routeStart.position);
			if (distance < bestDistance)
			{
				bestDistance = distance;
				bestSpawn = candidate;
			}
		}
		return bestSpawn;
	}

	private void AddRoute(Transform spawn, Transform[] points)
	{
		if (spawn == null || points == null || points.Length == 0) return;
		routeSpawns.Add(spawn);
		routePoints.Add(points);
	}

	public GameObject ResolveEnemyPrefab(string typeId)
	{
		GameObject prefab;
		return enemyPrefabs.TryGetValue(typeId, out prefab) ? prefab : null;
	}

	public Transform[] GetRoutePoints(int routeIndex)
	{
		if (routePoints.Count == 0) return Waypoints.points;
		return routePoints[Mathf.Clamp(routeIndex, 0, routePoints.Count - 1)];
	}

	public void CaptureState(GameSaveData saveData)
	{
		saveData.waveIndex = waveIndex;
		saveData.waveActive = waveActive;
		saveData.spawnCursor = spawnCursor;
		saveData.spawnCountdown = spawnCountdown;
		saveData.intermissionCountdown = intermissionCountdown;
		saveData.livesAtWaveStart = livesAtWaveStart;
		saveData.consecutivePerfectWaves = consecutivePerfectWaves;
		saveData.lastWaveDamage = lastWaveDamage;
		saveData.pendingEnemyTypes = new List<string>(spawnQueue);
	}

	public void RestoreState(GameSaveData saveData, int activeEnemyCount)
	{
		waveIndex = Mathf.Clamp(saveData.waveIndex, 0, totalWaveCount);
		waveActive = saveData.waveActive;
		spawnCursor = Mathf.Clamp(saveData.spawnCursor, 0, saveData.pendingEnemyTypes.Count);
		spawnCountdown = Mathf.Max(0f, saveData.spawnCountdown);
		intermissionCountdown = Mathf.Max(0f, saveData.intermissionCountdown);
		livesAtWaveStart = saveData.livesAtWaveStart;
		consecutivePerfectWaves = Mathf.Max(0, saveData.consecutivePerfectWaves);
		lastWaveDamage = Mathf.Max(0, saveData.lastWaveDamage);
		spawnQueue.Clear();
		spawnQueue.AddRange(saveData.pendingEnemyTypes);
		WaveSpawner.enemiesAlive = activeEnemyCount + (waveActive ? Mathf.Max(0, spawnQueue.Count - spawnCursor) : 0);
	}
}
