using System.Collections.Generic;
using UnityEngine;

public class ZoneLoading : MonoBehaviour
{
    private ZoneType currentZone;

    public static ZoneLoading Instance;
    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        currentZone = ZoneTransfer.zone;

        ZoneGeneration.Instance?.Generate(currentZone.backgroundTileSet);

        int rand = Random.Range(currentZone.minObstacles, currentZone.maxObstacles + 1);
        HashSet<Vector3Int> obstaclePositions =
            ObstacleGeneration.Instance?.GenerateObstacles(currentZone.obstacles, rand < 0 ? 0 : rand);

        EnemySpawner.Instance.Setup(
            currentZone.minEnemies,
            currentZone.maxEnemies,
            currentZone.maxEnemySpawnInterval,
            currentZone.minEnemySpawnInterval,
            currentZone.enemies,
            obstaclePositions
        );
    }
}
