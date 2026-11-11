using UnityEngine;
using UnityEditor;
using Outbreak.Interaction.GeneratorPuzzle;

namespace Outbreak.Interaction.GeneratorPuzzle.Editor
{
    [CustomEditor(typeof(Stage1_Routing))]
    public class Stage1_RoutingEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            Stage1_Routing routing = (Stage1_Routing)target;

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("🎲 Random Puzzle Generator", EditorStyles.boldLabel);

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.4f, 1f);
            if (GUILayout.Button("Tạo Mạng Lưới Ngẫu Nhiên (Randomize Now)", GUILayout.Height(35)))
            {
                Undo.RecordObjects(routing.allTiles, "Randomize Pipe Puzzle");
                routing.GenerateSolvablePuzzle();
                EditorUtility.SetDirty(routing);
                foreach (var tile in routing.allTiles)
                {
                    if (tile != null) EditorUtility.SetDirty(tile);
                }
            }

            GUI.backgroundColor = new Color(0.3f, 0.7f, 1f, 1f);
            if (GUILayout.Button("Kiểm Tra Nối Điện (Check Network)", GUILayout.Height(25)))
            {
                routing.CheckNetwork();
            }

            GUI.backgroundColor = Color.white;
        }
    }
}
