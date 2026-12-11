using UnityEngine;
using UnityEngine.UI;

// Модуль показує дії вибраного вузла; окремий інтерфейс не перевантажує логіку розміщення веж.
public class NodeUI : MonoBehaviour {

	public GameObject ui;

	public Text upgradeCost;
	public Button upgradeButton;

	public Text sellAmount;

	private Node target;

	public void SetTarget (Node selectedNode)
	{
		target = selectedNode;
		if (target == null || target.turretBlueprint == null) return;

		transform.position = target.GetBuildPosition();

		if (!target.isUpgraded)
		{
			if (upgradeCost != null) upgradeCost.text = target.turretBlueprint.upgradeCost + " COINS";
			if (upgradeButton != null) upgradeButton.interactable = target.turretBlueprint.upgradedPrefab != null;
		} else
		{
			if (upgradeCost != null) upgradeCost.text = "DONE";
			if (upgradeButton != null) upgradeButton.interactable = false;
		}

		if (sellAmount != null) sellAmount.text = target.turretBlueprint.GetSellAmount() + " COINS";

		if (ui != null) ui.SetActive(true);
	}

	public void Hide ()
	{
		if (ui != null) ui.SetActive(false);
	}

	public void Upgrade ()
	{
		target.UpgradeTurret();
		BuildManager.instance.DeselectNode();
	}

	public void Sell ()
	{
		target.SellTurret();
		BuildManager.instance.DeselectNode();
	}

}
