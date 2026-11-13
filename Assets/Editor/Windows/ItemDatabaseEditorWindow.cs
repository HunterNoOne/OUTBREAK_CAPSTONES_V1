#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
using Outbreak.Inventory;

namespace Outbreak.Editor
{
    /// <summary>
    /// Cửa sổ Editor để tạo, chỉnh sửa và quản lý toàn bộ vật phẩm trong game.
    /// Mở bằng: Menu Unity → Outbreak → Item Database Editor
    /// </summary>
    public class ItemDatabaseEditorWindow : EditorWindow
    {
        // ─── State ───────────────────────────────────────────────────────────
        private ItemDatabase _database;
        private ItemData _selectedItem;
        private Vector2 _leftScroll;
        private Vector2 _rightScroll;
        private string _searchQuery = "";

        // Đường dẫn mặc định khi tạo Asset mới
        private const string DEFAULT_DATABASE_PATH = "Assets/Prefab/Invertory/ItemDatabase.asset";
        private const string DEFAULT_ITEMS_FOLDER   = "Assets/Prefab/Invertory/Items";

        // ─── Styles ──────────────────────────────────────────────────────────
        private static GUIStyle _headerStyle;
        private static GUIStyle _selectedStyle;
        private static GUIStyle _normalStyle;
        private static readonly Color _selectedColor   = new Color(0.2f, 0.5f, 0.9f, 0.85f);
        private static readonly Color _hoverColor      = new Color(0.3f, 0.3f, 0.3f, 0.5f);
        private static readonly Color _panelBg         = new Color(0.15f, 0.15f, 0.15f, 1f);
        private static readonly Color _sideBg          = new Color(0.18f, 0.18f, 0.18f, 1f);

        // ─── Open ─────────────────────────────────────────────────────────────
        [MenuItem("Outbreak/QA & Debug/Item Database Editor", priority = 1)]
        public static void Open()
        {
            var win = GetWindow<ItemDatabaseEditorWindow>("📦 Item Database");
            win.minSize = new Vector2(820, 500);
            win.Show();
        }

        // ─── Init ─────────────────────────────────────────────────────────────
        private void OnEnable()
        {
            TryLoadDatabase();
        }

        private void TryLoadDatabase()
        {
            _database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DEFAULT_DATABASE_PATH);
        }

        // ─── GUI ─────────────────────────────────────────────────────────────
        private void OnGUI()
        {
            InitStyles();
            DrawToolbar();

            if (_database == null)
            {
                DrawNoDatabaseUI();
                return;
            }

            EditorGUILayout.BeginHorizontal();
            DrawLeftPanel();    // Danh sách items
            DrawRightPanel();   // Chi tiết item đang chọn
            EditorGUILayout.EndHorizontal();
        }

        // ─── Toolbar ─────────────────────────────────────────────────────────
        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            // Database picker
            var newDb = (ItemDatabase)EditorGUILayout.ObjectField(
                _database, typeof(ItemDatabase), false,
                GUILayout.Width(220));
            if (newDb != _database)
            {
                _database = newDb;
                _selectedItem = null;
            }

            if (GUILayout.Button("New Database", EditorStyles.toolbarButton, GUILayout.Width(100)))
                CreateDatabase();

            GUILayout.FlexibleSpace();

            // Search bar
            GUILayout.Label("🔍", EditorStyles.toolbarButton, GUILayout.Width(22));
            _searchQuery = EditorGUILayout.TextField(_searchQuery, EditorStyles.toolbarSearchField, GUILayout.Width(180));
            if (GUILayout.Button("✕", EditorStyles.toolbarButton, GUILayout.Width(22)))
                _searchQuery = "";

