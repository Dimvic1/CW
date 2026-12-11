// Модуль записує та відновлює весь ігровий прогрес у JSON; централізоване збереження не прив’язує формат до конкретного меню.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

[DataContract]
[Serializable]
public class GameSaveData
{
	[DataMember(Order = 0)] public int schemaVersion = 1;
	[DataMember(Order = 1)] public string sceneName;
	[DataMember(Order = 2)] public int money;
	[DataMember(Order = 3)] public int lives;
	[DataMember(Order = 4)] public int rounds;
	[DataMember(Order = 5)] public int waveIndex;
	[DataMember(Order = 6)] public bool waveActive;
	[DataMember(Order = 7)] public int spawnCursor;
	[DataMember(Order = 8)] public float spawnCountdown;
	[DataMember(Order = 9)] public float intermissionCountdown;
	[DataMember(Order = 10)] public int livesAtWaveStart;
	[DataMember(Order = 11)] public int consecutivePerfectWaves;
	[DataMember(Order = 12)] public int lastWaveDamage;
	[DataMember(Order = 13)] public List<string> pendingEnemyTypes = new List<string>();
	[DataMember(Order = 14)] public List<TowerSaveData> towers = new List<TowerSaveData>();
	[DataMember(Order = 15)] public List<EnemySaveData> enemies = new List<EnemySaveData>();
}

[DataContract]
[Serializable]
public class TowerSaveData
{
	[DataMember(Order = 0)] public float positionX;
	[DataMember(Order = 1)] public float positionY;
	[DataMember(Order = 2)] public float positionZ;
	[DataMember(Order = 3)] public string prefabId;
	[DataMember(Order = 4)] public bool upgraded;
}

[DataContract]
[Serializable]
public class EnemySaveData
{
	[DataMember(Order = 0)] public string typeId;
	[DataMember(Order = 1)] public float positionX;
	[DataMember(Order = 2)] public float positionY;
	[DataMember(Order = 3)] public float positionZ;
	[DataMember(Order = 4)] public float health;
	[DataMember(Order = 5)] public float speed;
	[DataMember(Order = 6)] public int routeId;
	[DataMember(Order = 7)] public int waypointIndex;
}

public class GameSaveService : MonoBehaviour
{
	private const string saveFilePrefix = "tower-defense-slot-";
	private const string saveFileExtension = ".json";
	private const string legacySaveFileName = "tower-defense-save.json";
	public const int saveSlotCount = 5;
	private static GameSaveService instance;
	private GameSaveData pendingData;

