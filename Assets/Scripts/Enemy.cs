// Модуль керує здоров’ям і винагородою ворога; стан відновлюється через окремі методи для JSON-збереження.
using UnityEngine;
using UnityEngine.UI;

public class Enemy : MonoBehaviour
{
	public float startSpeed = 10f;
	[HideInInspector] public float speed;
	public float startHealth = 100f;
	public int worth = 50;
	public GameObject deathEffect;
	public Image healthBar;
	public string enemyTypeId;

	private float health;
	private bool isDead;
	private bool hasRestoredState;

	public float currentHealth { get { return health; } }
	public string typeId { get { return string.IsNullOrEmpty(enemyTypeId) ? GetPrefabId(gameObject.name) : enemyTypeId; } }

	private void Start()
	{
		if (!hasRestoredState)
		{
			health = startHealth;
			speed = startSpeed;
		}
		UpdateHealthBar();
	}

	public void TakeDamage(float amount)
	{
		if (isDead || amount <= 0f) return;
		health = Mathf.Max(0f, health - amount);
		UpdateHealthBar();
		if (health <= 0f) Die();
	}

	public void Slow(float percent)
	{
		speed = startSpeed * (1f - Mathf.Clamp01(percent));
	}

	public void SetTypeId(string typeId)
	{
		enemyTypeId = typeId;
	}

	public void RestoreState(float savedHealth, float savedSpeed, string savedTypeId)
	{
		health = Mathf.Clamp(savedHealth, 1f, startHealth);
		speed = Mathf.Max(0f, savedSpeed);
		enemyTypeId = savedTypeId;
		hasRestoredState = true;
		UpdateHealthBar();
	}

	private void Die()
	{
		if (isDead) return;
		isDead = true;
		PlayerStats.money += worth;
		if (deathEffect != null)
		{
			GameObject effect = Instantiate(deathEffect, transform.position, Quaternion.identity);
			Destroy(effect, 5f);
		}
		WaveSpawner.enemiesAlive = Mathf.Max(0, WaveSpawner.enemiesAlive - 1);
		Destroy(gameObject);
	}

	private void UpdateHealthBar()
	{
		if (healthBar != null && startHealth > 0f)
			healthBar.fillAmount = Mathf.Clamp01(health / startHealth);
	}

	public static string GetPrefabId(string objectName)
	{
		return objectName.Replace("(Clone)", "").Trim();
	}
}
