// Модуль визначає завершення матчу; окремий контролер зберігає перемогу й поразку узгодженими між хвилями.
using UnityEngine;

public class GameManager : MonoBehaviour
{
	public static bool gameIsOver;
	public GameObject gameOverUI;
	public GameObject completeLevelUI;

	private void Start()
	{
		gameIsOver = false;
		if (gameOverUI != null) gameOverUI.SetActive(false);
		if (completeLevelUI != null) completeLevelUI.SetActive(false);
	}

	private void Update()
	{
		if (!gameIsOver && PlayerStats.lives <= 0)
			EndGame();
	}

	private void EndGame()
	{
		gameIsOver = true;
		if (gameOverUI != null) gameOverUI.SetActive(true);
		GameRuntimeBootstrap runtimeUi = FindAnyObjectByType<GameRuntimeBootstrap>();
		if (runtimeUi != null) runtimeUi.ShowEndGame(false);
	}

	public void WinLevel()
	{
		if (gameIsOver) return;
		gameIsOver = true;
		if (completeLevelUI != null) completeLevelUI.SetActive(true);
		GameRuntimeBootstrap runtimeUi = FindAnyObjectByType<GameRuntimeBootstrap>();
		if (runtimeUi != null) runtimeUi.ShowEndGame(true);
	}
}
