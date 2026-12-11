using UnityEngine;

// Модуль координує вибір вежі та вузла; централізований менеджер не дублює логіку будівництва.
public class BuildManager : MonoBehaviour {

	public static BuildManager instance;

	void Awake ()
	{
		if (instance != null)
		{
			Debug.LogError("More than one BuildManager in scene!");
			return;
		}
		instance = this;
	}

	public GameObject buildEffect;
	public GameObject sellEffect;

	private TurretBlueprint turretToBuild;
	private Node selectedNode;

	public NodeUI nodeUI;

	public bool CanBuild { get { return turretToBuild != null; } }
	public bool HasMoney { get { return turretToBuild != null && PlayerStats.money >= turretToBuild.cost; } }
	public Node currentSelectedNode { get { return selectedNode; } }

	public void SelectNode (Node node)
	{
		if (selectedNode == node)
		{
			DeselectNode();
			return;
		}

		selectedNode = node;
		turretToBuild = null;

		if (nodeUI != null) nodeUI.SetTarget(node);
	}

	public void DeselectNode()
	{
		selectedNode = null;
		if (nodeUI != null) nodeUI.Hide();
	}

	public void SelectTurretToBuild (TurretBlueprint turret)
	{
		turretToBuild = turret;
		DeselectNode();
	}

	public TurretBlueprint GetTurretToBuild ()
	{
		return turretToBuild;
	}

}
