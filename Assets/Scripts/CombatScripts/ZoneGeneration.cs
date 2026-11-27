using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ZoneGeneration : MonoBehaviour
{
    public Tilemap backgroundTilemap;

    [Min(0)]
    [SerializeField] private int padding = 2;

    private Camera targetCamera;

    private Vector3Int minCell;
    private Vector3Int maxCell;

    public static ZoneGeneration Instance;
    private void Awake()
    {
        Instance = this;
    }

    public void Generate(ZoneBackgroundTiles tilesSet)
    {
        targetCamera = Camera.main;
        GetVisibleCellBounds();

        GenerateBackground(tilesSet.baseTiles);

        ZoneClustersGeneration.Instance?.GenerateBackClusters(tilesSet.clusterRuleTiles);

        //GenerateBackClusters(tilesSet.clusterRuleTiles);
    }

    public void GetVisibleCellBounds()
    {
        float distance = Vector3.Dot(
            backgroundTilemap.transform.position - targetCamera.transform.position,
            targetCamera.transform.forward
        );

        Vector3 bottomLeft = targetCamera.ViewportToWorldPoint(
            new Vector3(0f, 0f, distance)
        );

        Vector3 topRight = targetCamera.ViewportToWorldPoint(
            new Vector3(1f, 1f, distance)
        );

        minCell = backgroundTilemap.WorldToCell(bottomLeft);
        maxCell = backgroundTilemap.WorldToCell(topRight);

        minCell.x -= padding;
        minCell.y -= padding;

        maxCell.x += padding;
        maxCell.y += padding;
    }

    public Vector3Int[] GetCellBounds()
    {
        return new Vector3Int[] { minCell, maxCell };
    }

    public void GenerateBackground(List<ZoneBackgroundTiles.TileBaseEntry> baseTiles)
    {
        if (baseTiles == null || baseTiles.Count == 0)
        {
            Debug.LogError("Base Tiles are not assigned.", this);
            return;
        }

        backgroundTilemap.ClearAllTiles();

        float totalWeight = 0;
        for (int i = 0; i < baseTiles.Count; i++)
        {
            totalWeight += baseTiles[i].spawnWeight;
        }

        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                backgroundTilemap.SetTile(
                    new Vector3Int(x, y, 0),
                    ChooseTile(baseTiles, totalWeight)
                );
            }
        }

        backgroundTilemap.RefreshAllTiles();
    }

    private TileBase ChooseTile(List<ZoneBackgroundTiles.TileBaseEntry> candidates, float totalWeight)
    {
        float roll = Random.value * totalWeight;

        foreach (var entry in candidates)
        {
            roll -= entry.spawnWeight;

            if (roll <= 0f) return entry.tile;
        }

        return candidates[candidates.Count - 1].tile;
    }
}
