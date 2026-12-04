using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ZoneDualGridTilemap : MonoBehaviour
{
    protected static Vector3Int[] NEIGHBOURS = new Vector3Int[] {
        new Vector3Int(0, 0, 0),
        new Vector3Int(1, 0, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(1, 1, 0)
    };

    protected static Dictionary<Tuple<bool, bool, bool, bool>, TileBase> neighbourTupleToTile;

    private Tilemap tilemapToPlace;
    private Tilemap tilemapBase;

    private TileBase baseTile;

    // The tiles on the display tilemap will recalculate themselves based on the placeholder tilemap
    public void RefreshDisplayTilemap(List<TileBase> tilesSample, Tilemap tilemapBase)
    {
        tilemapToPlace = gameObject.GetComponent<Tilemap>(); //Возможно, присвоить класс объекту
        this.tilemapBase = tilemapBase;
        baseTile = tilesSample[0];

        neighbourTupleToTile = new() {
            {new (true, true, true, true), tilesSample[6]},
            {new (false, false, false, true), tilesSample[12]}, // OUTER_BOTTOM_RIGHT
            {new (false, false, true, false), tilesSample[0]}, // OUTER_BOTTOM_LEFT
            {new (false, true, false, false), tilesSample[8]}, // OUTER_TOP_RIGHT
            {new (true, false, false, false), tilesSample[14]}, // OUTER_TOP_LEFT
            {new (false, true, false, true), tilesSample[1]}, // EDGE_RIGHT
            {new (true, false, true, false), tilesSample[11]}, // EDGE_LEFT
            {new (false, false, true, true), tilesSample[3]}, // EDGE_BOTTOM
            {new (true, true, false, false), tilesSample[9]}, // EDGE_TOP
            {new (false, true, true, true), tilesSample[5]}, // INNER_BOTTOM_RIGHT
            {new (true, false, true, true), tilesSample[2]}, // INNER_BOTTOM_LEFT
            {new (true, true, false, true), tilesSample[10]}, // INNER_TOP_RIGHT
            {new (true, true, true, false), tilesSample[7]}, // INNER_TOP_LEFT
            {new (false, true, true, false), tilesSample[13]}, // DUAL_UP_RIGHT
            {new (true, false, false, true), tilesSample[4]}, // DUAL_DOWN_RIGHT
            {new (false, false, false, false), null},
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

        var possibleTile = neighbourTupleToTile[neighbourTuple];
        if (possibleTile != null)
            return possibleTile;
        else return null;
    }

    private bool getPlaceholderTileTypeAt(Vector3Int coords)
    {
        if (tilemapBase.GetTile(coords) == baseTile) return true;
        else return false;
    }
}