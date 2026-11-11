#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

namespace OUTBREAK.Editor
{
    [InitializeOnLoad]
    public static class IconCaptureTest
    {
        static IconCaptureTest()
        {
            // Run manually via MenuItem: OUTBREAK/Test/Capture Single Icon Test
        }

        [MenuItem("Outbreak/QA & Debug/Capture Single Icon Test")]
        public static void RunTest()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Invertory/ItemModel3D/Item_ScrapBattery_Pickup.prefab");
            if (prefab == null)
            {
                Debug.LogError("Prefab not found!");
                return;
            }

            int res = 512;
            RenderTexture rt = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32);
            rt.Create();

            GameObject stage = new GameObject("TestStage");
            GameObject clone = Object.Instantiate(prefab, stage.transform);
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.Euler(20f, -35f, 0f);

            // Xóa các script không cần thiết
            foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>())
                Object.DestroyImmediate(mb);

            // Căn chỉnh bounds
            Renderer[] renderers = clone.GetComponentsInChildren<Renderer>();
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            
            // Dời về tâm
            Vector3 offset = -b.center;
            clone.transform.position = offset;

            // Tính kích thước camera
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float orthoSize = maxDim * 0.65f;

            // Camera
            GameObject camObj = new GameObject("TestCam");
            camObj.transform.SetParent(stage.transform);
            camObj.transform.position = new Vector3(0f, 0f, -5f);
            camObj.transform.LookAt(Vector3.zero);

            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.targetTexture = rt;

            // Lights
            GameObject light1 = new GameObject("KeyLight");
            light1.transform.SetParent(stage.transform);
            var l1 = light1.AddComponent<Light>();
            l1.type = LightType.Directional;
            l1.intensity = 1.8f;
            l1.color = Color.white;
            light1.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            GameObject light2 = new GameObject("RimLight");
            light2.transform.SetParent(stage.transform);
            var l2 = light2.AddComponent<Light>();
            l2.type = LightType.Directional;
            l2.intensity = 1.2f;
            l2.color = new Color(0.7f, 0.9f, 1f); // Subtle Cyan Rim
            light2.transform.rotation = Quaternion.Euler(-30f, 150f, 0f);

            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            tex.Apply();

            string testPath = "Assets/Prefab/Invertory/Icons/Test_Capture.png";
            File.WriteAllBytes(testPath, tex.EncodeToPNG());

            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(stage);

            AssetDatabase.ImportAsset(testPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("<color=green>[IconCaptureTest] Đã chụp thử thành công ra: " + testPath + "</color>");
        }
    }
}
#endif