            EditorGUILayout.EndHorizontal();
        }

        // ─── No Database ────────────────────────────────────────────────────
        private void DrawNoDatabaseUI()
        {
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginVertical();
            GUILayout.FlexibleSpace();

            GUILayout.Label("⚠  Chưa có Item Database", _headerStyle);
            GUILayout.Space(8);
            EditorGUILayout.HelpBox(
                "Hãy kéo một ItemDatabase.asset vào ô phía trên, hoặc bấm nút 'New Database' để tạo mới.\n" +
                "Database mới sẽ được tạo tại: " + DEFAULT_DATABASE_PATH,
                MessageType.Info);
            GUILayout.Space(8);

            if (GUILayout.Button("Tạo Database Mới", GUILayout.Height(36)))
                CreateDatabase();

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
            GUILayout.FlexibleSpace();
        }

        // ─── Left Panel: Item List ──────────────────────────────────────────
        private void DrawLeftPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(230));

            // Header
            DrawColoredBox(_sideBg, () =>
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"  Items ({_database.AllItems.Count})", _headerStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("+", GUILayout.Width(26), GUILayout.Height(22)))
                    CreateNewItem();
                EditorGUILayout.EndHorizontal();
            });

            // List
            _leftScroll = EditorGUILayout.BeginScrollView(_leftScroll);

            for (int i = 0; i < _database.AllItems.Count; i++)
            {
                var item = _database.AllItems[i];
                if (item == null) continue;

                // Filter
                bool matchesSearch = string.IsNullOrEmpty(_searchQuery)
                    || item.itemId.ToLower().Contains(_searchQuery.ToLower())
                    || item.itemName.ToLower().Contains(_searchQuery.ToLower());
                if (!matchesSearch) continue;

                bool isSelected = (item == _selectedItem);
                Rect rowRect = EditorGUILayout.BeginHorizontal(isSelected ? _selectedStyle : _normalStyle);

                // Icon
                if (item.icon != null)
                {
                    var tex = AssetPreview.GetAssetPreview(item.icon);
                    if (tex != null)
                        GUILayout.Label(tex, GUILayout.Width(32), GUILayout.Height(32));
                    else
                        GUILayout.Space(36);
                }
                else
                {
                    GUILayout.Label("📦", GUILayout.Width(32));
                }

                // Name + ID
                EditorGUILayout.BeginVertical();
                GUILayout.Label(string.IsNullOrEmpty(item.itemName) ? "<no name>" : item.itemName,
                    EditorStyles.boldLabel);
                GUILayout.Label(string.IsNullOrEmpty(item.itemId) ? "<no id>" : item.itemId,
                    EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();

                // Click
                if (Event.current.type == EventType.MouseDown && rowRect.Contains(Event.current.mousePosition))
                {
                    _selectedItem = item;
                    GUI.changed = true;
                    Repaint();
                }
            }

            EditorGUILayout.EndScrollView();

            // Nút xóa item đang chọn
            if (_selectedItem != null)
            {
                GUILayout.Space(4);
                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button("🗑  Xóa item đang chọn", GUILayout.Height(28)))
                    DeleteSelectedItem();
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.EndVertical();
        }

        // ─── Right Panel: Item Detail ───────────────────────────────────────
        private void DrawRightPanel()
        {
            EditorGUILayout.BeginVertical();

            if (_selectedItem == null)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label("← Chọn một item để xem chi tiết", EditorStyles.centeredGreyMiniLabel);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndVertical();
                return;
            }

            // Header bar
            DrawColoredBox(_panelBg, () =>
            {
                GUILayout.Label($"  ✏  Chỉnh sửa: {_selectedItem.itemName}", _headerStyle);
            });

            _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll);

            var so = new SerializedObject(_selectedItem);
            so.Update();

            DrawSection("🏷  Thông tin cơ bản", () =>
            {
                DrawProp(so, "itemId",   "Item ID");
                DrawProp(so, "itemName", "Tên item");
                DrawProp(so, "description", "Mô tả");
                DrawProp(so, "itemType", "Loại");
            });

            DrawSection("🖼  Hiển thị", () =>
            {
                DrawProp(so, "icon", "Icon (Sprite)");
                // Preview icon
                if (_selectedItem.icon != null)
                {
                    var tex = AssetPreview.GetAssetPreview(_selectedItem.icon);
                    if (tex != null)
                    {
                        GUILayout.Label(tex, GUILayout.Width(64), GUILayout.Height(64));
                    }
                }
            });

            DrawSection("📦  Stack & Prefab", () =>
            {
                DrawProp(so, "maxStack",   "Stack tối đa");
                DrawProp(so, "dropPrefab", "Prefab 3D (Drop/Throw)");
            });

            DrawSection("🎯  Throw Settings", () =>
            {
                DrawProp(so, "throwForce", "Lực ném (N)");
                DrawProp(so, "throwAngle", "Góc ngẩng (°)");
            });

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(_selectedItem);

            EditorGUILayout.EndScrollView();

            // Nút Ping / Select in Project
            GUILayout.Space(4);
            if (GUILayout.Button("📂  Chọn file trong Project", GUILayout.Height(28)))
                EditorGUIUtility.PingObject(_selectedItem);

            EditorGUILayout.EndVertical();
        }

        // ─── Helpers ────────────────────────────────────────────────────────
        private void DrawSection(string title, System.Action content)
        {
            GUILayout.Space(8);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            DrawColoredBox(new Color(0.22f, 0.22f, 0.22f, 1f), () =>
            {
                GUILayout.Space(4);
                content();
                GUILayout.Space(4);
            });
        }

        private void DrawProp(SerializedObject so, string propName, string label)
        {
            var prop = so.FindProperty(propName);
            if (prop != null)
                EditorGUILayout.PropertyField(prop, new GUIContent(label));
        }

        private void DrawColoredBox(Color bg, System.Action content)
        {
            var old = GUI.backgroundColor;
            GUI.backgroundColor = bg;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = old;
            content();
            EditorGUILayout.EndVertical();
        }

        private void InitStyles()
        {
            if (_headerStyle == null)
            {
                _headerStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 13,
                    fixedHeight = 30,
                    padding = new RectOffset(6, 0, 6, 0),
                };
            }

            if (_selectedStyle == null)
            {
                _selectedStyle = new GUIStyle(EditorStyles.helpBox);
                var tex = MakeTex(1, 1, _selectedColor);
                _selectedStyle.normal.background = tex;
                _selectedStyle.padding = new RectOffset(4, 4, 6, 6);
            }

            if (_normalStyle == null)
            {
                _normalStyle = new GUIStyle(EditorStyles.helpBox)
                {
                    padding = new RectOffset(4, 4, 6, 6),
                };
            }
        }

        private static Texture2D MakeTex(int w, int h, Color col)
        {
            var pix = new Color[w * h];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            var result = new Texture2D(w, h);
            result.SetPixels(pix);
            result.Apply();
            return result;
        }

        // ─── CRUD ────────────────────────────────────────────────────────────
        private void CreateDatabase()
        {
            EnsureFolder(Path.GetDirectoryName(DEFAULT_DATABASE_PATH));
            var db = CreateInstance<ItemDatabase>();
            AssetDatabase.CreateAsset(db, DEFAULT_DATABASE_PATH);
            AssetDatabase.SaveAssets();
            _database = db;
            Debug.Log($"[ItemDatabaseEditor] Đã tạo database mới tại: {DEFAULT_DATABASE_PATH}");
        }

        private void CreateNewItem()
        {
            EnsureFolder(DEFAULT_ITEMS_FOLDER);

            var item = CreateInstance<ItemData>();
            item.itemId   = "new_item_" + System.DateTime.Now.Ticks;
            item.itemName = "New Item";
            item.maxStack = 99;

            string path = $"{DEFAULT_ITEMS_FOLDER}/NewItem_{System.DateTime.Now:HHmmss}.asset";
            AssetDatabase.CreateAsset(item, path);

            // Ghi vào database
            var so = new SerializedObject(_database);
            so.Update();
            // Dùng public API AddItem
            _database.AddItem(item);
            EditorUtility.SetDirty(_database);

            AssetDatabase.SaveAssets();

            _selectedItem = item;
            Repaint();

            Debug.Log($"[ItemDatabaseEditor] Đã tạo item mới: {path}");
        }

        private void DeleteSelectedItem()
        {
            if (_selectedItem == null) return;

            bool confirm = EditorUtility.DisplayDialog(
                "Xóa Item",
                $"Bạn có chắc muốn xóa \"{_selectedItem.itemName}\" ({_selectedItem.itemId}) không?\n\n" +
                "File .asset sẽ bị xóa khỏi Project!",
                "Xóa", "Hủy");

            if (!confirm) return;

            string path = AssetDatabase.GetAssetPath(_selectedItem);
            _database.RemoveItem(_selectedItem);
            EditorUtility.SetDirty(_database);

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();

            _selectedItem = null;
            Repaint();
        }

        private static void EnsureFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath)) return;
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                string parent  = Path.GetDirectoryName(folderPath);
                string folderName = Path.GetFileName(folderPath);
                if (!AssetDatabase.IsValidFolder(parent))
                    EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
#endif
