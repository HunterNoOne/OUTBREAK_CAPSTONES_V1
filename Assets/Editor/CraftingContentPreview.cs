using System.IO;
using Outbreak.Crafting;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class CraftingContentPreview
    {
        private const string Output = "Artifacts/Crafting";

        [MenuItem("OUTBREAK/Tests/Render Survivor Crafting Preview")]
        public static void Render()
        {
            Directory.CreateDirectory(Output);
            RenderStation();
            RenderUi(1920, 1080, "crafting-ui-1080.png");
            RenderUi(1280, 720, "crafting-ui-720.png");
            Debug.Log("[Crafting] Station and UI previews exported.");
        }

        private static void RenderStation()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject station = null;
            GameObject bandage = null;
            GameObject antiseptic = null;
            GameObject medicalCase = null;
            GameObject floor = null;
            GameObject cameraObject = null;
            GameObject lightObject = null;
            try
            {
                station = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefab/Crafting/MedicalCraftingStation.prefab"));
                bandage = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefab/Crafting/Resources/BandageBundle.prefab"));
                antiseptic = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefab/Crafting/Resources/AntisepticBottle.prefab"));
                medicalCase = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefab/Crafting/Resources/EmptyMedicalCase.prefab"));
                floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                cameraObject = new GameObject("PreviewCamera", typeof(Camera), typeof(HDAdditionalCameraData));
                lightObject = new GameObject("KeyLight", typeof(Light), typeof(HDAdditionalLightData));
                foreach (GameObject obj in new[] { station, bandage, antiseptic, medicalCase, floor, cameraObject, lightObject })
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj, scene);

                floor.transform.localScale = Vector3.one * 2f;
                Renderer floorRenderer = floor.GetComponent<Renderer>();
                floorRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Prefab/Crafting/Materials/CraftDark.mat");
                bandage.transform.position = new Vector3(-0.55f, 1.32f, -0.1f);
                antiseptic.transform.position = new Vector3(0f, 1.32f, -0.1f);
                medicalCase.transform.position = new Vector3(0.58f, 1.3f, -0.1f);

                Light light = lightObject.GetComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 80000f;
                lightObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.035f, 0.04f);
                camera.transform.position = new Vector3(3.4f, 2.65f, -4.7f);
                camera.transform.LookAt(new Vector3(0f, 1.05f, 0f));
                Capture(camera, 1200, 900, Output + "/medical-crafting-station.png");
            }
            finally
            {
                foreach (GameObject obj in new[] { station, bandage, antiseptic, medicalCase, floor, cameraObject, lightObject })
                    if (obj != null) Object.DestroyImmediate(obj);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void RenderUi(int width, int height, string fileName)
        {
            RenderPipelineAsset defaultPipeline = GraphicsSettings.defaultRenderPipeline;
            RenderPipelineAsset qualityPipeline = QualitySettings.renderPipeline;
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject cameraObject = new GameObject("UiCamera", typeof(Camera));
            GameObject ui = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/UI/CraftingUI.prefab"));
            try
            {
                GraphicsSettings.defaultRenderPipeline = null;
                QualitySettings.renderPipeline = null;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ui, scene);
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.055f, 0.07f, 0.075f);
                camera.orthographic = true;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                Canvas canvas = ui.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                ui.GetComponent<CanvasScaler>().enabled = false;
                ui.GetComponent<CanvasGroup>().alpha = 1f;

                SetText(ui, "RecipeName", "HỘP CỨU THƯƠNG");
                SetText(ui, "Description", "Bộ sơ cứu hoàn chỉnh, hồi phục tổn thương và xử lý chảy máu.");
                SetText(ui, "Duration", "5 GIÂY");
                SetText(ui, "Ingredients", "<color=#75E7A5>2/2</color>  Băng Gạc\n<color=#75E7A5>1/1</color>  Dung Dịch Sát Khuẩn\n<color=#FF7770>0/1</color>  Hộp Y Tế Rỗng");
                SetText(ui, "Status", "CẦN THÊM HỘP Y TẾ RỖNG");
                Find<Button>(ui, "Craft").interactable = false;
                Image icon = Find<Image>(ui, "RecipeIcon");
                CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(
                    "Assets/Prefab/Crafting/Recipes/Recipe_Medkit.asset");
                icon.sprite = recipe.icon;
                icon.enabled = recipe.icon != null;
                Capture(camera, width, height, Output + "/" + fileName, canvas, (float)width / 1920f);
            }
            finally
            {
                Object.DestroyImmediate(ui);
                Object.DestroyImmediate(cameraObject);
                EditorSceneManager.ClosePreviewScene(scene);
                QualitySettings.renderPipeline = qualityPipeline;
                GraphicsSettings.defaultRenderPipeline = defaultPipeline;
            }
        }

        private static void SetText(GameObject root, string name, string value)
            => Find<TMP_Text>(root, name).text = value;

        private static T Find<T>(GameObject root, string name) where T : Component
        {
            foreach (T component in root.GetComponentsInChildren<T>(true))
                if (component.name == name) return component;
            return null;
        }

        private static void Capture(
            Camera camera,
            int width,
            int height,
            string path,
            Canvas canvas = null,
            float scale = 1f)
        {
            RenderTexture target = new RenderTexture(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            Texture2D output = null;
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                if (canvas != null) canvas.scaleFactor = scale;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                output = new Texture2D(width, height, TextureFormat.RGBA32, false);
                output.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                output.Apply();
                File.WriteAllBytes(path, output.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                if (output != null) Object.DestroyImmediate(output);
                Object.DestroyImmediate(target);
            }
        }
    }
}
