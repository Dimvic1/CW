using UnityEngine;
using UnityEngine.SceneManagement;

// Модуль обробляє команди головного меню; завантаження доручено сервісу, щоб повторно використати перевірку JSON.
public class MainMenu : MonoBehaviour {

	public string levelToLoad = "Level01";

	public SceneFader sceneFader;

	public void Play ()
	{
		GameSaveService.ClearPendingLoad();
		string targetScene = string.IsNullOrEmpty(levelToLoad) || levelToLoad == "MainLevel" ? "Level01" : levelToLoad;
		if (sceneFader != null) sceneFader.FadeTo(targetScene);
		else SceneManager.LoadScene(targetScene);
	}

	public void LoadGame()
	{
		GameSaveService.LoadSavedGame();
	}

	public void Quit ()
	{
		Debug.Log("Exciting...");
		Application.Quit();
	}

}
