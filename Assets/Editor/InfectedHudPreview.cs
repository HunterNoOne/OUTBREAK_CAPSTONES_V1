using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class InfectedHudPreview
    {
        [MenuItem("OUTBREAK/Tests/Render Infected HUD previews")]
        public static void Render()
        {
            Directory.CreateDirectory("Artifacts/InfectedHUD");
            RenderPipelineAsset defaultPipeline = GraphicsSettings.defaultRenderPipeline;
            RenderPipelineAsset qualityPipeline = QualitySettings.renderPipeline;
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject cameraObject = new GameObject("HUD preview camera", typeof(Camera));
            GameObject hudObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(InfectedHudPrefabBuilder.PrefabPath));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(hudObject, scene);
            try
            {
                // UI preview only: the saved project pipeline is restored before returning.
                GraphicsSettings.defaultRenderPipeline = null;
                QualitySettings.renderPipeline = null;
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.045f, 0.065f, 0.075f);
                camera.orthographic = true;
                camera.cullingMask = 1 << 5;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                Canvas canvas = hudObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                hudObject.GetComponent<CanvasScaler>().enabled = false;
                hudObject.GetComponent<CanvasGroup>().alpha = 1f;
                var slots = hudObject.GetComponentsInChildren<InfectedAbilitySlotUI>();
                foreach (var slot in slots) slot.Refresh(0f, 10f, false);
                Capture(camera, canvas, 1920, 1080, "ready-1080.png");
                slots[0].Refresh(0f, 7f, true);
                slots[1].Refresh(8f, 20f, false);
                slots[2].Refresh(5.6f, 12f, false);
                slots[3].Refresh(40f, 45f, true, 0.65f);
                Capture(camera, canvas, 1920, 1080, "active-1080.png");
                Capture(camera, canvas, 1280, 720, "active-720.png");
                Debug.Log("[Infected QA] HUD previews saved to Artifacts/InfectedHUD.");
            }
            finally
            {
                Object.DestroyImmediate(hudObject);
                Object.DestroyImmediate(cameraObject);
                EditorSceneManager.ClosePreviewScene(scene);
                QualitySettings.renderPipeline = qualityPipeline;
                GraphicsSettings.defaultRenderPipeline = defaultPipeline;
            }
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
}
