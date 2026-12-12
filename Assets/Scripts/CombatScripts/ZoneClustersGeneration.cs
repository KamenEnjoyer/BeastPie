using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using static UnityEngine.EventSystems.EventTrigger;

public class ZoneClustersGeneration : MonoBehaviour
{
    [SerializeField] private Transform tilemapParent;
    [SerializeField] private List<TileBase> tilesSample;

    public static ZoneClustersGeneration Instance;
    private void Awake()
    {
        Instance = this;
    }

    public void GenerateBackClustersFromSprites(List<ZoneBackgroundTiles.SpriteSet> clusterRuleSprites)
    {
        if (clusterRuleSprites == null || clusterRuleSprites.Count == 0) return;

        Dictionary<int, HashSet<Vector3Int>> clusterPositions = new();
        HashSet<Vector3Int> occupiedPositions = new();
        foreach (var entry in clusterRuleSprites)
        {
            int clusterCount = Random.Range(entry.minClusterCount, entry.maxClusterCount + 1);
            if (clusterCount <= 0) continue;

            int clusterIndex = clusterRuleSprites.IndexOf(entry);

            if (!clusterPositions.ContainsKey(clusterIndex)) clusterPositions.Add(clusterIndex, new HashSet<Vector3Int>());

            for (int i = 0; i < clusterCount; i++)
            {
                GeneratePerlinCluster(entry.minClusterRadius, 
                                   entry.maxClusterRadius,
                                   clusterPositions[clusterIndex],
                                   occupiedPositions,
                                   false);
            }
        }
        foreach (var clusterIndex in clusterPositions)
        {
            GameObject tilemapToPlace = new GameObject("BackgroundTilemap" + clusterIndex.Key);
            tilemapToPlace.transform.SetParent(tilemapParent, false);
            tilemapToPlace.AddComponent<Tilemap>();
            tilemapToPlace.AddComponent<TilemapRenderer>();
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingOrder = clusterIndex.Key + 2;
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingLayerName = "Background";
            tilemapToPlace.AddComponent<ZoneDualGridTilemap>();
            tilemapToPlace.GetComponent<Transform>().position = new Vector3(0.5f, 0.5f, 0);
            tilemapToPlace.AddComponent<TilemapCollider2D>();
            tilemapToPlace.GetComponent<TilemapCollider2D>().compositeOperation = TilemapCollider2D.CompositeOperation.Merge;
            tilemapToPlace.AddComponent<CompositeCollider2D>();
            tilemapToPlace.GetComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            tilemapToPlace.GetComponent<CompositeCollider2D>().isTrigger = true;
            tilemapToPlace.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

            Vector3 cellOffset = tilemapParent.GetComponent<Grid>()
                .CellToLocal(new Vector3Int(1, 1, 0));
            tilemapToPlace.transform.localPosition = cellOffset * 0.5f;

            tilemapToPlace.GetComponent<ZoneDualGridTilemap>()
                .RefreshDisplayTilemap(tilesSample, clusterIndex.Value);

            tilemapToPlace.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();

            tilemapToPlace.GetComponent<CompositeCollider2D>().GenerateGeometry();

            Physics2D.SyncTransforms();

            ZoneFillCluster zoneFillCluster = new ZoneFillCluster();
            zoneFillCluster.Setup(
                spacing: clusterRuleSprites[clusterIndex.Key].fillSpacing,
                minScale: clusterRuleSprites[clusterIndex.Key].minScale,
                maxScale: clusterRuleSprites[clusterIndex.Key].maxScale,
                allowedOverlap: clusterRuleSprites[clusterIndex.Key].allowedOverlap
            );
            zoneFillCluster.Generate(
                tilemapToPlace.GetComponent<CompositeCollider2D>(),
                tilemapToPlace.transform,
                clusterRuleSprites[clusterIndex.Key].clusterSprites
            );
            zoneFillCluster = null;
            tilemapToPlace.GetComponent<Tilemap>().ClearAllTiles();
        }
    }

