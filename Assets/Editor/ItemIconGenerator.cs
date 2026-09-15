using System.IO;
using UnityEditor;
using UnityEngine;
using Outbreak.Inventory;

namespace OUTBREAK.Editor
{
    [InitializeOnLoad]
    public static class ItemIconGenerator
    {
        private const string SESSION_KEY = "OUTBREAK_ITEM_ICONS_GENERATED_V1";

        static ItemIconGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (!SessionState.GetBool(SESSION_KEY, false))
                {
                    SessionState.SetBool(SESSION_KEY, true);
                    GenerateAllIcons();
                }
            };
        }

        [MenuItem("OUTBREAK/Items/Generate Item Inventory Icons", false, 11)]
        public static void GenerateAllIcons()
        {
            Debug.Log("<color=#00FF88>[ItemIconGenerator] Đang tạo ảnh đại diện (Icons) cho Medkit, Vaccine, Adrenaline...</color>");

            string folder = "Assets/Prefab/Invertory";
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            string medkitPath = Path.Combine(folder, "Medkit_Icon.png").Replace('\\', '/');
            string vaccinePath = Path.Combine(folder, "Vaccine_Icon.png").Replace('\\', '/');
            string adrenalinePath = Path.Combine(folder, "Adrenaline_Icon.png").Replace('\\', '/');

            // 1. Tạo và lưu file ảnh PNG
            SaveTextureToPNG(CreateMedkitIcon(), medkitPath);
            SaveTextureToPNG(CreateVaccineIcon(), vaccinePath);
            SaveTextureToPNG(CreateAdrenalineIcon(), adrenalinePath);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Cấu hình TextureImporter thành Sprite (2D and UI)
            ConfigureAsSprite(medkitPath);
            ConfigureAsSprite(vaccinePath);
            ConfigureAsSprite(adrenalinePath);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3. Gán Sprite vào các ItemData ScriptableObjects
            AssignIconToItemData("Assets/Prefab/Invertory/Items/Item_Medkit.asset", medkitPath);
            AssignIconToItemData("Assets/Prefab/Invertory/Items/Item_Vaccine.asset", vaccinePath);
            AssignIconToItemData("Assets/Prefab/Invertory/Items/Item_Adrenaline.asset", adrenalinePath);

            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF88>[ItemIconGenerator] Đã tạo và gán icon hoàn tất cho Medkit, Vaccine, Adrenaline!</color>");
        }

        private static void ConfigureAsSprite(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static void AssignIconToItemData(string itemDataPath, string spritePath)
        {
            ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(itemDataPath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (data != null && sprite != null)
            {
                data.icon = sprite;
                EditorUtility.SetDirty(data);
                Debug.Log($"[ItemIconGenerator] Đã gán icon '{sprite.name}' vào '{data.name}'");
            }
        }

        private static void SaveTextureToPNG(Texture2D tex, string path)
        {
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);
        }

        // ────────────────────────────── 1. MEDKIT ICON ─────────────────────────
        private static Texture2D CreateMedkitIcon()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color redMain = new Color(0.85f, 0.16f, 0.16f, 1f);
            Color redDark = new Color(0.55f, 0.08f, 0.08f, 1f);
            Color white = new Color(0.98f, 0.98f, 0.98f, 1f);
            Color handleCol = new Color(0.2f, 0.22f, 0.25f, 1f);
            Color silver = new Color(0.85f, 0.88f, 0.92f, 1f);

            Fill(tex, clear);

            // Quai xách (Handle)
            DrawBox(tex, 85, 185, 171, 225, handleCol);
            DrawBox(tex, 105, 185, 151, 208, clear);

            // Thân vali (Case) bo viền
            DrawRoundedBox(tex, 28, 32, 228, 192, 20, redDark);
            DrawRoundedBox(tex, 34, 38, 222, 186, 16, redMain);

            // Chữ thập y tế trắng (Medical Cross)
            // Ngang
            DrawBox(tex, 70, 93, 186, 131, white);
            // Dọc
            DrawBox(tex, 109, 54, 147, 170, white);

            // Chốt khóa kim loại (Latches)
            DrawBox(tex, 60, 100, 72, 124, silver);
            DrawBox(tex, 184, 100, 196, 124, silver);

            // Nẹp góc kim loại (Corners)
            DrawBox(tex, 32, 36, 48, 52, handleCol);
            DrawBox(tex, 208, 36, 224, 52, handleCol);
            DrawBox(tex, 32, 172, 48, 188, handleCol);
            DrawBox(tex, 208, 172, 224, 188, handleCol);

            tex.Apply();
            return tex;
        }

        // ────────────────────────────── 2. VACCINE ICON ────────────────────────
        private static Texture2D CreateVaccineIcon()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color glassBorder = new Color(0.6f, 0.85f, 0.95f, 0.9f);
            Color tealFluid = new Color(0.08f, 0.88f, 0.78f, 0.95f);
            Color tealGlow = new Color(0.35f, 1.0f, 0.9f, 0.95f);
            Color whitePlunger = new Color(0.95f, 0.96f, 0.98f, 1f);
            Color silver = new Color(0.85f, 0.88f, 0.92f, 1f);

            Fill(tex, clear);

            // Kim tiêm thép (Needle)
            DrawBox(tex, 125, 12, 131, 56, silver);
            // Chuôi kim (Needle Hub)
            DrawBox(tex, 116, 56, 140, 72, silver);

            // Ống thủy tinh (Glass Barrel)
            DrawBox(tex, 96, 72, 160, 188, glassBorder);
            DrawBox(tex, 102, 74, 154, 186, new Color(0.1f, 0.2f, 0.3f, 0.25f));

            // Dung dịch thuốc Vaccine bên trong (Teal Fluid)
            DrawBox(tex, 104, 76, 152, 158, tealFluid);
            // Vệt sáng phát quang
            DrawBox(tex, 112, 82, 124, 152, tealGlow);

            // Vạch chia dung tích (Graduation marks)
            for (int y = 92; y <= 150; y += 14)
            {
                DrawBox(tex, 136, y, 148, y + 2, whitePlunger);
            }

            // Vành tì tay (Finger Flange)
            DrawBox(tex, 74, 184, 182, 196, whitePlunger);

            // Piston đẩy (Plunger Rod)
            DrawBox(tex, 122, 196, 134, 230, whitePlunger);
            // Đĩa ấn ngón cái (Thumb Press)
            DrawBox(tex, 98, 230, 158, 242, whitePlunger);

            tex.Apply();
            return tex;
        }

        // ────────────────────────────── 3. ADRENALINE ICON ─────────────────────
        private static Texture2D CreateAdrenalineIcon()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color penBody = new Color(0.96f, 0.96f, 0.98f, 1f);
            Color darkGrip = new Color(0.18f, 0.20f, 0.23f, 1f);
            Color orangeCap = new Color(1.0f, 0.48f, 0.05f, 1f);
            Color redCone = new Color(0.88f, 0.15f, 0.15f, 1f);
            Color yellowPulse = new Color(1.0f, 0.88f, 0.12f, 1f);

            Fill(tex, clear);

            // Đầu kim áp lực (Injector Tip)
            DrawBox(tex, 122, 14, 134, 26, darkGrip);
            DrawBox(tex, 108, 26, 148, 54, redCone);

            // Thân bút tiêm chính (Pen Body)
            DrawBox(tex, 96, 54, 160, 204, penBody);

            // Đai cao su chống trượt (Rubber Grip)
            DrawBox(tex, 93, 112, 163, 150, darkGrip);
            // Khía rãnh trên đai
            for (int y = 118; y <= 144; y += 8)
            {
                DrawBox(tex, 96, y, 160, y + 2, new Color(0.3f, 0.32f, 0.36f, 1f));
            }

            // Vạch cảnh báo đỏ
            DrawBox(tex, 96, 172, 160, 180, redCone);

            // Nắp an toàn màu cam (Safety Cap)
            DrawBox(tex, 92, 204, 164, 234, orangeCap);
            DrawBox(tex, 110, 234, 146, 244, orangeCap);

            // Ký hiệu tia chớp năng lượng / nhịp tim hồi sinh (Pulse wave)
            DrawHeartbeatLine(tex, 102, 84, 154, 84, yellowPulse);

            tex.Apply();
            return tex;
        }

        // ────────────────────────────── DRAWING HELPERS ─────────────────────────
        private static void Fill(Texture2D tex, Color col)
        {
            Color[] cols = new Color[tex.width * tex.height];
            for (int i = 0; i < cols.Length; i++) cols[i] = col;
            tex.SetPixels(cols);
        }

        private static void DrawBox(Texture2D tex, int xMin, int yMin, int xMax, int yMax, Color col)
        {
            xMin = Mathf.Clamp(xMin, 0, tex.width - 1);
            xMax = Mathf.Clamp(xMax, 0, tex.width - 1);
            yMin = Mathf.Clamp(yMin, 0, tex.height - 1);
            yMax = Mathf.Clamp(yMax, 0, tex.height - 1);

            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawRoundedBox(Texture2D tex, int xMin, int yMin, int xMax, int yMax, int radius, Color col)
        {
            int rSqr = radius * radius;
            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    int dx = 0;
                    int dy = 0;

                    if (x < xMin + radius) dx = (xMin + radius) - x;
                    else if (x > xMax - radius) dx = x - (xMax - radius);

                    if (y < yMin + radius) dy = (yMin + radius) - y;
                    else if (y > yMax - radius) dy = y - (yMax - radius);

                    if (dx > 0 && dy > 0)
                    {
                        if (dx * dx + dy * dy <= rSqr)
                            tex.SetPixel(x, y, col);
                    }
                    else
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        private static void DrawHeartbeatLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
        {
            // Vẽ biểu tượng sóng nhịp tim nổi bật
            DrawBox(tex, 102, 82, 114, 86, col);
            DrawBox(tex, 114, 82, 120, 98, col);
            DrawBox(tex, 120, 68, 128, 98, col);
            DrawBox(tex, 128, 68, 134, 92, col);
            DrawBox(tex, 134, 82, 154, 86, col);
        }
    }
}
