using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// Модуль показує кількість ресурсів; спільне джерело стану узгоджує інтерфейс із придбанням веж.
public class MoneyUI : MonoBehaviour {

	public Text moneyText;

	// Update is called once per frame
	void Update () {
		moneyText.text = "COINS " + PlayerStats.money.ToString();
	}
}
