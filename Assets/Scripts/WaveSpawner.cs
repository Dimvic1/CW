// Модуль зберігає налаштування хвиль з навчального проєкту; генерацію передано окремому адаптивному контролеру.
using UnityEngine;
using UnityEngine.UI;

public class WaveSpawner : MonoBehaviour
{
	public static int enemiesAlive;
	public Wave[] waves;
	public Transform spawnPoint;
	public float timeBetweenWaves = 5f;
	public Text waveCountdownText;
	public GameManager gameManager;

	private void Awake()
	{
		enemiesAlive = 0;
	}
}
