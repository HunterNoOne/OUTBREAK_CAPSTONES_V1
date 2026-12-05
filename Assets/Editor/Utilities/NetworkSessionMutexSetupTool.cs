using System.Collections.Generic;
using Fusion;
using Outbreak.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Outbreak.Editor.Utilities
{
    public static class NetworkSessionMutexSetupTool
    {
        private static readonly HashSet<string> TargetInteractableTypeNames = new HashSet<string>
        {
            "GeneratorPuzzleInteractable",
            "SecondaryRegulatorCircuitInteractable",
            "EBoxInteraction",
            "DirtAreaInteraction",
            "DrainInteraction",
            "DoorPasswordBoard",
            "ChemicalMixingStation",
            "VaccineSynthesisPod",
            "CraftingStationInteractable",
            "KnowledgeTerminalInteractable"
        };

        private static readonly string[] PrefabSearchFolders =
        {
            "Assets/Prefab",
            "Assets/Prefabs"
        };

        private struct SetupStats
        {
            public int MatchedInteractables;
            public int AddedNetworkObjects;
            public int AddedMutexes;
            public int WiredReferences;
            public int ModifiedScenes;
            public int ModifiedPrefabs;
        }

        [MenuItem("Tools/Outbreak/Setup NetworkSessionMutex On Interactables")]
        public static void Run()
        {
            var stats = new SetupStats();

            ProcessOpenScenes(ref stats);
            ProcessPrefabs(ref stats);

            Debug.Log(
                $"[NetworkSessionMutexSetupTool] Done. Interactables: {stats.MatchedInteractables}, " +
                $"NetworkObjects added: {stats.AddedNetworkObjects}, Mutexes added: {stats.AddedMutexes}, " +
                $"References wired: {stats.WiredReferences}, Scenes modified: {stats.ModifiedScenes}, " +
                $"Prefabs modified: {stats.ModifiedPrefabs}.");
        }

        private static void ProcessOpenScenes(ref SetupStats stats)
        {
            int sceneCount = SceneManager.sceneCount;
            for (int i = 0; i < sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                bool sceneModified = false;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    if (ProcessHierarchy(roots[r], ref stats))
                    {
                        sceneModified = true;
                    }
                }

                if (sceneModified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    stats.ModifiedScenes++;
                }
            }
        }

        private static void ProcessPrefabs(ref SetupStats stats)
        {
            var validFolders = new List<string>(PrefabSearchFolders.Length);
            for (int i = 0; i < PrefabSearchFolders.Length; i++)
            {
                if (AssetDatabase.IsValidFolder(PrefabSearchFolders[i]))
                {
                    validFolders.Add(PrefabSearchFolders[i]);
                }
            }

            if (validFolders.Count == 0)
            {
                return;
            }

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", validFolders.ToArray());
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
                if (prefabRoot == null)
                {
                    continue;
                }

                try
                {
                    if (ProcessHierarchy(prefabRoot, ref stats))
                    {
                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                        stats.ModifiedPrefabs++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }
        }

        private static bool ProcessHierarchy(GameObject root, ref SetupStats stats)
        {
            bool anyModified = false;
            MonoBehaviour[] components = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < components.Length; i++)
            {
                MonoBehaviour component = components[i];
                if (component == null || !TargetInteractableTypeNames.Contains(component.GetType().Name))
                {
                    continue;
                }

                stats.MatchedInteractables++;
                if (SetupInteractable(component, ref stats))
                {
                    anyModified = true;
                }
            }

            return anyModified;
        }

        private static bool SetupInteractable(MonoBehaviour interactable, ref SetupStats stats)
        {
            bool modified = false;
            GameObject go = interactable.gameObject;

            if (go.GetComponentInParent<NetworkObject>(true) == null)
            {
                go.AddComponent<NetworkObject>();
                stats.AddedNetworkObjects++;
                modified = true;
            }

            NetworkSessionMutex mutex = go.GetComponent<NetworkSessionMutex>();
            if (mutex == null)
            {
                mutex = go.AddComponent<NetworkSessionMutex>();
                stats.AddedMutexes++;
                modified = true;
            }

            var serializedObject = new SerializedObject(interactable);
            SerializedProperty mutexProperty = serializedObject.FindProperty("sessionMutex");
            if (mutexProperty != null &&
                mutexProperty.propertyType == SerializedPropertyType.ObjectReference &&
                mutexProperty.objectReferenceValue == null)
            {
                mutexProperty.objectReferenceValue = mutex;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
                stats.WiredReferences++;
                modified = true;
            }

            if (modified)
            {
                EditorUtility.SetDirty(go);
            }

            return modified;
        }
    }
}
