using UnityEngine;
using UnityEngine.SceneManagement;

// Модуль обробляє дії після поразки; окремий компонент зберігає переходи незалежними від бойової логіки.
public class GameOver : MonoBehaviour {

	public string menuSceneName = "MainMenu";

	public SceneFader sceneFader;

	public void Retry ()
	{
		sceneFader.FadeTo(SceneManager.GetActiveScene().name);
    }

	public void Menu ()
	{
		sceneFader.FadeTo(menuSceneName);
	}

}
