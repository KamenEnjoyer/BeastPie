
#if UNITY_EDITOR

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

[CustomEditor(typeof(ObstacleType))]
public class ObstacleTypeEditor : Editor
{
    private DefaultAsset obstacleTilesFolder;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(15);
        DrawTileEntryGenerator();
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

        obstacleTilesFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Source Folder",
            obstacleTilesFolder,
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
        if (!TryGetFolderPath(
            obstacleTilesFolder,
            out string folderPath))
            return;

        string[] guids = AssetDatabase.FindAssets(
            "t:TileBase",
            new[] { folderPath }
        );

        var tiles = new List<TileBase>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            TileBase tile =
                AssetDatabase.LoadAssetAtPath<TileBase>(path);

            if (tile != null)
                tiles.Add(tile);
        }

        if (tiles.Count == 0)
        {
            Debug.LogWarning(
                "No TileBase assets were found in the selected folder.",
                target
            );

            return;
        }

        ObstacleType data = (ObstacleType)target;

        Undo.RecordObject(data, "Generate Tile Entry");

        data.clusterRuleTiles.tilesSample = tiles;

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        serializedObject.Update();

        Debug.Log(
            $"TileEntry generated. Tiles added: {tiles.Count}",
            data
        );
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
            Debug.LogWarning(
                "Select a folder containing TileBase assets."
            );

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
