
#if UNITY_EDITOR

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

[CustomEditor(typeof(ZoneBackgroundTiles))]
public class ZoneBackgroundTilesEditor : Editor
{
    private DefaultAsset baseTilesFolder;
    private Texture2D spriteSourceTexture;

    private void OnEnable()
    {
        string assetPath = AssetDatabase.GetAssetPath(target);
        string parentFolder = Path.GetDirectoryName(assetPath);

        string baseFolderPath = parentFolder + "/Base";

        baseTilesFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(
            baseFolderPath
        );
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(15);
        DrawBaseTilesGenerator();

        EditorGUILayout.Space(15);
        DrawSpriteSetGenerator();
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

        Debug.Log(
            $"Added {tiles.Count} tiles to baseTiles.",
            data
        );
    }

    // ==========================================
    // SPRITE SET GENERATOR
    // ==========================================

    private void DrawSpriteSetGenerator()
    {
        EditorGUILayout.LabelField(
            "Sprite Set Generator",
            EditorStyles.boldLabel
        );

        spriteSourceTexture = (Texture2D)EditorGUILayout.ObjectField(
            "Source Texture",
            spriteSourceTexture,
            typeof(Texture2D),
            false
        );

        EditorGUILayout.HelpBox(
            "Select a sliced Sprite Texture. All sprites " +
            "inside the texture will be added to a new SpriteSet.",
            MessageType.Info
        );

        GUI.enabled = spriteSourceTexture != null;

        if (GUILayout.Button("Generate Sprite Set"))
        {
            GenerateSpriteSet();
        }

        GUI.enabled = true;
    }

    private void GenerateSpriteSet()
    {
        if (spriteSourceTexture == null)
            return;

        string texturePath =
            AssetDatabase.GetAssetPath(spriteSourceTexture);

        Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(texturePath);

        var sprites = new List<Sprite>();

        foreach (Object asset in assets)
        {
            if (asset is Sprite sprite)
                sprites.Add(sprite);
        }

        if (sprites.Count == 0)
        {
            Debug.LogWarning(
                "No sliced sprites found in the selected texture.",
                target
            );

            return;
        }

        sprites = sprites
            .OrderBy(sprite => sprite.name)
            .ToList();

        ZoneBackgroundTiles data =
            (ZoneBackgroundTiles)target;

        Undo.RecordObject(data, "Generate Sprite Set");

        if (data.spriteSets == null)
        {
            data.spriteSets =
                new List<ZoneBackgroundTiles.SpriteSet>();
        }

        var newSet = new ZoneBackgroundTiles.SpriteSet
        {
            clusterSprites = sprites,

            minClusterCount = -1,
            maxClusterCount = 3,

            minClusterRadius = 1,
            maxClusterRadius = 3,

            fillSpacing = 0.05f,

            minScale = 1f,
            maxScale = 1f,

            allowedOverlap = 0.05f
        };

        data.spriteSets.Add(newSet);

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        serializedObject.Update();

        Debug.Log(
            $"SpriteSet generated. Sprites added: {sprites.Count}",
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
