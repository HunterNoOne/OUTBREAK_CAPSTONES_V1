using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class InfectedVitalsV2Preview
{
    private const string PrefabPath = "Assets/Resources/UI/InfectedStaminaSkin.prefab";

    [MenuItem("OUTBREAK/Tests/Render Infected V2 Vitals Preview")]
    public static void Render()
    {
        Directory.CreateDirectory("Artifacts/InfectedHUD");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[Infected V2 HUD] Vitals prefab is missing.");
            return;
        }

        RenderPipelineAsset defaultPipeline = GraphicsSettings.defaultRenderPipeline;
        RenderPipelineAsset qualityPipeline = QualitySettings.renderPipeline;
        var scene = EditorSceneManager.NewPreviewScene();
        GameObject cameraObject = new GameObject("Vitals Preview Camera", typeof(Camera));
        GameObject canvasObject = new GameObject("Vitals Preview Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.layer = 5;
        GameObject vitals = Object.Instantiate(prefab, canvasObject.transform, false);
        SetLayer(canvasObject, 5);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasObject, scene);

        try
        {
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.04f, 0.05f);
            camera.orthographic = true;
            camera.cullingMask = 1 << 5;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvasObject.GetComponent<CanvasScaler>().enabled = false;

            RectTransform rect = (RectTransform)vitals.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(32f, 28f);
            rect.sizeDelta = new Vector2(470f, 408f);
            InfectedStaminaSkin skin = vitals.GetComponent<InfectedStaminaSkin>();
            skin.Refresh(0.62f, "62 / 100", "ĐANG CHẠY", false, true);
            skin.RefreshHealth(0.48f, 48f, 100f, false, false);

            Capture(camera, canvas, 1920, 1080, "vitals-v2-1080.png");
            Debug.Log("[Infected V2 HUD] Preview saved to Artifacts/InfectedHUD/vitals-v2-1080.png");
        }
        finally
        {
            Object.DestroyImmediate(vitals);
            Object.DestroyImmediate(canvasObject);
            Object.DestroyImmediate(cameraObject);
            EditorSceneManager.ClosePreviewScene(scene);
            QualitySettings.renderPipeline = qualityPipeline;
            GraphicsSettings.defaultRenderPipeline = defaultPipeline;
        }
    }

    private static void SetLayer(GameObject root, int layer)
    {
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            transform.gameObject.layer = layer;
    }

    private static void Capture(Camera camera, Canvas canvas, int width, int height, string filename)
    {
        RenderTexture texture = new RenderTexture(width, height, 24);
        RenderTexture previous = RenderTexture.active;
        Texture2D output = null;
        try
        {
            camera.targetTexture = texture;
            camera.aspect = (float)width / height;
            canvas.scaleFactor = (float)width / 1920f;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = texture;
            output = new Texture2D(width, height, TextureFormat.RGBA32, false);
            output.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            output.Apply();
            File.WriteAllBytes(Path.Combine("Artifacts/InfectedHUD", filename), output.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            if (output != null) Object.DestroyImmediate(output);
            Object.DestroyImmediate(texture);
        }
    }
}
