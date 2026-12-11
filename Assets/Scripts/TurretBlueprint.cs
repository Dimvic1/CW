using UnityEngine;
using System.Collections;

[System.Serializable]
// Модуль описує придбання й покращення вежі; серіалізовані параметри під’єднуються до наявного магазину.
public class TurretBlueprint {

	public GameObject prefab;
	public int cost;

	public GameObject upgradedPrefab;
	public int upgradeCost;
	public float fireRateMultiplier = 1f;
	public float projectileSpeedMultiplier = 1f;

	public int GetSellAmount ()
	{
		return cost / 2;
	}

}
