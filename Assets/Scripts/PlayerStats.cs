// Модуль зберігає спільні показники гравця; статичний стан обрано для сумісності з наявними UI та бойовими скриптами.
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
	public const int startingCoins = 200;
	public const int maximumBaseHealth = 10;
	public static int money;
	public static int lives;
	public static int rounds;

	private void Start()
	{
		if (GameSaveService.hasPendingLoad)
			return;

		money = startingCoins;
		lives = maximumBaseHealth;
		rounds = 0;
	}
}
