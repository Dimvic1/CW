using UnityEngine;
using UnityEngine.SceneManagement;

// Модуль керує паузою й переходами; збереження виконує окремий сервіс для єдиного JSON-формату.
public class PauseMenu : MonoBehaviour {

	public GameObject ui;

	public string menuSceneName = "MainMenu";

	public SceneFader sceneFader;
	public bool inputLocked;

	void Update ()
	{
		if (!inputLocked && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
		{
			Toggle();
		}
	}

	public void Toggle ()
	{
		if (ui == null) return;
		ui.SetActive(!ui.activeSelf);

		if (ui.activeSelf)
		{
			Time.timeScale = 0f;
		} else
		{
			Time.timeScale = 1f;
		}
	}

	public void Retry ()
	{
		Toggle();
		if (sceneFader != null) sceneFader.FadeTo(SceneManager.GetActiveScene().name);
		else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

	public void Menu ()
	{
		Toggle();
		if (sceneFader != null) sceneFader.FadeTo(menuSceneName);
		else SceneManager.LoadScene(menuSceneName);
	}

	public void SaveGame()
	{
		GameSaveService.SaveCurrent();
	}

}
