#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Outbreak.Editor.Utilities
{
    /// <summary>
    /// Simple visual EditorWindow to crop, align, pad, remove solid background, and export clean Sprite icons.
    /// Open via OUTBREAK -> Tools -> Icon Converter & Aligner.
    /// </summary>
    public sealed class IconConverterWindow : EditorWindow
    {
        private Texture2D _sourceTexture;
        private int _outputSize = 256;
        private float _scale = 1f;
        private Vector2 _offset;
        private bool _removeBackground;
        private Color _bgColor = Color.white;
        private float _bgTolerance = 0.12f;
        private string _outputFolder = "Assets/Icons";
        private string _outputName = "NewIcon";

        private Texture2D _preview;

        [MenuItem("OUTBREAK/Tools/Icon Converter & Aligner")]
        public static void Open()
        {
            var win = GetWindow<IconConverterWindow>("Icon Aligner");
            win.minSize = new Vector2(360, 560);
        }

        private void OnGUI()
        {
            GUILayout.Label("Icon Converter & Aligner", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            EditorGUI.BeginChangeCheck();
            _sourceTexture = (Texture2D)EditorGUILayout.ObjectField("Source Image", _sourceTexture, typeof(Texture2D), false);
            _outputSize = EditorGUILayout.IntPopup("Output Size", _outputSize, new[] { "128", "256", "512" }, new[] { 128, 256, 512 });
            _scale = EditorGUILayout.Slider("Zoom / Scale", _scale, 0.2f, 3.0f);
            _offset = EditorGUILayout.Vector2Field("Offset (X, Y)", _offset);

            EditorGUILayout.Space(6);
            _removeBackground = EditorGUILayout.Toggle("Remove Background", _removeBackground);
            if (_removeBackground)
            {
                _bgColor = EditorGUILayout.ColorField("BG Color", _bgColor);
                _bgTolerance = EditorGUILayout.Slider("Tolerance", _bgTolerance, 0.01f, 0.6f);
            }

            EditorGUILayout.Space(6);
            _outputFolder = EditorGUILayout.TextField("Output Folder", _outputFolder);
            _outputName = EditorGUILayout.TextField("File Name", _outputName);

            if (GUILayout.Button("Reset Alignment"))
            {
                _scale = 1f;
                _offset = Vector2.zero;
                GUI.changed = true;
            }

            if (EditorGUI.EndChangeCheck() || (_sourceTexture != null && _preview == null))
            {
                RebuildPreview();
            }

            EditorGUILayout.Space(10);
            DrawPreviewBox();

            EditorGUILayout.Space(10);
            GUI.enabled = _preview != null;
            if (GUILayout.Button("Export PNG as Sprite", GUILayout.Height(34)))
            {
                ExportPng();
            }
            GUI.enabled = true;
        }

        private void DrawPreviewBox()
        {
            Rect box = GUILayoutUtility.GetRect(240, 240, GUILayout.ExpandWidth(true));
            float size = Mathf.Min(box.width, 260f);
            Rect square = new Rect(box.x + (box.width - size) * 0.5f, box.y, size, size);

            EditorGUI.DrawRect(square, new Color(0.14f, 0.14f, 0.14f, 1f));
            if (_preview != null)
                GUI.DrawTexture(square, _preview, ScaleMode.ScaleToFit, true);

            // Center crosshair guides
            Color guide = new Color(0.2f, 0.85f, 1f, 0.35f);
            EditorGUI.DrawRect(new Rect(square.x, square.center.y, square.width, 1f), guide);
            EditorGUI.DrawRect(new Rect(square.center.x, square.y, 1f, square.height), guide);
        }

        private void RebuildPreview()
        {
            if (_sourceTexture == null)
            {
                _preview = null;
                return;
            }

            var readable = GetReadableCopy(_sourceTexture);
            if (_preview == null || _preview.width != _outputSize)
                _preview = new Texture2D(_outputSize, _outputSize, TextureFormat.RGBA32, false);

            var clear = new Color32[ _outputSize * _outputSize ];
            _preview.SetPixels32(clear);

            int sw = readable.width;
            int sh = readable.height;
            float baseScale = Mathf.Min((float)_outputSize / sw, (float)_outputSize / sh) * _scale;
            float drawW = sw * baseScale;
            float drawH = sh * baseScale;
            float startX = (_outputSize - drawW) * 0.5f + _offset.x;
            float startY = (_outputSize - drawH) * 0.5f - _offset.y;

            for (int y = 0; y < _outputSize; y++)
            {
                for (int x = 0; x < _outputSize; x++)
                {
                    float u = (x - startX) / drawW;
                    float v = (y - startY) / drawH;
                    if (u < 0f || u > 1f || v < 0f || v > 1f) continue;

                    Color c = readable.GetPixelBilinear(u, v);
                    if (_removeBackground && ColorDistance(c, _bgColor) <= _bgTolerance)
                        c.a = 0f;

                    _preview.SetPixel(x, y, c);
                }
            }
            _preview.Apply();
            DestroyImmediate(readable);
        }

        private void ExportPng()
        {
            if (!Directory.Exists(_outputFolder))
                Directory.CreateDirectory(_outputFolder);

            string safeName = string.IsNullOrWhiteSpace(_outputName) ? _sourceTexture.name + "_Icon" : _outputName.Trim();
            string path = Path.Combine(_outputFolder, safeName + ".png").Replace("\\", "/");
            File.WriteAllBytes(path, _preview.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            EditorUtility.DisplayDialog("Icon Exported", $"Saved Sprite to:\n{path}", "OK");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float ColorDistance(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        private static Texture2D GetReadableCopy(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }
    }
}
#endif
