// Модуль кешує точки маршруту; один спільний кеш зберігає сумісність зі стартовим рівнем і дозволяє задавати додаткові маршрути.
using UnityEngine;

public class Waypoints : MonoBehaviour
{
	public static Transform[] points;
	private Transform[] routePoints;

	private void Awake()
	{
		routePoints = new Transform[transform.childCount];
		for (int index = 0; index < routePoints.Length; index++)
			routePoints[index] = transform.GetChild(index);
		if (points == null || points.Length == 0) points = routePoints;
	}

	public Transform[] GetPoints()
	{
		return routePoints;
	}
}
