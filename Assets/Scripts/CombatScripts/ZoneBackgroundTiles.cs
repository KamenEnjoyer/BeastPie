using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Zone Background Tiles")]
public class ZoneBackgroundTiles : ScriptableObject
{
    [Serializable]
    public struct TileSet
    {
        public List<TileBase> tilesRange;
    }

    [Serializable]
    public struct TileEntry
    {
        [SerializeField]
        public List<TileSet> tilesSet;

        [SerializeField] public int minClusterCount;
        [SerializeField] public int maxClusterCount;

        [Min(1)]
        [SerializeField] public int minClusterRadius;
        [Min(1)]
        [SerializeField] public int maxClusterRadius;
    }

    [Serializable]
    public struct TileBaseEntry
    {
        public TileBase tile;
        [Min(0f)]
        public float spawnWeight;
    }

    public List<TileBaseEntry> baseTiles;
    public List<TileEntry> clusterRuleTiles;
}
