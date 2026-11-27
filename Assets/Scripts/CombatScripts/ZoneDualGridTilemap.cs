using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using static UnityEngine.EventSystems.EventTrigger;

public class ZoneDualGridTilemap : MonoBehaviour
{
    protected static Vector3Int[] NEIGHBOURS = new Vector3Int[] {
        new Vector3Int(0, 0, 0),
        new Vector3Int(1, 0, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(1, 1, 0)
    };

    protected static Dictionary<Tuple<bool, bool, bool, bool>, List<TileBase>> neighbourTupleToTile;

    private Tilemap tilemapToPlace;
    private Tilemap tilemapBase;

    // The tiles on the display tilemap will recalculate themselves based on the placeholder tilemap
    public void RefreshDisplayTilemap(List<ZoneBackgroundTiles.TileSet> tiles, Tilemap tilemapBase)
    {
        tilemapToPlace = gameObject.GetComponent<Tilemap>(); //Возможно, присвоить класс объекту
        this.tilemapBase = tilemapBase;
        Debug.Log("Generating neighbourTupleToTile for zone: " + tiles.Count); //15
        neighbourTupleToTile = new() {
            {new (true, true, true, true), tiles[6].tilesRange},
            {new (false, false, false, true), tiles[12].tilesRange}, // OUTER_BOTTOM_RIGHT
            {new (false, false, true, false), tiles[0].tilesRange}, // OUTER_BOTTOM_LEFT
            {new (false, true, false, false), tiles[8].tilesRange}, // OUTER_TOP_RIGHT
            {new (true, false, false, false), tiles[14].tilesRange}, // OUTER_TOP_LEFT
            {new (false, true, false, true), tiles[1].tilesRange}, // EDGE_RIGHT
            {new (true, false, true, false), tiles[11].tilesRange}, // EDGE_LEFT
            {new (false, false, true, true), tiles[3].tilesRange}, // EDGE_BOTTOM
            {new (true, true, false, false), tiles[9].tilesRange}, // EDGE_TOP
            {new (false, true, true, true), tiles[5].tilesRange}, // INNER_BOTTOM_RIGHT
            {new (true, false, true, true), tiles[2].tilesRange}, // INNER_BOTTOM_LEFT
            {new (true, true, false, true), tiles[10].tilesRange}, // INNER_TOP_RIGHT
            {new (true, true, true, false), tiles[7].tilesRange}, // INNER_TOP_LEFT
            {new (false, true, true, false), tiles[13].tilesRange}, // DUAL_UP_RIGHT
            {new (true, false, false, true), tiles[4].tilesRange}, // DUAL_DOWN_RIGHT
            {new (false, false, false, false), null},
            //{new (false, false, false, false), tiles[12]}, //OLD
        };

        Vector3Int minCell = ZoneGeneration.Instance.GetCellBounds()[0];
        Vector3Int maxCell = ZoneGeneration.Instance.GetCellBounds()[1];

        for (int i = minCell.x; i < maxCell.x; i++)
        {
            for (int j = minCell.y; j < maxCell.y; j++)
            {
                setDisplayTile(new Vector3Int(i, j, 0));
            }
        }
    }

    protected void setDisplayTile(Vector3Int pos)
    {
        for (int i = 0; i < NEIGHBOURS.Length; i++)
        {
            Vector3Int newPos = pos + NEIGHBOURS[i];
            tilemapToPlace.SetTile(newPos, calculateDisplayTile(newPos));
        }
    }

    protected TileBase calculateDisplayTile(Vector3Int coords)
    {
        // 4 neighbours
        bool topRight = getPlaceholderTileTypeAt(coords - NEIGHBOURS[0]);
        bool topLeft = getPlaceholderTileTypeAt(coords - NEIGHBOURS[1]);
        bool botRight = getPlaceholderTileTypeAt(coords - NEIGHBOURS[2]);
        bool botLeft = getPlaceholderTileTypeAt(coords - NEIGHBOURS[3]);

        Tuple<bool, bool, bool, bool> neighbourTuple = new(topLeft, topRight, botLeft, botRight);

        var possibleTiles = neighbourTupleToTile[neighbourTuple];
        if (possibleTiles != null)
            return possibleTiles[UnityEngine.Random.Range(0, possibleTiles.Count)];
        else return null;
    }

    private bool getPlaceholderTileTypeAt(Vector3Int coords)
    {
        if (tilemapBase.GetTile(coords)) return true;
        else return false;
    }
}