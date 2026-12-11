using UnityEngine;

// Модуль передає тип вежі менеджеру будівництва й переносить старе поле лазера, щоб зберегти налаштування сцен.
public class Shop : MonoBehaviour {

	public TurretBlueprint standardTurret;
	public TurretBlueprint missileLauncher;
	[HideInInspector]
	public TurretBlueprint laserBeamer;
	public TurretBlueprint rapidFire;

	BuildManager buildManager;

	void Awake ()
	{
		PrepareRapidFireBlueprint();
	}

	void Start ()
	{
		buildManager = BuildManager.instance;
	}

	public void PrepareRapidFireBlueprint()
	{
		if (rapidFire == null) rapidFire = laserBeamer;
		if (rapidFire == null) rapidFire = new TurretBlueprint();
	}

	public void SelectStandardTurret ()
	{
		Debug.Log("Standard Turret Selected");
		buildManager.SelectTurretToBuild(standardTurret);
	}

	public void SelectMissileLauncher()
	{
		Debug.Log("Missile Launcher Selected");
		buildManager.SelectTurretToBuild(missileLauncher);
	}

	public void SelectRapidFire()
	{
		Debug.Log("Rapid-Fire Turret Selected");
		PrepareRapidFireBlueprint();
		buildManager.SelectTurretToBuild(rapidFire);
	}

	public void SelectLaserBeamer() { SelectRapidFire(); }

}
