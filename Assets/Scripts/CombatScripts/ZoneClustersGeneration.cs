using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using static UnityEngine.EventSystems.EventTrigger;

public class ZoneClustersGeneration : MonoBehaviour
{
    [SerializeField] private Transform tipemapParent;

    [Min(0.01f)]
    [SerializeField] private float boundaryNoiseScale = 0.15f;

    public static ZoneClustersGeneration Instance;
    private void Awake()
    {
        Instance = this;
    }

    public void GenerateBackClusters(List<ZoneBackgroundTiles.TileEntry> clusterRuleTiles)
    {
        if (clusterRuleTiles == null || clusterRuleTiles.Count == 0) return;

        GameObject tilemapBase = new GameObject("BackgroundTilemapClustersBase");
        tilemapBase.transform.SetParent(tipemapParent, false);
        tilemapBase.AddComponent<Tilemap>();
        tilemapBase.AddComponent<TilemapRenderer>();
        tilemapBase.GetComponent<TilemapRenderer>().sortingOrder = 1;
        tilemapBase.GetComponent<TilemapRenderer>().sortingLayerName = "Background";

        List<GameObject> tilemapToPlaceList = new List<GameObject>();
        foreach (var entry in clusterRuleTiles)
        {
            int clusterCount = Random.Range(entry.minClusterCount, entry.maxClusterCount + 1);
            if (clusterCount <= 0) continue;

            GameObject tilemapToPlace = new GameObject("BackgroundTilemap" + clusterRuleTiles.IndexOf(entry));
            tilemapToPlace.transform.SetParent(tipemapParent, false);
            tilemapToPlace.AddComponent<Tilemap>();
            tilemapToPlace.AddComponent<TilemapRenderer>();
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingOrder = clusterRuleTiles.IndexOf(entry) + 2;
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingLayerName = "Background";
            tilemapToPlace.AddComponent<ZoneDualGridTilemap>();
            tilemapToPlace.GetComponent<Transform>().position = new Vector3(1, 1, 0);

            for (int i = 0; i < clusterCount; i++)
            {
                GenerateOneCluster(entry.tilesSet[0].tilesRange[0], 
                                   entry.minClusterRadius, 
                                   entry.maxClusterRadius,
                                   tilemapBase.GetComponent<Tilemap>());
            }
            tilemapToPlaceList.Add(tilemapToPlace);
        }
        foreach (var entry in clusterRuleTiles)
        {
            tilemapToPlaceList[clusterRuleTiles.IndexOf(entry)].GetComponent<ZoneDualGridTilemap>()
                .RefreshDisplayTilemap(entry.tilesSet, tilemapBase.GetComponent<Tilemap>());

        }

        tilemapBase.GetComponent<Tilemap>().ClearAllTiles();
    }

    public void GenerateOneCluster(TileBase tile, int minClusterRadius, int maxClusterRadius, Tilemap tilemap)
    {
        Vector3Int minCell = ZoneGeneration.Instance.GetCellBounds()[0];
        Vector3Int maxCell = ZoneGeneration.Instance.GetCellBounds()[1];

        int centerX = Random.Range(minCell.x, maxCell.x + 1);
        int centerY = Random.Range(minCell.y, maxCell.y + 1);

        int radius = Random.Range(minClusterRadius, maxClusterRadius + 1);

        float offsetX = Random.Range(0f, 1000f);
        float offsetY = Random.Range(0f, 1000f);

        int extent = Mathf.CeilToInt(radius * 1.2f);

        for (int x = centerX - extent; x <= centerX + extent; x++)
        {
            for (int y = centerY - extent; y <= centerY + extent; y++)
            {
                if (x < minCell.x || x > maxCell.x ||
                    y < minCell.y || y > maxCell.y)
                    continue;

                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(centerX, centerY)
                );

                float noise = Mathf.PerlinNoise(
                    (x + offsetX) * boundaryNoiseScale,
                    (y + offsetY) * boundaryNoiseScale
                );

                float localRadius = radius * Mathf.Lerp(0.65f, 1.2f, noise);

                if (distance <= localRadius)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }
        }
    }
}
