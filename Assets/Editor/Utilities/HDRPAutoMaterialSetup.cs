// HDRPAutoMaterialSetup.cs
// Đặt file này vào thư mục "Editor" bất kỳ trong Assets (VD: Assets/Editor/HDRPAutoMaterialSetup.cs)
//
// CÔNG DỤNG:
// Quét 1 thư mục gốc chứa nhiều folder texture (mỗi folder = 1 material,
// chứa các ảnh *_basecolor, *_normal, *_normalogl, *_metallic, *_roughness,
// *_ambientocclusion, *_height ...), sau đó với MỖI folder:
//   1. Tạo 1 Material dùng shader HDRP/Lit
//   2. Gán Base Map = ảnh *_basecolor
//   3. Gán Normal Map = ảnh *_normal (tự set đúng Texture Type = Normal Map)
//   4. Ghép kênh Metallic + AO + Roughness(invert) -> tạo ảnh Mask Map mới
//      (R = Metallic, G = AO, B = 0, A = Smoothness = 1 - Roughness)
//      lưu file PNG mới trong chính folder đó, rồi gán vào Mask Map
//
// CÁCH DÙNG:
// 1. Copy file này vào Assets/Editor/ (tạo folder Editor nếu chưa có)
// 2. Trong Unity, chọn menu: Tools > HDRP Material Pack Setup
// 3. Kéo folder gốc chứa các bộ texture (VD: Assets/Material/JPEG) vào ô Root Folder
// 4. Bấm "Process All Subfolders"
//
// Yêu cầu: Project đang dùng HDRP (Shader "HDRP/Lit" phải tồn tại).

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class HDRPAutoMaterialSetup : EditorWindow
{
    private DefaultAsset rootFolder;
    private bool overwriteExisting = false;

    [MenuItem("Outbreak/Utilities/HDRP Material Pack Setup")]
    public static void ShowWindow()
    {
        GetWindow<HDRPAutoMaterialSetup>("HDRP Material Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label("Tự động tạo Material HDRP + ghép Mask Map", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        rootFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Root Folder (chứa các folder texture)", rootFolder, typeof(DefaultAsset), false);

        overwriteExisting = EditorGUILayout.Toggle("Ghi đè Material đã có?", overwriteExisting);

        EditorGUILayout.Space();

        if (GUILayout.Button("Process All Subfolders"))
        {
            if (rootFolder == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Bạn chưa chọn Root Folder.", "OK");
                return;
            }
            string path = AssetDatabase.GetAssetPath(rootFolder);
            if (!AssetDatabase.IsValidFolder(path))
            {
                EditorUtility.DisplayDialog("Lỗi", "Đối tượng chọn không phải là 1 folder.", "OK");
                return;
            }
            ProcessRootFolder(path);
        }
    }

    private void ProcessRootFolder(string rootPath)
    {
        string[] subfolders = AssetDatabase.GetSubFolders(rootPath);

        if (subfolders.Length == 0)
        {
            // Không có subfolder -> coi bản thân rootPath là 1 bộ texture
            ProcessTextureFolder(rootPath);
        }
        else
        {
            foreach (var folder in subfolders)
            {
                // Đệ quy: nếu folder con còn chứa folder con nữa thì xử lý tiếp
                string[] deeper = AssetDatabase.GetSubFolders(folder);
                if (deeper.Length > 0)
                    ProcessRootFolder(folder);
                else
                    ProcessTextureFolder(folder);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HDRP Material Setup] Hoàn tất.");
    }

    private void ProcessTextureFolder(string folderPath)
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
        if (guids.Length == 0) return;

        var files = new Dictionary<string, string>(); // key: suffix, value: asset path

        foreach (var guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileNameWithoutExtension(assetPath).ToLower();

            if (fileName.EndsWith("_basecolor") || fileName.EndsWith("_albedo") || fileName.EndsWith("_diffuse"))
                files["basecolor"] = assetPath;
            else if (fileName.EndsWith("_normalogl"))
                files["normalogl"] = assetPath;
            else if (fileName.EndsWith("_normal"))
                files["normal"] = assetPath;
            else if (fileName.EndsWith("_metallic"))
                files["metallic"] = assetPath;
            else if (fileName.EndsWith("_roughness"))
                files["roughness"] = assetPath;
            else if (fileName.EndsWith("_ambientocclusion") || fileName.EndsWith("_ao"))
                files["ao"] = assetPath;
            else if (fileName.EndsWith("_height") || fileName.EndsWith("_displacement"))
                files["height"] = assetPath;
        }

        if (!files.ContainsKey("basecolor"))
        {
            Debug.LogWarning($"[HDRP Material Setup] Bỏ qua '{folderPath}': không tìm thấy basecolor.");
            return;
        }

        string materialName = Path.GetFileName(folderPath.TrimEnd('/'));
        string materialPath = $"{folderPath}/{materialName}.mat";

        Material mat;
        if (File.Exists(materialPath) && !overwriteExisting)
        {
            Debug.Log($"[HDRP Material Setup] Material đã tồn tại, bỏ qua: {materialPath}");
            return;
        }

        Shader hdrpLit = Shader.Find("HDRP/Lit");
        if (hdrpLit == null)
        {
            Debug.LogError("Không tìm thấy shader HDRP/Lit. Kiểm tra project có đang dùng HDRP không.");
            return;
        }

        mat = new Material(hdrpLit) { name = materialName };

        // --- Base Map ---
        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(files["basecolor"]);
        mat.SetTexture("_BaseColorMap", baseTex);

        // --- Normal Map ---
        string normalKey = files.ContainsKey("normalogl") ? "normalogl" : (files.ContainsKey("normal") ? "normal" : null);
        if (normalKey != null)
        {
            SetTextureImportAsNormalMap(files[normalKey]);
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(files[normalKey]);
            mat.SetTexture("_NormalMap", normalTex);
            mat.EnableKeyword("_NORMALMAP");
        }

        // --- Mask Map (ghép Metallic + AO + Roughness) ---
        if (files.ContainsKey("metallic") || files.ContainsKey("ao") || files.ContainsKey("roughness"))
        {
            string maskMapPath = BuildMaskMap(folderPath, materialName, files);
            if (!string.IsNullOrEmpty(maskMapPath))
            {
                SetTextureImportAsMaskMap(maskMapPath);
                var maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(maskMapPath);
                mat.SetTexture("_MaskMap", maskTex);
            }
        }

        // --- Height Map (optional, dùng cho Displacement / POM) ---
        if (files.ContainsKey("height"))
        {
            var heightTex = AssetDatabase.LoadAssetAtPath<Texture2D>(files["height"]);
            mat.SetTexture("_HeightMap", heightTex);
        }

        AssetDatabase.CreateAsset(mat, materialPath);
        Debug.Log($"[HDRP Material Setup] Đã tạo: {materialPath}");
    }

    // Ghép Metallic(R) + AO(G) + 0(B) + Smoothness=1-Roughness(A) thành 1 texture Mask Map
    private string BuildMaskMap(string folderPath, string materialName, Dictionary<string, string> files)
    {
        Texture2D metallicTex = files.ContainsKey("metallic") ? LoadReadable(files["metallic"]) : null;
        Texture2D aoTex = files.ContainsKey("ao") ? LoadReadable(files["ao"]) : null;
        Texture2D roughnessTex = files.ContainsKey("roughness") ? LoadReadable(files["roughness"]) : null;

        // Xác định kích thước chuẩn (lấy texture đầu tiên tìm được)
        Texture2D reference = metallicTex ?? aoTex ?? roughnessTex;
        if (reference == null) return null;

        int width = reference.width;
        int height = reference.height;

        Texture2D maskMap = new Texture2D(width, height, TextureFormat.RGBA32, true);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width;
                float v = (float)y / height;

                float m = metallicTex != null ? SampleGray(metallicTex, u, v) : 0f;
                float ao = aoTex != null ? SampleGray(aoTex, u, v) : 1f;
                float rough = roughnessTex != null ? SampleGray(roughnessTex, u, v) : 0.5f;
                float smoothness = 1f - rough;

                maskMap.SetPixel(x, y, new Color(m, ao, 0f, smoothness));
            }
        }
        maskMap.Apply();

        byte[] pngData = maskMap.EncodeToPNG();
        string outputPath = $"{folderPath}/{materialName}_MaskMap.png";
        File.WriteAllBytes(outputPath, pngData);
        AssetDatabase.ImportAsset(outputPath);

        Object.DestroyImmediate(maskMap);
        return outputPath;
    }

    private float SampleGray(Texture2D tex, float u, float v)
    {
        Color c = tex.GetPixelBilinear(u, v);
        // Dùng kênh R làm giá trị grayscale (ảnh metallic/roughness/ao thường là ảnh xám)
        return c.r;
    }

    private Texture2D LoadReadable(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && !importer.isReadable)
        {
            importer.isReadable = true;
            importer.sRGBTexture = false; // data map, không phải màu
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private void SetTextureImportAsNormalMap(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.NormalMap;
        importer.SaveAndReimport();
    }

    private void SetTextureImportAsMaskMap(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = false; // Mask map không phải color data
        importer.SaveAndReimport();
    }
}