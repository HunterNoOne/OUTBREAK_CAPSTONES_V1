#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Big one-click panel to drop the MG4 vaccine lab props into Map 1.</summary>
public sealed class VaccineLabSetupWindow : EditorWindow
{
    [MenuItem("Outbreak/Power & Acts/Chemical Mixing Station Window", priority = 1)]
    public static void Open()
    {
        VaccineLabSetupWindow window = GetWindow<VaccineLabSetupWindow>(true, "OUTBREAK — Bàn Pha Vaccine", true);
        window.minSize = new Vector2(420f, 260f);
        window.maxSize = new Vector2(520f, 360f);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Space(16f);

        GUIStyle title = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        GUILayout.Label("OUTBREAK", title);
        GUILayout.Label("Thêm bàn pha vaccine vào Map 1", EditorStyles.centeredGreyMiniLabel);

        GUILayout.Space(12f);
        EditorGUILayout.HelpBox(
            "Bấm nút bên dưới để xóa setup NV8 cũ (nếu có) và đặt lại:\n" +
            "• Lab table + chemistry glassware + Lab kit\n" +
            "• 2 clipboard hint (vials / thermal)\n" +
            "• Shelf + cart\n" +
            "• Phiếu công thức 3/3 ở SECRET_LAB\n\n" +
            "Scene: Map_bio_1_V2 — sẽ Save sau khi xong.",
            MessageType.Info);

        GUILayout.FlexibleSpace();

        GUI.backgroundColor = new Color(0.25f, 0.75f, 0.35f);
        GUIStyle bigButton = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            fixedHeight = 56f
        };

        if (GUILayout.Button("THÊM VÀO MAP 1", bigButton))
        {
            GUI.backgroundColor = Color.white;
            ChemicalTaskSceneInstaller.MenuAddVaccineLabToMap();
        }
        else
        {
            GUI.backgroundColor = Color.white;
        }

        GUILayout.Space(16f);
    }
}
#endif
