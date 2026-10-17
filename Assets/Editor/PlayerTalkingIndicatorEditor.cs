using UnityEngine;
using UnityEditor;

namespace Outbreak.EditorTools
{
    [CustomEditor(typeof(PlayerTalkingIndicator))]
    [CanEditMultipleObjects]
    public class PlayerTalkingIndicatorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PlayerTalkingIndicator indicator = (PlayerTalkingIndicator)target;

            // 1. Banner Header
            EditorGUILayout.Space(6);
            GUIStyle headerBoxStyle = new GUIStyle(EditorStyles.helpBox);
            headerBoxStyle.padding = new RectOffset(10, 10, 8, 8);
            headerBoxStyle.normal.background = MakeTexture(2, 2, new Color(0.08f, 0.12f, 0.18f, 0.95f));

            EditorGUILayout.BeginVertical(headerBoxStyle);
            {
                GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 14,
                    alignment = TextAnchor.MiddleCenter
                };
                titleStyle.normal.textColor = new Color(0.09f, 0.88f, 0.60f); // Neon Cyan

                GUILayout.Label("🎙️ OUTBREAK — 3D VOICE HUD SYSTEM", titleStyle);

                GUIStyle subStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                subStyle.normal.textColor = new Color(0.75f, 0.85f, 0.95f);
                GUILayout.Label("Hiển thị biểu tượng Mic & Tên 3D trên đầu nhân vật khi đang nói chuyện", subStyle);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // 2. Status Box
            bool hasValidHUD = indicator.IconRoot != null;
            if (hasValidHUD)
            {
                EditorGUILayout.HelpBox("✔ Đã cài đặt hoàn chỉnh Voice HUD 3D (VoiceTalkingIndicator) trên đầu nhân vật này.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("⚠ Chưa có Voice HUD 3D trên đầu! Nhấn nút '1-Click Tự Động Tạo Voice HUD' bên dưới để hệ thống tự tạo toàn bộ UI trên đầu.", MessageType.Warning);
            }

            EditorGUILayout.Space(6);

            // 3. Action Buttons
            Color oldBgColor = GUI.backgroundColor;

            // Nút 1: 1-Click Setup (Màu Xanh Ngọc)
            GUI.backgroundColor = new Color(0.1f, 0.85f, 0.55f);
            GUIStyle btnBigStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                fixedHeight = 36
            };

            if (GUILayout.Button("🎙 1-CLICK TỰ ĐỘNG TẠO / CẬP NHẬT VOICE HUD", btnBigStyle))
            {
                Undo.RecordObject(indicator, "Setup Voice HUD");
                indicator.EnsureDefaultTalkingIndicator();
                EditorUtility.SetDirty(indicator);
                if (!Application.isPlaying) EditorUtility.SetDirty(indicator.gameObject);
                Debug.Log($"<color=#00FFA3>[Voice HUD] Đã tạo thành công Voice HUD trên đầu cho {indicator.gameObject.name}!</color>");
            }

            EditorGUILayout.Space(3);

            // Nút 2: Rebuild Fresh & Nút 3: Setup All Prefabs
            EditorGUILayout.BeginHorizontal();
            {
                GUI.backgroundColor = new Color(1.0f, 0.6f, 0.3f);
                if (GUILayout.Button("🔄 Tạo Lại Từ Đầu (Rebuild)", GUILayout.Height(28)))
                {
                    if (EditorUtility.DisplayDialog("Xác nhận Rebuild", "Bạn có chắc muốn xoá Voice HUD cũ và tạo lại mới tinh không?", "Tạo lại", "Huỷ"))
                    {
                        Undo.RecordObject(indicator, "Rebuild Voice HUD");
                        indicator.ForceRebuildTalkingIndicator();
                        EditorUtility.SetDirty(indicator);
                        if (!Application.isPlaying) EditorUtility.SetDirty(indicator.gameObject);
                    }
                }

                GUI.backgroundColor = new Color(0.3f, 0.75f, 1.0f);
                if (GUILayout.Button("🚀 Setup Toàn Bộ Player Prefabs", GUILayout.Height(28)))
                {
                    VoiceHUDSetupEditor.SetupAllPlayerPrefabs();
                }
            }
            EditorGUILayout.EndHorizontal();

            GUI.backgroundColor = oldBgColor;
            EditorGUILayout.Space(10);

            // 4. Default Inspector
            EditorGUILayout.LabelField("CÀI ĐẶT THÔNG SỐ (SETTINGS)", EditorStyles.boldLabel);
            DrawDefaultInspector();
        }

        private Texture2D MakeTexture(int width, int height, Color col)
        {
            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix);
            result.Apply();
            return result;
        }
    }
}
