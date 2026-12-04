using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ZoneClustersGeneration : MonoBehaviour
{
    [SerializeField] private Transform tipemapParent;
    [SerializeField] private List<TileBase> tilesSample;

    public static ZoneClustersGeneration Instance;
    private void Awake()
    {
        Instance = this;
    }

    public void GenerateBackClusters(List<ZoneBackgroundTiles.SpriteSet> clusterRuleSprites)
    {
        if (clusterRuleSprites == null || clusterRuleSprites.Count == 0) return;

        GameObject tilemapBase = new GameObject("BackgroundTilemapClustersBase");
        tilemapBase.transform.SetParent(tipemapParent, false);
        tilemapBase.AddComponent<Tilemap>();
        tilemapBase.AddComponent<TilemapRenderer>();
        tilemapBase.GetComponent<TilemapRenderer>().sortingOrder = 1;
        tilemapBase.GetComponent<TilemapRenderer>().sortingLayerName = "Background";

        Dictionary<GameObject, ZoneBackgroundTiles.SpriteSet> tilemapToPlaceList = new Dictionary<GameObject, ZoneBackgroundTiles.SpriteSet>();
        foreach (var entry in clusterRuleSprites)
        {
            int clusterCount = Random.Range(entry.minClusterCount, entry.maxClusterCount + 1);
            if (clusterCount <= 0) continue;

            GameObject tilemapToPlace = new GameObject("BackgroundTilemap" + clusterRuleSprites.IndexOf(entry));
            tilemapToPlace.transform.SetParent(tipemapParent, false);
            tilemapToPlace.AddComponent<Tilemap>();
            tilemapToPlace.AddComponent<TilemapRenderer>();
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingOrder = clusterRuleSprites.IndexOf(entry) + 2;
            tilemapToPlace.GetComponent<TilemapRenderer>().sortingLayerName = "Background";
            tilemapToPlace.AddComponent<ZoneDualGridTilemap>();
            tilemapToPlace.GetComponent<Transform>().position = new Vector3(1, 1, 0);
            tilemapToPlace.AddComponent<TilemapCollider2D>();
            tilemapToPlace.GetComponent<TilemapCollider2D>().compositeOperation = TilemapCollider2D.CompositeOperation.Merge;
            tilemapToPlace.AddComponent<CompositeCollider2D>();
            tilemapToPlace.GetComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            tilemapToPlace.GetComponent<CompositeCollider2D>().isTrigger = true;
            tilemapToPlace.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

            for (int i = 0; i < clusterCount; i++)
            {
                GeneratePerlinCluster(entry.minClusterRadius, 
                                   entry.maxClusterRadius,
                                   tilemapBase.GetComponent<Tilemap>());
            }
            tilemapToPlaceList.Add(tilemapToPlace, entry);
        }
        foreach (var tilemapAndEntry in tilemapToPlaceList)
        {
            tilemapAndEntry.Key.GetComponent<ZoneDualGridTilemap>()
                .RefreshDisplayTilemap(tilesSample, tilemapBase.GetComponent<Tilemap>());

            tilemapAndEntry.Key.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();

            tilemapAndEntry.Key.GetComponent<CompositeCollider2D>().GenerateGeometry();

            Physics2D.SyncTransforms();

            ZoneFillCluster zoneFillCluster = new ZoneFillCluster();
            zoneFillCluster.Setup(
                spacing: tilemapAndEntry.Value.fillSpacing,
                minScale: tilemapAndEntry.Value.minScale,
                maxScale: tilemapAndEntry.Value.maxScale,
                allowedOverlap: tilemapAndEntry.Value.allowedOverlap
            );
            zoneFillCluster.Generate(
                tilemapAndEntry.Key.GetComponent<CompositeCollider2D>(),
                tilemapAndEntry.Key.transform,
                tilemapAndEntry.Value.clusterSprites
            );
            zoneFillCluster = null;
            tilemapAndEntry.Key.GetComponent<Tilemap>().ClearAllTiles();
        }

        tilemapBase.GetComponent<Tilemap>().ClearAllTiles();
    }

    public void GeneratePerlinCluster(int minClusterRadius, int maxClusterRadius, Tilemap tilemap)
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
                    tilemap.SetTile(new Vector3Int(x, y, 0), tilesSample[0]);
                }
            }
        }
    }
}
