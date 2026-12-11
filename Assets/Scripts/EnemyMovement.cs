// Модуль рухає ворога заданим маршрутом; маршрут передається контролером хвиль і може бути відновлений після завантаження.
using UnityEngine;

[RequireComponent(typeof(Enemy))]
public class EnemyMovement : MonoBehaviour
{
	private Transform[] routePoints;
	private Transform target;
	private int waypointIndex;
	private int routeId;
	private Enemy enemy;

	public int currentWaypointIndex { get { return waypointIndex; } }
	public int currentRouteId { get { return routeId; } }

	private void Start()
	{
		enemy = GetComponent<Enemy>();
		if (routePoints == null) SetRoute(Waypoints.points, 0, 0);
	}

	private void Update()
	{
		if (target == null || enemy == null) return;
		Vector3 direction = target.position - transform.position;
		transform.Translate(direction.normalized * enemy.speed * Time.deltaTime, Space.World);
		if (Vector3.Distance(transform.position, target.position) <= 0.4f)
			GetNextWaypoint();
		if (enemy != null && !enemy.isActiveAndEnabled) return;
		if (enemy != null && target != null && enemy.speed < enemy.startSpeed)
			enemy.speed = Mathf.MoveTowards(enemy.speed, enemy.startSpeed, enemy.startSpeed * Time.deltaTime);
	}

	public void SetRoute(Transform[] points, int routeIndex, int startingWaypoint)
	{
		if (points == null || points.Length == 0) return;
		routePoints = points;
		routeId = routeIndex;
		waypointIndex = Mathf.Clamp(startingWaypoint, 0, points.Length - 1);
		target = routePoints[waypointIndex];
	}

	private void GetNextWaypoint()
	{
		if (routePoints == null || waypointIndex >= routePoints.Length - 1)
		{
			EndPath();
			return;
		}
		waypointIndex++;
		target = routePoints[waypointIndex];
	}

	private void EndPath()
	{
		PlayerStats.lives = Mathf.Max(0, PlayerStats.lives - 1);
		WaveSpawner.enemiesAlive = Mathf.Max(0, WaveSpawner.enemiesAlive - 1);
		Destroy(gameObject);
	}
}
