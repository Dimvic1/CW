using UnityEngine;
using UnityEngine.UI;

// Модуль показує запас здоров’я бази; окремий індикатор читає спільний стан гравця.
public class LivesUI : MonoBehaviour {

	public Text livesText;

	// Update is called once per frame
	void Update () {
		livesText.text = PlayerStats.lives.ToString() + " LIVES";
	}
}
