using UnityEngine;
using UnityEditor;
using System.IO;

public class ItemIconGenerator : EditorWindow
{
    public GameObject itemPrefab;
    public Vector3 cameraOffset = new Vector3(0, 0, -2);
    public Vector3 modelRotation = new Vector3(0, 0, 0);
    public Color backgroundColor = new Color(0, 0, 0, 0);
    public int resolution = 512;
    public float orthographicSize = 1f;
    public string savePath = "Assets/Icons";

    // Variables for preview
    private RenderTexture previewRenderTexture;
    private Texture2D previewTexture;

    [MenuItem("Outbreak/Item Icon Generator")]
    public static void ShowWindow()
    {
        GetWindow<ItemIconGenerator>("Icon Generator");
    }

    void OnEnable()
    {
        UpdatePreview();
    }

    void OnDisable()
    {
        CleanupPreview();
    }

    void OnGUI()
    {
        GUILayout.Label("Generate Icon from Prefab", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();

        itemPrefab = (GameObject)EditorGUILayout.ObjectField("Item Prefab", itemPrefab, typeof(GameObject), false);
        cameraOffset = EditorGUILayout.Vector3Field("Camera Offset", cameraOffset);
        modelRotation = EditorGUILayout.Vector3Field("Model Rotation", modelRotation);
        orthographicSize = EditorGUILayout.FloatField("Orthographic Size (Zoom)", orthographicSize);
        backgroundColor = EditorGUILayout.ColorField("Background Color", backgroundColor);
        resolution = EditorGUILayout.IntField("Resolution", resolution);
        savePath = EditorGUILayout.TextField("Save Path", savePath);

        if (EditorGUI.EndChangeCheck())
        {
            UpdatePreview();
        }

        GUILayout.Space(10);
        GUILayout.Label("Preview:", EditorStyles.boldLabel);
        
        if (previewTexture != null)
        {
            // Draw a checkerboard-like transparent background area
            Rect previewRect = GUILayoutUtility.GetRect(256, 256, GUILayout.ExpandWidth(false));
            EditorGUI.DrawTextureTransparent(previewRect, previewTexture, ScaleMode.ScaleToFit);
        }
        else
        {
            GUILayout.Label("No preview available. Assign an Item Prefab.", EditorStyles.helpBox);
        }

        GUILayout.Space(15);

        if (GUILayout.Button("Generate Sprite", GUILayout.Height(40)))
        {
            GenerateIcon();
        }
    }

    void CleanupPreview()
    {
        if (previewRenderTexture != null)
        {
            previewRenderTexture.Release();
            DestroyImmediate(previewRenderTexture);
        }
        if (previewTexture != null)
        {
            DestroyImmediate(previewTexture);
        }
    }

    void UpdatePreview()
    {
        if (itemPrefab == null)
        {
            CleanupPreview();
            return;
        }

        CleanupPreview();

        int previewRes = 256;
        previewRenderTexture = new RenderTexture(previewRes, previewRes, 24);
        previewTexture = new Texture2D(previewRes, previewRes, TextureFormat.ARGB32, false);

        // Instantiate a clone for preview
        GameObject previewObj = Instantiate(itemPrefab, Vector3.zero, Quaternion.Euler(modelRotation));
        previewObj.hideFlags = HideFlags.HideAndDontSave; // Keep it out of hierarchy
        
        // Remove all scripts to avoid side effects (like spawning particles or errors in edit mode)
        MonoBehaviour[] scripts = previewObj.GetComponentsInChildren<MonoBehaviour>();
        foreach (var script in scripts)
        {
            DestroyImmediate(script);
        }

        GameObject cameraObj = new GameObject("IconCamera");
        cameraObj.hideFlags = HideFlags.HideAndDontSave;
        Camera cam = cameraObj.AddComponent<Camera>();
        
        cam.backgroundColor = backgroundColor;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.orthographic = true;
        cam.orthographicSize = orthographicSize;
        
        cameraObj.transform.position = previewObj.transform.position + cameraOffset;
        cameraObj.transform.LookAt(previewObj.transform);

        cam.targetTexture = previewRenderTexture;
        
        // Render view
        cam.Render();
        
        // Read pixels into preview texture
        RenderTexture.active = previewRenderTexture;
        previewTexture.ReadPixels(new Rect(0, 0, previewRes, previewRes), 0, 0);
        previewTexture.Apply();

        // Cleanup temporary objects
        cam.targetTexture = null;
        RenderTexture.active = null;
        DestroyImmediate(cameraObj);
        DestroyImmediate(previewObj);
    }

    void GenerateIcon()
    {
        if (itemPrefab == null)
        {
            Debug.LogError("No item prefab assigned!");
            return;
        }

        GameObject previewObj = Instantiate(itemPrefab, Vector3.zero, Quaternion.Euler(modelRotation));
        
        MonoBehaviour[] scripts = previewObj.GetComponentsInChildren<MonoBehaviour>();
        foreach(var script in scripts)
        {
            DestroyImmediate(script);
        }

        GameObject cameraObj = new GameObject("IconCamera");
        Camera cam = cameraObj.AddComponent<Camera>();
        
        cam.backgroundColor = backgroundColor;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.orthographic = true;
        cam.orthographicSize = orthographicSize;
        
        cameraObj.transform.position = previewObj.transform.position + cameraOffset;
        cameraObj.transform.LookAt(previewObj.transform);

        RenderTexture renderTexture = new RenderTexture(resolution, resolution, 24);
        cam.targetTexture = renderTexture;
        
        cam.Render();
        
        RenderTexture.active = renderTexture;
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.ARGB32, false);
        texture.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
        texture.Apply();

        cam.targetTexture = null;
        RenderTexture.active = null;
        DestroyImmediate(renderTexture);
        DestroyImmediate(cameraObj);
        DestroyImmediate(previewObj);

        byte[] bytes = texture.EncodeToPNG();
        
        if (!Directory.Exists(savePath))
        {
            Directory.CreateDirectory(savePath);
        }

        string fileName = itemPrefab.name + "_Icon.png";
        string fullPath = Path.Combine(savePath, fileName);
        
        File.WriteAllBytes(fullPath, bytes);
        AssetDatabase.Refresh();
        
        // Force the asset to import as Sprite
        string assetPath = savePath + "/" + fileName;
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            
            importer.SaveAndReimport();
        }

        Debug.Log("Sprite icon generated successfully: " + assetPath);
    }
}
