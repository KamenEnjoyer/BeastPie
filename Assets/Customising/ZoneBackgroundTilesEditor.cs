#if UNITY_EDITOR

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

[CustomEditor(typeof(ZoneBackgroundTiles))]
public class ZoneBackgroundTilesEditor : Editor
{
    private DefaultAsset baseTilesFolder;
    private DefaultAsset clusterTilesFolder;

    private static readonly Regex suffixRegex =
        new Regex(@"_(\d+)$");

    private void OnEnable()
    {
        string assetPath = AssetDatabase.GetAssetPath(target);
        string parentFolder = Path.GetDirectoryName(assetPath);

        // Base folder
        string baseFolderPath = parentFolder + "/Base";

        baseTilesFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(
            baseFolderPath
        );

        // Cluster folder defaults to the asset's own folder.
        clusterTilesFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(
            parentFolder
        );
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(15);
        DrawBaseTilesGenerator();

        EditorGUILayout.Space(15);
        DrawTileEntryGenerator();
    }

    // ==========================================
    // BASE TILES GENERATOR
    // ==========================================

    private void DrawBaseTilesGenerator()
    {
        EditorGUILayout.LabelField(
            "Automatic Base Tiles Setup",
            EditorStyles.boldLabel
        );

        baseTilesFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Tiles Folder",
            baseTilesFolder,
            typeof(DefaultAsset),
            false
        );

        if (GUILayout.Button("Generate Base Tiles List"))
        {
            GenerateBaseTiles();
        }
    }

    private void GenerateBaseTiles()
    {
        if (!TryGetFolderPath(baseTilesFolder, out string folderPath))
            return;

        string[] guids = AssetDatabase.FindAssets(
            "t:TileBase",
            new[] { folderPath }
        );

        var tiles = new List<ZoneBackgroundTiles.TileBaseEntry>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);

            if (tile == null)
                continue;

            tiles.Add(new ZoneBackgroundTiles.TileBaseEntry
            {
                tile = tile,
                spawnWeight = 1f
            });
        }

        ZoneBackgroundTiles data = (ZoneBackgroundTiles)target;

        Undo.RecordObject(data, "Generate Base Tiles List");

        data.baseTiles = tiles;

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        serializedObject.Update();

        Debug.Log($"Added {tiles.Count} tiles to baseTiles.", data);
    }

    // ==========================================
    // TILE ENTRY GENERATOR
    // ==========================================

    private void DrawTileEntryGenerator()
    {
        EditorGUILayout.LabelField(
            "Tile Entry Generator",
            EditorStyles.boldLabel
        );

        clusterTilesFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Source Folder",
            clusterTilesFolder,
            typeof(DefaultAsset),
            false
        );

        if (GUILayout.Button("Generate Tile Entry"))
        {
            GenerateTileEntry();
        }
    }

    private void GenerateTileEntry()
    {
        if (!TryGetFolderPath(clusterTilesFolder, out string folderPath))
            return;

        string[] guids = AssetDatabase.FindAssets(
            "t:TileBase",
            new[] { folderPath }
        );

        var groups = new Dictionary<string, List<TileBase>>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);

            if (tile == null)
                continue;

            Match match = suffixRegex.Match(tile.name);

            if (!match.Success)
                continue;

            string suffix = match.Groups[1].Value;

            if (!groups.ContainsKey(suffix))
                groups[suffix] = new List<TileBase>();

            groups[suffix].Add(tile);
        }

        if (groups.Count == 0)
        {
            Debug.LogWarning(
                "No TileBase assets with numeric suffixes were found.",
                target
            );
            return;
        }

        var sortedGroups = groups
            .OrderBy(g => int.Parse(g.Key))
            .ThenBy(g => g.Key)
            .ToList();

        foreach (var group in sortedGroups)
        {
            group.Value.Sort(
                (a, b) => string.Compare(
                    a.name,
                    b.name,
                    System.StringComparison.Ordinal
                )
            );
        }

        SerializedObject so = new SerializedObject(target);
        so.Update();

        SerializedProperty entries =
            so.FindProperty("clusterRuleTiles");

        Undo.RecordObject(target, "Generate Tile Entry");

        int newIndex = entries.arraySize;

        entries.InsertArrayElementAtIndex(newIndex);

        SerializedProperty newEntry =
            entries.GetArrayElementAtIndex(newIndex);

        newEntry.FindPropertyRelative("minClusterCount").intValue = 0;
        newEntry.FindPropertyRelative("maxClusterCount").intValue = 2;
        newEntry.FindPropertyRelative("minClusterRadius").intValue = 1;
        newEntry.FindPropertyRelative("maxClusterRadius").intValue = 2;

        SerializedProperty tileSets =
            newEntry.FindPropertyRelative("tilesSet");

        tileSets.ClearArray();

        for (int i = 0; i < sortedGroups.Count; i++)
        {
            tileSets.InsertArrayElementAtIndex(i);

            SerializedProperty tileRange =
                tileSets.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("tilesRange");

            List<TileBase> tiles = sortedGroups[i].Value;

            tileRange.arraySize = tiles.Count;

            for (int j = 0; j < tiles.Count; j++)
            {
                tileRange.GetArrayElementAtIndex(j)
                    .objectReferenceValue = tiles[j];
            }
        }

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();

        Debug.Log(
            $"TileEntry generated. Groups: {sortedGroups.Count}",
            target
        );

        serializedObject.Update();
    }

    // ==========================================
    // SHARED METHODS
    // ==========================================

    private bool TryGetFolderPath(
        DefaultAsset folder,
        out string folderPath)
    {
        folderPath = null;

        if (folder == null)
        {
            Debug.LogWarning("Select a folder containing TileBase assets.");
            return false;
        }

        folderPath = AssetDatabase.GetAssetPath(folder);

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogWarning("Selected asset is not a folder.");
            return false;
        }

        return true;
    }
}

#endif
