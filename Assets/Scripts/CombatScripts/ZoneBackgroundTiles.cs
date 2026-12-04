using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Zone Background Tiles")]
public class ZoneBackgroundTiles : ScriptableObject
{
    [Serializable]
    public struct TileBaseEntry
    {
        public TileBase tile;
        [Min(0f)]
        public float spawnWeight;
    }

    [Serializable]
    public struct SpriteSet
    {
        public List<Sprite> clusterSprites;

        [Header("Cluster settings")]
        public int minClusterCount;
        public int maxClusterCount;

        [Min(1)]
        public int minClusterRadius;
        [Min(1)]
        public int maxClusterRadius;

        [Header("Fill settings")]
        public float fillSpacing;
        [Min(0f)]
        public float minScale;
        [Min(0f)]
        public float maxScale;
        public float allowedOverlap;
    }

    public List<TileBaseEntry> baseTiles;
    public List<SpriteSet> spriteSets;
}
