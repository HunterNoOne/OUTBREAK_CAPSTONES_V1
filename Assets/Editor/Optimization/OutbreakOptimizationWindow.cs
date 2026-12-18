using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Editor.Optimization
{
    public class OutbreakOptimizationWindow : EditorWindow
    {
        private bool _dryRun = true;
        private string _lastStatus = "Ready. Run Audit Report or Dry-Run first.";

        [MenuItem("Tools/OUTBREAK/Project Optimizer")]
        public static void OpenWindow()
        {
            var window = GetWindow<OutbreakOptimizationWindow>("OUTBREAK Optimizer");
            window.minSize = new Vector2(420, 320);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("OUTBREAK Asset & Build Optimizer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Safe mode: never deletes files. Use Dry-Run to preview how many importers will change before applying.",
                MessageType.Info);

            _dryRun = EditorGUILayout.ToggleLeft("Dry-Run (preview only, do not modify assets)", _dryRun);
            EditorGUILayout.Space(8);

            if (GUILayout.Button("1. Run Full Audit Report (Docs/Optimization_Audit_Report.md)", GUILayout.Height(30)))
            {
                string reportPath = ProjectAuditService.GenerateFullAuditReport();
                _lastStatus = $"Audit report saved to: {reportPath}";
                Debug.Log($"[OUTBREAK Optimizer] {_lastStatus}");
            }

            EditorGUILayout.Space(6);

            if (GUILayout.Button(_dryRun ? "2. Preview Texture Optimization" : "2. Apply Texture Optimization", GUILayout.Height(28)))
                RunBatch("t:Texture2D", "Textures", AssetOptimizationRules.ApplyTextureOptimization);

            if (GUILayout.Button(_dryRun ? "3. Preview Audio Optimization" : "3. Apply Audio Optimization", GUILayout.Height(28)))
                RunBatch("t:AudioClip", "Audio Clips", AssetOptimizationRules.ApplyAudioOptimization);

            if (GUILayout.Button(_dryRun ? "4. Preview 3D Model Optimization" : "4. Apply 3D Model Optimization", GUILayout.Height(28)))
                RunBatch("t:Model", "3D Models", AssetOptimizationRules.ApplyModelOptimization);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Scene Quick Fixes", EditorStyles.boldLabel);

            if (GUILayout.Button("5. Remove Missing Scripts (Open Scenes)", GUILayout.Height(26)))
                RemoveMissingScriptsInOpenScenes();

            if (GUILayout.Button("6. Fix Missing AudioListener (Open Scenes)", GUILayout.Height(26)))
                EnsureAudioListenerInOpenScenes();

            EditorGUILayout.Space(10);
            EditorGUILayout.HelpBox(_lastStatus, MessageType.None);
        }

        private void RunBatch(string filter, string label, Func<string, bool, bool> processor)
        {
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets" });
            int affected = 0;

            try
            {
                if (!_dryRun)
                    AssetDatabase.StartAssetEditing();

                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (EditorUtility.DisplayCancelableProgressBar($"Optimizing {label}", path, (float)i / Mathf.Max(1, guids.Length)))
                        break;

                    if (processor(path, _dryRun))
                        affected++;
                }
            }
            finally
            {
                if (!_dryRun)
                {
                    AssetDatabase.StopAssetEditing();
                    AssetDatabase.SaveAssets();
                }
                EditorUtility.ClearProgressBar();
            }

            string verb = _dryRun ? "would be optimized" : "optimized";
            _lastStatus = $"{label}: {affected} / {guids.Length} assets {verb}.";
            Debug.Log($"[OUTBREAK Optimizer] {_lastStatus}");
        }

        private void RemoveMissingScriptsInOpenScenes()
        {
            int removedCount = 0;
            int sceneCount = SceneManager.sceneCount;

            for (int i = 0; i < sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                int sceneRemoved = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var transform in root.GetComponentsInChildren<Transform>(includeInactive: true))
                        sceneRemoved += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
                }

                if (sceneRemoved > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    removedCount += sceneRemoved;
                }
            }

            _lastStatus = removedCount > 0
                ? $"Removed {removedCount} missing script component(s). Press Ctrl+S to save scene."
                : "No missing scripts found in open scenes.";
            Debug.Log($"[OUTBREAK Optimizer] {_lastStatus}");
        }

        private void EnsureAudioListenerInOpenScenes()
        {
            var listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (listeners != null && listeners.Length > 0)
            {
                _lastStatus = $"AudioListener already exists on '{listeners[0].gameObject.name}'.";
                return;
            }

            Camera targetCam = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (targetCam == null)
            {
                _lastStatus = "No Camera found in open scenes to attach AudioListener.";
                return;
            }

            Undo.AddComponent<AudioListener>(targetCam.gameObject);
            EditorSceneManager.MarkSceneDirty(targetCam.gameObject.scene);
            _lastStatus = $"Added AudioListener to '{targetCam.gameObject.name}'. Press Ctrl+S to save scene.";
            Debug.Log($"[OUTBREAK Optimizer] {_lastStatus}");
        }
    }
}
