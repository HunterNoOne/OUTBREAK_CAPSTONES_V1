#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Outbreak.Editor.Utilities
{
    /// <summary>
    /// Visual EditorWindow to generate transparent Sprite PNG icons directly from 3D Prefabs.
    /// Open via OUTBREAK -> Tools -> Prefab Icon Generator.
    /// </summary>
    public sealed class PrefabIconGeneratorWindow : EditorWindow
    {
        private GameObject _prefab;
        private int _outputSize = 256;
        private Vector3 _rotation = new Vector3(15f, 135f, 0f);
        private float _distance = 2.5f;
        private Vector2 _offset;
        private Color _bgColor = new Color(0f, 0f, 0f, 0f);
        private string _outputFolder = "Assets/Icons";
        private string _fileName = "";

        private PreviewRenderUtility _previewUtil;
        private GameObject _previewInstance;
        private Texture _lastPreview;

        [MenuItem("OUTBREAK/Tools/Prefab Icon Generator")]
        public static void Open()
        {
            var win = GetWindow<PrefabIconGeneratorWindow>("Prefab Icon Gen");
            win.minSize = new Vector2(360, 560);
        }

        private void OnDisable()
        {
            CleanupPreview();
        }

        private void OnGUI()
        {
            GUILayout.Label("Prefab Icon Generator", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            EditorGUI.BeginChangeCheck();
            var newPrefab = (GameObject)EditorGUILayout.ObjectField("Prefab", _prefab, typeof(GameObject), false);
            if (newPrefab != _prefab)
            {
                _prefab = newPrefab;
                if (_prefab != null)
                {
                    _fileName = _prefab.name;
                    RebuildInstance();
                    AutoFitDistance();
                }
                else
                {
                    CleanupInstance();
                }
            }

            _outputSize = EditorGUILayout.IntPopup("Output Size", _outputSize, new[] { "128", "256", "512" }, new[] { 128, 256, 512 });
            _rotation = EditorGUILayout.Vector3Field("Rotation (X, Y, Z)", _rotation);
            _distance = EditorGUILayout.Slider("Zoom / Distance", _distance, 0.2f, 20f);
            _offset = EditorGUILayout.Vector2Field("Offset (X, Y)", _offset);
            _bgColor = EditorGUILayout.ColorField("Background (A=0 clear)", _bgColor);

            EditorGUILayout.Space(4);
            _outputFolder = EditorGUILayout.TextField("Output Folder", _outputFolder);
            _fileName = EditorGUILayout.TextField("File Name", _fileName);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Auto Fit"))
            {
                AutoFitDistance();
                _offset = Vector2.zero;
                GUI.changed = true;
            }
            if (GUILayout.Button("Reset Rotation"))
            {
                _rotation = new Vector3(15f, 135f, 0f);
                GUI.changed = true;
            }
            if (GUILayout.Button("Use Unity Color"))
            {
                if (_prefab != null)
                {
                    var ap = AssetPreview.GetAssetPreview(_prefab);
                    if (ap != null)
                        _lastPreview = ap;
                }
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.Space(10);
            DrawPreview();

            EditorGUILayout.Space(10);
            GUI.enabled = _previewInstance != null;
            if (GUILayout.Button("Export Transparent PNG as Sprite", GUILayout.Height(34)))
            {
                ExportIcon();
            }
            GUI.enabled = true;
        }

        private void EnsurePreviewUtil()
        {
            if (_previewUtil != null) return;
            _previewUtil = new PreviewRenderUtility();
            _previewUtil.cameraFieldOfView = 30f;
            _previewUtil.camera.nearClipPlane = 0.01f;
            _previewUtil.camera.farClipPlane = 100f;
            _previewUtil.camera.allowHDR = false;
            _previewUtil.lights[0].intensity = 1.0f;
            _previewUtil.lights[0].transform.rotation = Quaternion.Euler(40f, 40f, 0f);
            _previewUtil.lights[1].intensity = 0.5f;
        }

        private void RebuildInstance()
        {
            CleanupInstance();
            if (_prefab == null) return;
            EnsurePreviewUtil();
            _previewInstance = _previewUtil.InstantiatePrefabInScene(_prefab);
            _previewInstance.transform.position = Vector3.zero;
            _previewInstance.transform.rotation = Quaternion.identity;
        }

        private void AutoFitDistance()
        {
            if (_previewInstance == null) return;
            var bounds = CalculateBounds(_previewInstance);
            float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            _distance = Mathf.Max(0.4f, maxExtent * 4.2f);
        }

        private void DrawPreview()
        {
            Rect box = GUILayoutUtility.GetRect(240, 240, GUILayout.ExpandWidth(true));
            float size = Mathf.Min(box.width, 260f);
            Rect square = new Rect(box.x + (box.width - size) * 0.5f, box.y, size, size);

            EditorGUI.DrawRect(square, new Color(0.14f, 0.14f, 0.14f, 1f));

            if (_previewInstance != null)
            {
                RenderToPreview(square);
                if (_lastPreview != null)
                    GUI.DrawTexture(square, _lastPreview, ScaleMode.ScaleToFit, true);
            }

            Color guide = new Color(0.2f, 0.85f, 1f, 0.35f);
            EditorGUI.DrawRect(new Rect(square.x, square.center.y, square.width, 1f), guide);
            EditorGUI.DrawRect(new Rect(square.center.x, square.y, 1f, square.height), guide);
        }

        private void RenderToPreview(Rect rect)
        {
            EnsurePreviewUtil();
            _previewInstance.transform.position = Vector3.zero;
            _previewInstance.transform.rotation = Quaternion.Euler(_rotation);
            var rotatedBounds = CalculateBounds(_previewInstance);
            _previewInstance.transform.position = -rotatedBounds.center;

            _previewUtil.BeginPreview(new Rect(0, 0, _outputSize, _outputSize), GUIStyle.none);
            _previewUtil.camera.clearFlags = CameraClearFlags.SolidColor;
            _previewUtil.camera.backgroundColor = _bgColor;
            _previewUtil.camera.transform.position = new Vector3(_offset.x, _offset.y, -_distance);
            _previewUtil.camera.transform.LookAt(new Vector3(_offset.x, _offset.y, 0f));
            _previewUtil.Render(true);
            _lastPreview = _previewUtil.EndPreview();
        }

        private void ExportIcon()
        {
            if (!Directory.Exists(_outputFolder))
                Directory.CreateDirectory(_outputFolder);

            RenderToPreview(new Rect(0, 0, _outputSize, _outputSize));
            if (_lastPreview == null) return;

            var rt = RenderTexture.GetTemporary(_outputSize, _outputSize, 24, RenderTextureFormat.ARGB32);
            Graphics.Blit(_lastPreview, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(_outputSize, _outputSize, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, _outputSize, _outputSize), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            string safeName = string.IsNullOrWhiteSpace(_fileName) ? _prefab.name : _fileName.Trim();
            string path = Path.Combine(_outputFolder, safeName + ".png").Replace("\\", "/");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            EditorUtility.DisplayDialog("Prefab Icon Exported", $"Saved Sprite to:\n{path}", "OK");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.one);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private void CleanupInstance()
        {
            if (_previewInstance != null)
            {
                DestroyImmediate(_previewInstance);
                _previewInstance = null;
            }
        }

        private void CleanupPreview()
        {
            CleanupInstance();
            if (_previewUtil != null)
            {
                _previewUtil.Cleanup();
                _previewUtil = null;
            }
        }
    }
}
#endif