    public HashSet<Vector3Int> GenerateObstacleCluster(List<ObstacleType.TileEntry> tileEntries)
    {
        if (tileEntries == null || tileEntries.Count == 0) return null;

        Dictionary<int, HashSet<Vector3Int>> clusterPositions = new();
        HashSet<Vector3Int> occupiedPositions = new();
        foreach (var entry in tileEntries)
        {
            int clusterIndex = tileEntries.IndexOf(entry);

            if (!clusterPositions.ContainsKey(clusterIndex)) clusterPositions.Add(clusterIndex, new HashSet<Vector3Int>());

            GeneratePerlinCluster(entry.minClusterRadius,
                                   entry.maxClusterRadius,
                                   clusterPositions[clusterIndex],
                                   occupiedPositions,
                                   true);
        }

        foreach (var clusterIndex in clusterPositions)
        {
            GameObject tilemapToPlace = new GameObject("ObstacleTilemap" + clusterIndex.Key);
            tilemapToPlace.transform.SetParent(tilemapParent, false);
            tilemapToPlace.AddComponent<Tilemap>();
            tilemapToPlace.AddComponent<TilemapRenderer>();
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingOrder = clusterIndex.Key + 2;
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingLayerName = "WalkObstacle";
            tilemapToPlace.AddComponent<ZoneDualGridTilemap>();
            tilemapToPlace.AddComponent<TilemapCollider2D>();
            tilemapToPlace.GetComponent<TilemapCollider2D>().compositeOperation = TilemapCollider2D.CompositeOperation.Merge;
            tilemapToPlace.AddComponent<CompositeCollider2D>();
            tilemapToPlace.GetComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            tilemapToPlace.GetComponent<CompositeCollider2D>().isTrigger = false;
            tilemapToPlace.GetComponent<CompositeCollider2D>().includeLayers = LayerMask.GetMask("Obstacle");
            tilemapToPlace.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

            Vector3 cellOffset = tilemapParent.GetComponent<Grid>()
                .CellToLocal(new Vector3Int(1, 1, 0));
            tilemapToPlace.transform.localPosition = cellOffset * 0.5f;

            tilemapToPlace.GetComponent<ZoneDualGridTilemap>()
                .RefreshDisplayTilemap(tileEntries[clusterIndex.Key].tilesSample, clusterIndex.Value);

            tilemapToPlace.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();

            tilemapToPlace.GetComponent<CompositeCollider2D>().GenerateGeometry();

            Physics2D.SyncTransforms();
        }

        return occupiedPositions;
    }

    public void GeneratePerlinCluster(int minClusterRadius, int maxClusterRadius,
                                    HashSet<Vector3Int> clusterPositions,
                                    HashSet<Vector3Int> occupiedPositions,
                                    bool isObstacle)
    {
        float minRadiusCoef = 0.7f;
        float maxRadiusCoef = 1.15f;
        float boundaryNoiseScale = 0.15f;

        Vector3Int minCell = ZoneGeneration.Instance.GetCellBounds()[0];
        Vector3Int maxCell = ZoneGeneration.Instance.GetCellBounds()[1];

        int centerX = Random.Range(minCell.x, maxCell.x + 1);
        int centerY = Random.Range(minCell.y, maxCell.y + 1);

        int radius = Random.Range(minClusterRadius, maxClusterRadius + 1);

        float offsetX = Random.Range(0f, 1000f);
        float offsetY = Random.Range(0f, 1000f);

        int extent = Mathf.CeilToInt(radius * maxRadiusCoef);

        for (int x = centerX - extent; x <= centerX + extent; x++)
        {
            for (int y = centerY - extent; y <= centerY + extent; y++)
            {
                if (x < minCell.x || x > maxCell.x ||
                    y < minCell.y || y > maxCell.y)
                    continue;
                if (isObstacle &&
                    x < (minCell.x + maxCell.x)/2 + 2.5f && x > (minCell.x + maxCell.x)/2 - 2.5f &&
                    y < (minCell.y + maxCell.y)/2 + 2.5f && y > (minCell.y + maxCell.y)/2 - 2.5f)
                    continue;

                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(centerX, centerY)
                );

                float noise = Mathf.PerlinNoise(
                    (x + offsetX) * boundaryNoiseScale,
                    (y + offsetY) * boundaryNoiseScale
                );

                float localRadius = radius * Mathf.Lerp(minRadiusCoef, maxRadiusCoef, noise);

                if (distance <= localRadius)
                {
                    Vector3Int position = new Vector3Int(x, y, 0);

                    if (occupiedPositions.Contains(position)) continue;

                    clusterPositions.Add(position);
                    occupiedPositions.Add(position);
                }
            }
        }
    }
}
