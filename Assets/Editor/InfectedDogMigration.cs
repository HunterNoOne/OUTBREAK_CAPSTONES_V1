#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fusion;
using OUTBREAK.Game;
using Outbreak.Infected;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class InfectedDogMigration
{
    private const string NetworkPrefabPath = "Assets/Prefab/Character/InfectedVersion2.prefab";
    private const string NetworkPrefabGuid = "eb55b1cba93273c4eb27be4a2609f558";
    private const string DogModelPath = "Assets/Prefab/Character/Infe/exported-model.glb";
    private const string DogModelGuid = "804b67f02176bab41845d46e782f84dd";

    static InfectedDogMigration()
    {
        EditorApplication.delayCall += MigrateOnce;
    }

    private static void MigrateOnce()
    {
        const string key = "Outbreak.InfectedDog.RemoveLegacyModelV1";
        if (SessionState.GetBool(key, false) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying)
        {
            if (!SessionState.GetBool(key, false) && !EditorApplication.isPlaying) EditorApplication.delayCall += MigrateOnce;
            return;
        }

        if (!File.ReadAllText(NetworkPrefabPath).Contains(DogModelGuid))
        {
            SessionState.SetBool(key, true);
            return;
        }

        try
        {
            Audit();
            Migrate();
            SessionState.SetBool(key, true);
        }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    [MenuItem("Tools/Outbreak/Audit Infected Dog Hierarchy")]
    public static void Audit()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(NetworkPrefabPath);
        if (root == null) return;
        try
        {
            Debug.Log("[DOG AUDIT] root=" + root.name + " components=" + Components(root));
            foreach (Transform child in root.transform)
                Debug.Log("[DOG AUDIT] child=" + child.name + " active=" + child.gameObject.activeSelf
                    + " source=" + PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject)
                    + " components=" + Components(child.gameObject));
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [MenuItem("Tools/Outbreak/Remove legacy dog model from Infected V2")]
    public static void Migrate()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(NetworkPrefabPath);
        if (root == null) throw new InvalidOperationException("Cannot load the Infected V2 prefab.");
        bool saved = false;
        try
        {
            Transform zombie = root.transform.Find("InfectedV2Visual");
            if (zombie == null || zombie.GetComponentInChildren<Animator>(true) == null)
                throw new InvalidOperationException("New zombie visual or animator is missing; legacy model was not removed.");

            HashSet<Transform> dogNodes = new HashSet<Transform>();
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child == root.transform || child.IsChildOf(zombie)) continue;
                if (SourcePath(child.gameObject) == DogModelPath) dogNodes.Add(child);
            }
            bool rootIsDog = SourcePath(root) == DogModelPath;
            if (!rootIsDog && dogNodes.Count == 0)
            {
                Debug.Log("[DOG MIGRATION] Infected V2 already has no legacy dog model.");
                return;
            }

            // Preserve user-authored children attached to a legacy bone before removing it.
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (child == root.transform || dogNodes.Contains(child)) continue;
                if (child.parent != null && dogNodes.Contains(child.parent))
                    child.SetParent(root.transform, true);
            }

            if (PrefabUtility.IsPartOfPrefabInstance(root))
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            if (PrefabUtility.IsPartOfPrefabInstance(root) || SourcePath(root) == DogModelPath)
                throw new InvalidOperationException("Unity did not unpack the dog-based prefab root; original prefab was left unchanged.");

            foreach (Transform child in dogNodes.Where(child => child != null &&
                (child.parent == root.transform || !dogNodes.Contains(child.parent))).ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);

            foreach (Renderer renderer in root.GetComponents<Renderer>()) UnityEngine.Object.DestroyImmediate(renderer);
            foreach (MeshFilter filter in root.GetComponents<MeshFilter>()) UnityEngine.Object.DestroyImmediate(filter);
            foreach (Animator animator in root.GetComponents<Animator>()) UnityEngine.Object.DestroyImmediate(animator);
            foreach (Animation animation in root.GetComponents<Animation>()) UnityEngine.Object.DestroyImmediate(animation);

            ValidateZombieOnly(root, zombie);
            Directory.CreateDirectory("tmp");
            string backup = "tmp/InfectedVersion2.before-dog-migration.prefab";
            if (!File.Exists(backup)) File.Copy(NetworkPrefabPath, backup);
            PrefabUtility.SaveAsPrefabAsset(root, NetworkPrefabPath);
            AssetDatabase.SaveAssets();
            saved = true;
            Debug.Log($"[DOG MIGRATION] Saved zombie-only Infected V2 prefab. Removed {dogNodes.Count} legacy dog transforms. Backup: {backup}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        if (saved && File.ReadAllText(NetworkPrefabPath).Contains(DogModelGuid))
            throw new InvalidOperationException("Legacy dog GUID is still present in the saved Infected V2 prefab; inspect backup before deleting model assets.");
        if (saved && AssetDatabase.AssetPathToGUID(NetworkPrefabPath) != NetworkPrefabGuid)
            throw new InvalidOperationException("Infected V2 prefab GUID changed; lobby NetworkPrefabRef values must be checked.");
    }

    private static string SourcePath(GameObject gameObject)
    {
        UnityEngine.Object source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(gameObject);
        return source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
    }

    private static void ValidateZombieOnly(GameObject root, Transform zombie)
    {
        if (root.GetComponent<NetworkObject>() == null || root.GetComponent<PlayerState>() == null ||
            root.GetComponent<InfectedController>() == null || root.GetComponent<InfectedCombat>() == null ||
            root.GetComponent<InfectedAnimatorResolver>() == null)
            throw new InvalidOperationException("A required gameplay/network component is missing after dog removal.");
        if (zombie == null || zombie.GetComponentInChildren<Animator>(true) == null ||
            zombie.GetComponentsInChildren<Renderer>(true).Length == 0)
            throw new InvalidOperationException("Zombie model or animator is missing after dog removal.");
        Animator zombieAnimator = zombie.GetComponentInChildren<Animator>(true);
        if (root.GetComponent<InfectedAnimatorResolver>().Animator != zombieAnimator)
            throw new InvalidOperationException("Gameplay animator resolver is not bound to the zombie visual.");
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            if (!renderer.transform.IsChildOf(zombie))
                throw new InvalidOperationException("A non-zombie renderer remains: " + renderer.name);
    }

    private static string Components(GameObject gameObject) =>
        string.Join(",", gameObject.GetComponents<Component>().Where(component => component != null).Select(component => component.GetType().Name));
}
#endif
