// Модуль розміщує й покращує вежі на вузлах; вузол зберігає позицію, щоб безпечно відновити розстановку з JSON.
using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour {

	public Color hoverColor;
	public Color notEnoughMoneyColor;
    public Vector3 positionOffset;

	[HideInInspector]
	public GameObject turret;
	[HideInInspector]
	public TurretBlueprint turretBlueprint;
	[HideInInspector]
	public bool isUpgraded = false;

	private Renderer rend;
	private Color startColor;

	BuildManager buildManager;

	void Start ()
	{
		rend = GetComponent<Renderer>();
		startColor = rend.material.color;

		buildManager = BuildManager.instance;
    }

	public Vector3 GetBuildPosition ()
	{
		return transform.position + positionOffset;
	}

	void OnMouseDown ()
	{
		if (EventSystem.current.IsPointerOverGameObject())
			return;

		if (turret != null)
		{
			buildManager.SelectNode(this);
			return;
		}

		if (!buildManager.CanBuild)
			return;

		BuildTurret(buildManager.GetTurretToBuild());
	}

	void BuildTurret (TurretBlueprint blueprint)
	{
		if (blueprint == null || blueprint.prefab == null || PlayerStats.money < blueprint.cost)
		{
			Debug.Log("Not enough money to build that!");
			return;
		}

		PlayerStats.money -= blueprint.cost;

		GameObject builtTurret = Instantiate(blueprint.prefab, GetBuildPosition(), Quaternion.identity);
		turret = builtTurret;
		ApplyBlueprintModifiers(builtTurret, blueprint);

		turretBlueprint = blueprint;
		isUpgraded = false;

		GameObject effect = (GameObject)Instantiate(buildManager.buildEffect, GetBuildPosition(), Quaternion.identity);
		Destroy(effect, 5f);

		Debug.Log("Turret build!");
	}

	public void UpgradeTurret ()
	{
		if (turretBlueprint == null || turretBlueprint.upgradedPrefab == null || PlayerStats.money < turretBlueprint.upgradeCost)
		{
			Debug.Log("Not enough money to upgrade that!");
			return;
		}

		PlayerStats.money -= turretBlueprint.upgradeCost;

		//Get rid of the old turret
		Destroy(turret);

		//Build a new one
		GameObject builtTurret = Instantiate(turretBlueprint.upgradedPrefab, GetBuildPosition(), Quaternion.identity);
		turret = builtTurret;
		ApplyBlueprintModifiers(builtTurret, turretBlueprint);

		GameObject effect = (GameObject)Instantiate(buildManager.buildEffect, GetBuildPosition(), Quaternion.identity);
		Destroy(effect, 5f);

		isUpgraded = true;

		Debug.Log("Turret upgraded!");
	}

	public void SellTurret ()
	{
		PlayerStats.money += turretBlueprint.GetSellAmount();

		GameObject effect = (GameObject)Instantiate(buildManager.sellEffect, GetBuildPosition(), Quaternion.identity);
		Destroy(effect, 5f);

		Destroy(turret);
		turretBlueprint = null;
		isUpgraded = false;
	}

	public void RestoreTurret(TurretBlueprint blueprint, bool upgraded)
	{
		if (blueprint == null) return;
		GameObject prefab = upgraded && blueprint.upgradedPrefab != null ? blueprint.upgradedPrefab : blueprint.prefab;
		if (prefab == null) return;
		turretBlueprint = blueprint;
		isUpgraded = upgraded && blueprint.upgradedPrefab != null;
		turret = Instantiate(prefab, GetBuildPosition(), Quaternion.identity);
		ApplyBlueprintModifiers(turret, blueprint);
	}

	private void ApplyBlueprintModifiers(GameObject builtTurret, TurretBlueprint blueprint)
	{
		Turret turretComponent = builtTurret != null ? builtTurret.GetComponent<Turret>() : null;
		if (turretComponent == null || blueprint == null) return;
		if (blueprint.prefab != null && blueprint.prefab.name.ToLowerInvariant().Contains("rapid"))
		{
			turretComponent.useLaser = false;
			Turret baseTurret = blueprint.prefab.GetComponent<Turret>();
			if (baseTurret != null) turretComponent.bulletPrefab = baseTurret.bulletPrefab;
		}
		turretComponent.fireRate *= Mathf.Max(0.1f, blueprint.fireRateMultiplier);
		turretComponent.projectileSpeedMultiplier = Mathf.Max(0.1f, blueprint.projectileSpeedMultiplier);
	}

	public void ClearTurretForRestore()
	{
		if (turret != null) Destroy(turret);
		turret = null;
		turretBlueprint = null;
		isUpgraded = false;
	}

	void OnMouseEnter ()
	{
		if (EventSystem.current.IsPointerOverGameObject())
			return;

		if (!buildManager.CanBuild)
			return;

		if (buildManager.HasMoney)
		{
			rend.material.color = hoverColor;
		} else
		{
			rend.material.color = notEnoughMoneyColor;
		}

	}

	void OnMouseExit ()
	{
		rend.material.color = startColor;
    }

}
