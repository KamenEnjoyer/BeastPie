using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using static ZoneType;

public class ObstacleGeneration : MonoBehaviour
{
    [SerializeField] private Tilemap obstaclesTilemap;
    [SerializeField] private Transform obstaclesParent;

    public static ObstacleGeneration Instance;
    private void Awake()
    {
        Instance = this;
    }

    public HashSet<Vector3Int> GenerateObstacles(ObstacleEntry[] obstacles, int count)
    {
        float totalWeight = 0;
        for (int i = 0; i < obstacles.Length; i++)
        {
            totalWeight += obstacles[i].spawnWeight;
        }
        
        List<ObstacleType> choosenObstacles = new();
        for (int i = 0; i < count; i++)
        {
            ObstacleEntry entry = ChooseObstacle(obstacles, totalWeight);
            choosenObstacles.Add(entry.obstacleType);
        }
        List<ObstacleType.TileEntry> clusterObstacles = choosenObstacles
            .Where(x => x.generationType == ObstacleType.GenerationType.Cluster)
            .Select(x => x.clusterRuleTiles)
            .ToList();
        List<ObstacleType> objectObstacles = choosenObstacles
            .Where(x => x.generationType == ObstacleType.GenerationType.Object)
            .ToList();

        HashSet<Vector3Int> occupiedPositions = ZoneClustersGeneration.Instance.GenerateObstacleCluster(clusterObstacles);
        Debug.Log($"Occupied positions after cluster generation: {occupiedPositions.Count}");
        foreach (var entry in objectObstacles)
        {
            bool success = GenerateObjects(entry.prefab, entry.footprint, occupiedPositions);
            if (!success)
            {
                Debug.LogWarning($"Failed to place obstacle: {entry.name}");
            }
        }

        return occupiedPositions;
    }

    private ObstacleEntry ChooseObstacle(ObstacleEntry[] candidates, float totalWeight)
    {
        float roll = Random.value * totalWeight;

        foreach (var entry in candidates)
        {
            roll -= entry.spawnWeight;

            if (roll <= 0f) return entry;
        }

        return candidates[candidates.Length - 1];
    }

    private bool GenerateObjects(GameObject obstPref, Vector2Int footprint, 
                                HashSet<Vector3Int> occupiedPositions)
    {
        Vector3Int minCell = ZoneGeneration.Instance.GetCellBounds()[0];
        Vector3Int maxCell = ZoneGeneration.Instance.GetCellBounds()[1];
        int x = (maxCell.x + minCell.x) / 2;
        int y = (maxCell.y + minCell.y) / 2;

        while (x < (maxCell.x + minCell.x)/2 + 2.5f && x > (maxCell.x + minCell.x)/2 - 2.5f &&
               y < (maxCell.y + minCell.y)/2 + 2.5f && y > (maxCell.y + minCell.y)/2 - 2.5f)
        {
            x = Random.Range(minCell.x, maxCell.x - footprint.x + 2);
            y = Random.Range(minCell.y, maxCell.y - footprint.y + 2);
        }

        Vector3Int anchorCell = new Vector3Int(x, y, 0);

        if (!IsAreaAvailable(anchorCell, footprint, occupiedPositions))
        {
            return false;
        }

        Vector3 position = obstaclesTilemap.GetCellCenterWorld(anchorCell);

        Instantiate(obstPref, position, Quaternion.identity, obstaclesParent);

        for (int offsetX = 0; offsetX < footprint.x; offsetX++)
        {
            for (int offsetY = 0; offsetY < footprint.y; offsetY++)
            {
                occupiedPositions.Add(new Vector3Int(x + offsetX, y + offsetY, 0));
            }
        }
        return true;
    }

    private bool IsAreaAvailable(Vector3Int anchorCell, Vector2Int footprint, HashSet<Vector3Int> occupiedCells)
    {
        for (int x = 0; x < footprint.x; x++)
        {
            for (int y = 0; y < footprint.y; y++)
            {
                Vector3Int cell = new Vector3Int(
                    anchorCell.x + x,
                    anchorCell.y + y,
                    0
                );

                if (occupiedCells.Contains(cell)) return false;

                Vector3 worldPosition = obstaclesTilemap.GetCellCenterWorld(cell);

                Vector3Int clusterCell = obstaclesTilemap.WorldToCell(worldPosition);

                if (obstaclesTilemap.HasTile(clusterCell)) return false;
            }
        }

        return true;
    }

}
