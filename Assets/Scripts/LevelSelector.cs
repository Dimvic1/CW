using UnityEngine;
using UnityEngine.UI;

// Модуль вибирає рівень у меню; окрема точка входу не пов’язує вибір сцени з ігровою логікою.
public class LevelSelector : MonoBehaviour {

	public SceneFader fader;

	public Button[] levelButtons;

	void Start ()
	{
		int levelReached = PlayerPrefs.GetInt("levelReached", 1);

		for (int i = 0; i < levelButtons.Length; i++)
		{
			if (i + 1 > levelReached)
				levelButtons[i].interactable = false;
		}
	}

	public void Select (string levelName)
	{
		fader.FadeTo(levelName);
	}

}
