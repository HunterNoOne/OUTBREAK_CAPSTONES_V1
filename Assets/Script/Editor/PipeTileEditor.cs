using UnityEngine;
using UnityEditor;
using Outbreak.Interaction.GeneratorPuzzle;

namespace Outbreak.Interaction.GeneratorPuzzle.Editor
{
    [CustomEditor(typeof(PipeTile))]
    [CanEditMultipleObjects]
    public class PipeTileEditor : UnityEditor.Editor
    {
        private SerializedProperty exitUp;
        private SerializedProperty exitRight;
        private SerializedProperty exitDown;
        private SerializedProperty exitLeft;
        private SerializedProperty pipeImage;
        private SerializedProperty defaultColor;
        private SerializedProperty poweredColor;

        private void OnEnable()
        {
            exitUp = serializedObject.FindProperty("exitUp");
            exitRight = serializedObject.FindProperty("exitRight");
            exitDown = serializedObject.FindProperty("exitDown");
            exitLeft = serializedObject.FindProperty("exitLeft");
            pipeImage = serializedObject.FindProperty("pipeImage");
            defaultColor = serializedObject.FindProperty("defaultColor");
            poweredColor = serializedObject.FindProperty("poweredColor");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Pipe Type Quick Setup", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Straight ( | )"))
            {
                SetExits(true, false, true, false);
            }
            if (GUILayout.Button("Straight ( - )"))
            {
                SetExits(false, true, false, true);
            }
            if (GUILayout.Button("Corner ( L )"))
            {
                SetExits(true, true, false, false);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("T-Shape ( T )"))
            {
                SetExits(false, true, true, true);
            }
            if (GUILayout.Button("Cross ( + )"))
            {
                SetExits(true, true, true, true);
            }
            if (GUILayout.Button("Empty"))
            {
                SetExits(false, false, false, false);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Manual Exits Configuration", EditorStyles.boldLabel);

            // Giao diện trực quan hình chữ thập cho các cửa ra
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(50);
            EditorGUILayout.PropertyField(exitUp, GUIContent.none, GUILayout.Width(20));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(25);
            EditorGUILayout.PropertyField(exitLeft, GUIContent.none, GUILayout.Width(20));
            GUILayout.Space(5);
            EditorGUILayout.PropertyField(exitRight, GUIContent.none, GUILayout.Width(20));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(50);
            EditorGUILayout.PropertyField(exitDown, GUIContent.none, GUILayout.Width(20));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Visual Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(pipeImage);
            EditorGUILayout.PropertyField(defaultColor);
            EditorGUILayout.PropertyField(poweredColor);

            if (serializedObject.ApplyModifiedProperties())
            {
                foreach (var t in targets)
                {
                    if (t is PipeTile tile)
                    {
                        tile.ResetTransformRotation();
                        tile.UpdateVisual();
                        EditorUtility.SetDirty(tile);
                    }
                }
            }
        }

        private void SetExits(bool up, bool right, bool down, bool left)
        {
            exitUp.boolValue = up;
            exitRight.boolValue = right;
            exitDown.boolValue = down;
            exitLeft.boolValue = left;

            foreach (var t in targets)
            {
                if (t is PipeTile tile)
                {
                    tile.ResetTransformRotation();
                    tile.SetExits(up, right, down, left);
                    EditorUtility.SetDirty(tile);
                }
            }
        }
    }
}