	public static bool hasPendingLoad { get { return instance != null && instance.pendingData != null; } }
	public static string savePath { get { return GetSavePath(1); } }

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			Destroy(gameObject);
			return;
		}
		instance = this;
		DontDestroyOnLoad(gameObject);
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDestroy()
	{
		if (instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	public static bool HasSave()
	{
		return HasSave(1);
	}

	public static bool HasSave(int slotNumber)
	{
		if (!IsValidSlot(slotNumber)) return false;
		MigrateLegacySave(slotNumber);
		return File.Exists(GetSavePath(slotNumber));
	}

	public static bool HasAnySave()
	{
		for (int slotNumber = 1; slotNumber <= saveSlotCount; slotNumber++)
			if (HasSave(slotNumber)) return true;
		return false;
	}

	public static string GetSaveSlotLabel(int slotNumber)
	{
		if (!IsValidSlot(slotNumber)) return "INVALID SLOT";
		if (!HasSave(slotNumber)) return string.Format("SLOT {0:00}   |   EMPTY", slotNumber);

		try
		{
			GameSaveData saveData = DeserializeSaveData(File.ReadAllText(GetSavePath(slotNumber)));
			if (saveData == null || saveData.schemaVersion != 1)
				return string.Format("SLOT {0:00}   |   CORRUPTED", slotNumber);
			int waveNumber = Mathf.Clamp(saveData.rounds, 1, AdaptiveWaveDirector.totalWaveCount);
			int baseHealth = Mathf.Clamp(saveData.lives, 0, PlayerStats.maximumBaseHealth);
			return string.Format("SLOT {0:00}   WAVE {1}/{2}   COINS {3}   BASE {4}/{5}", slotNumber, waveNumber, AdaptiveWaveDirector.totalWaveCount, Mathf.Max(0, saveData.money), baseHealth, PlayerStats.maximumBaseHealth);
		}
		catch (Exception)
		{
			return string.Format("SLOT {0:00}   |   CORRUPTED", slotNumber);
		}
	}

	public static bool SaveCurrent()
	{
		return SaveCurrent(1);
	}

	public static bool SaveCurrent(int slotNumber)
	{
		if (!IsValidSlot(slotNumber)) return false;
		WaveSpawner spawner = FindAnyObjectByType<WaveSpawner>();
		AdaptiveWaveDirector director = spawner != null ? spawner.GetComponent<AdaptiveWaveDirector>() : null;
		if (spawner == null || director == null)
		{
			Debug.LogWarning("A game can only be saved from an active level.");
			return false;
		}

		GameSaveData saveData = new GameSaveData
		{
			sceneName = SceneManager.GetActiveScene().name,
			money = PlayerStats.money,
			lives = PlayerStats.lives,
			rounds = PlayerStats.rounds
		};
		director.CaptureState(saveData);
		CaptureTowers(saveData);
		CaptureEnemies(saveData);

		try
		{
			string targetPath = GetSavePath(slotNumber);
			string directory = Path.GetDirectoryName(targetPath);
			if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
			File.WriteAllText(targetPath, SerializeSaveData(saveData));
			Debug.Log("Game state saved to " + targetPath);
			return true;
		}
		catch (Exception exception)
		{
			Debug.LogError("Could not save the game: " + exception.Message);
			return false;
		}
	}

	public static bool LoadSavedGame()
	{
		return LoadSavedGame(1);
	}

	public static bool LoadSavedGame(int slotNumber)
	{
		if (instance == null || !HasSave(slotNumber)) return false;
		try
		{
			GameSaveData saveData = DeserializeSaveData(File.ReadAllText(GetSavePath(slotNumber)));
			if (saveData == null || saveData.schemaVersion != 1 || string.IsNullOrEmpty(saveData.sceneName))
				return false;
			if (saveData.pendingEnemyTypes == null) saveData.pendingEnemyTypes = new List<string>();
			if (saveData.towers == null) saveData.towers = new List<TowerSaveData>();
			if (saveData.enemies == null) saveData.enemies = new List<EnemySaveData>();
			instance.pendingData = saveData;
			Time.timeScale = 1f;
			SceneManager.LoadScene(saveData.sceneName);
			return true;
		}
		catch (Exception exception)
		{
			Debug.LogError("Could not load the saved game: " + exception.Message);
			return false;
		}
	}

	public static void ClearPendingLoad()
	{
		if (instance != null) instance.pendingData = null;
	}

	private static bool IsValidSlot(int slotNumber)
	{
		return slotNumber >= 1 && slotNumber <= saveSlotCount;
	}

	private static string GetSavePath(int slotNumber)
	{
		string fileName = string.Format("{0}{1:00}{2}", saveFilePrefix, slotNumber, saveFileExtension);
		return Path.Combine(Application.persistentDataPath, fileName);
	}

	private static void MigrateLegacySave(int slotNumber)
	{
		if (slotNumber != 1) return;
		string legacyPath = Path.Combine(Application.persistentDataPath, legacySaveFileName);
		string slotPath = GetSavePath(1);
		if (!File.Exists(legacyPath) || File.Exists(slotPath)) return;
		try
		{
			File.Copy(legacyPath, slotPath);
		}
		catch (Exception exception)
		{
			Debug.LogWarning("Could not migrate the previous save: " + exception.Message);
		}
	}

	private static string SerializeSaveData(GameSaveData saveData)
	{
		DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(GameSaveData));
		using (MemoryStream stream = new MemoryStream())
		{
			serializer.WriteObject(stream, saveData);
			return Encoding.UTF8.GetString(stream.ToArray());
		}
	}

	private static GameSaveData DeserializeSaveData(string json)
	{
		DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(GameSaveData));
		byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
		using (MemoryStream stream = new MemoryStream(jsonBytes))
			return (GameSaveData)serializer.ReadObject(stream);
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (pendingData == null || scene.name != pendingData.sceneName) return;
		StartCoroutine(RestoreAfterSceneStarts());
	}

	private IEnumerator RestoreAfterSceneStarts()
	{
		yield return null;
		GameSaveData saveData = pendingData;
		if (saveData == null) yield break;

		AdaptiveWaveDirector director = FindAnyObjectByType<AdaptiveWaveDirector>();
		if (director == null)
		{
			Debug.LogError("The saved level has no wave director.");
			yield break;
		}

		PlayerStats.money = Mathf.Max(0, saveData.money);
		PlayerStats.lives = Mathf.Clamp(saveData.lives, 0, PlayerStats.maximumBaseHealth);
		PlayerStats.rounds = Mathf.Max(0, saveData.rounds);
		GameManager.gameIsOver = false;

		RestoreTowers(saveData);
		int restoredEnemyCount = RestoreEnemies(saveData, director);
		director.RestoreState(saveData, restoredEnemyCount);
		pendingData = null;
	}

	private static void CaptureTowers(GameSaveData saveData)
	{
		foreach (Node node in FindObjectsByType<Node>())
		{
			if (node.turret == null || node.turretBlueprint == null || node.turretBlueprint.prefab == null) continue;
			saveData.towers.Add(new TowerSaveData
			{
				positionX = node.transform.position.x,
				positionY = node.transform.position.y,
				positionZ = node.transform.position.z,
				prefabId = Enemy.GetPrefabId(node.turretBlueprint.prefab.name),
				upgraded = node.isUpgraded
			});
		}
	}

	private static void CaptureEnemies(GameSaveData saveData)
	{
		foreach (Enemy enemy in FindObjectsByType<Enemy>())
		{
			EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
			saveData.enemies.Add(new EnemySaveData
			{
				typeId = enemy.typeId,
				positionX = enemy.transform.position.x,
				positionY = enemy.transform.position.y,
				positionZ = enemy.transform.position.z,
				health = enemy.currentHealth,
				speed = enemy.speed,
				routeId = movement != null ? movement.currentRouteId : 0,
				waypointIndex = movement != null ? movement.currentWaypointIndex : 0
			});
		}
	}

	private static void RestoreTowers(GameSaveData saveData)
	{
		Node[] nodes = FindObjectsByType<Node>();
		foreach (Node node in nodes) node.ClearTurretForRestore();
		foreach (TowerSaveData savedTower in saveData.towers)
		{
			Vector3 savedPosition = new Vector3(savedTower.positionX, savedTower.positionY, savedTower.positionZ);
			Node nearestNode = null;
			float nearestDistance = 0.75f;
			foreach (Node node in nodes)
			{
				float distance = Vector3.Distance(node.transform.position, savedPosition);
				if (distance < nearestDistance)
				{
					nearestNode = node;
					nearestDistance = distance;
				}
			}
			TurretBlueprint blueprint = FindBlueprint(savedTower.prefabId);
			if (nearestNode != null && blueprint != null)
				nearestNode.RestoreTurret(blueprint, savedTower.upgraded);
		}
	}

	private static TurretBlueprint FindBlueprint(string prefabId)
	{
		foreach (Shop shop in FindObjectsByType<Shop>())
		{
			TurretBlueprint[] blueprints = { shop.standardTurret, shop.missileLauncher, shop.rapidFire };
			foreach (TurretBlueprint blueprint in blueprints)
			{
				if (blueprint != null && blueprint.prefab != null &&
					(Enemy.GetPrefabId(blueprint.prefab.name) == prefabId ||
					(blueprint == shop.rapidFire && prefabId.IndexOf("LaserBeamer", StringComparison.OrdinalIgnoreCase) >= 0)))
					return blueprint;
			}
		}
		return null;
	}

	private static int RestoreEnemies(GameSaveData saveData, AdaptiveWaveDirector director)
	{
		foreach (Enemy existingEnemy in FindObjectsByType<Enemy>()) Destroy(existingEnemy.gameObject);
		int restoredEnemyCount = 0;
		foreach (EnemySaveData savedEnemy in saveData.enemies)
		{
			GameObject prefab = director.ResolveEnemyPrefab(savedEnemy.typeId);
			if (prefab == null) continue;
			Vector3 savedPosition = new Vector3(savedEnemy.positionX, savedEnemy.positionY, savedEnemy.positionZ);
			GameObject enemyObject = Instantiate(prefab, savedPosition, Quaternion.identity);
			Enemy enemy = enemyObject.GetComponent<Enemy>();
			if (enemy != null) enemy.RestoreState(savedEnemy.health, savedEnemy.speed, savedEnemy.typeId);
			EnemyMovement movement = enemyObject.GetComponent<EnemyMovement>();
			if (movement != null)
				movement.SetRoute(director.GetRoutePoints(savedEnemy.routeId), savedEnemy.routeId, savedEnemy.waypointIndex);
			restoredEnemyCount++;
		}
		return restoredEnemyCount;
	}
}
