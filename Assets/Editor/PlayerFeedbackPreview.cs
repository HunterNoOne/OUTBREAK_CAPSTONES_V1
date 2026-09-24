using System.IO;
using OUTBREAK.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class PlayerFeedbackPreview
    {
        public static void Render()
        {
            Directory.CreateDirectory("Artifacts/PlayerFeedback");
            RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;
            RenderPipelineAsset quality = QualitySettings.renderPipeline;
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject cameraObject = new GameObject("Feedback preview camera", typeof(Camera));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var roots = new System.Collections.Generic.List<GameObject>();
            try
            {
                GraphicsSettings.defaultRenderPipeline = null; QualitySettings.renderPipeline = null;
                Camera camera = cameraObject.GetComponent<Camera>(); camera.scene = scene;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.045f, 0.06f, 0.07f);
                camera.orthographic = true; camera.nearClipPlane = 0.1f; camera.farClipPlane = 20f; camera.cullingMask = 1 << 5;
                RectTransform board = PlayerFeedbackAssetsBuilder.Node("Comparison", null, Vector2.zero, new Vector2(1920f, 1080f));
                Canvas boardCanvas = board.gameObject.AddComponent<Canvas>(); boardCanvas.sortingOrder = 20; roots.Add(board.gameObject);
                GameObject survivor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Player/Prefabs/StaminaHUD.prefab"), board, false);
                var survivorRect = (RectTransform)survivor.transform; survivorRect.anchoredPosition = new Vector2(40f, 860f);
                PlayerFeedbackAssetsBuilder.Label("SurvivorLabel", board, "SURVIVOR / CHUNG TRƯỚC TRẬN", new Vector2(40f, 990f), new Vector2(420f, 28f), 18, Color.white);
                GameObject infected = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerFeedbackAssetsBuilder.Root + "InfectedStaminaSkin.prefab"), board, false);
                ((RectTransform)infected.transform).anchoredPosition = new Vector2(520f, 860f);
                infected.GetComponent<InfectedStaminaSkin>().Refresh(0.56f, "56 / 100", "ĐANG CHẠY", false, true);
                var infectedLabel = PlayerFeedbackAssetsBuilder.Label("InfectedLabel", board, "INFECTED", new Vector2(520f, 990f), new Vector2(420f, 28f), 18, Color.white);
                GameObject abilities = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(InfectedHudPrefabBuilder.PrefabPath)); roots.Add(abilities);
                var abilitySlots = abilities.GetComponentsInChildren<InfectedAbilitySlotUI>();
                abilitySlots[0].Refresh(0f, 7f, true); abilitySlots[1].Refresh(8f, 20f, false);
                abilitySlots[2].Refresh(5.6f, 12f, false); abilitySlots[3].Refresh(40f, 45f, true, 0.65f);
                GameObject conditions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerFeedbackAssetsBuilder.Root + "PlayerConditionHUD.prefab")); roots.Add(conditions);
                var conditionSlots = conditions.GetComponentsInChildren<ConditionIconView>(true);
                var catalog = AssetDatabase.LoadAssetAtPath<StatusEffectCatalog>(PlayerFeedbackAssetsBuilder.Root + "StatusEffectCatalog.asset");
                var fever = catalog.Find(TemporaryStatusEffect.Fever);
                var paralysis = catalog.Find(TemporaryStatusEffect.Paralysis);
                var exhaustion = catalog.Find(TemporaryStatusEffect.Exhaustion);
                conditionSlots[0].gameObject.SetActive(true); conditionSlots[0].Refresh(1, fever.Icon(3), fever.label, 3, fever.color, true, 2.4f, 6f, false);
                conditionSlots[1].gameObject.SetActive(true); conditionSlots[1].Refresh(8, paralysis.Icon(2), paralysis.label, 2, paralysis.color, true, 1.4f, 3f, false);
                conditionSlots[2].gameObject.SetActive(true); conditionSlots[2].Refresh(4, exhaustion.Icon(1), exhaustion.label, 1, exhaustion.color, false, 18f, 30f, false);
                foreach (GameObject root in roots)
                {
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                    Canvas canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1f;
                    CanvasScaler scaler = root.GetComponent<CanvasScaler>(); if (scaler != null) scaler.enabled = false;
                }
                Capture(camera, roots, 1920, 1080, "hud-upgrade-1080.png");
                Capture(camera, roots, 1280, 720, "hud-upgrade-720.png");
                abilities.SetActive(false); infected.SetActive(false); infectedLabel.gameObject.SetActive(false);
                var so = new SerializedObject(conditions.GetComponent<PlayerConditionHUD>());
                ((CanvasGroup)so.FindProperty("downedGroup").objectReferenceValue).alpha = 1f;
                ((Text)so.FindProperty("downedTimer").objectReferenceValue).text = "GỤC NGÃ  ·  18s";
                Capture(camera, roots, 1920, 1080, "downed-overlay-1080.png");
                Debug.Log("[Feedback QA] UI preview images exported. These previews verify layout, not world depth-of-field.");
            }
            finally
            {
                foreach (var root in roots) if (root != null) Object.DestroyImmediate(root);
                Object.DestroyImmediate(cameraObject); EditorSceneManager.ClosePreviewScene(scene);
                QualitySettings.renderPipeline = quality; GraphicsSettings.defaultRenderPipeline = pipeline;
            }
        }
        private static void Capture(Camera camera, System.Collections.Generic.List<GameObject> roots, int width, int height, string name)
        {
            RenderTexture target = new RenderTexture(width, height, 24); RenderTexture previous = RenderTexture.active; Texture2D texture = null;
            try
            {
                camera.targetTexture = target; camera.aspect = (float)width / height;
                foreach (var root in roots) root.GetComponent<Canvas>().scaleFactor = (float)width / 1920f;
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false); texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                File.WriteAllBytes("Artifacts/PlayerFeedback/" + name, texture.EncodeToPNG());
            }
            finally { camera.targetTexture = null; RenderTexture.active = previous; if (texture != null) Object.DestroyImmediate(texture); Object.DestroyImmediate(target); }
        }
    }
}
