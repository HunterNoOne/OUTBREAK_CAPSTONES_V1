using OUTBREAK.Audio;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.EditorTools
{
    public static class SetupFootstepAudioEditor
    {
        private static readonly string[] ClipPaths =
        {
            "Assets/Audio/MapBioV4/Gameplay/sfx_footstep_boot_1.wav",
            "Assets/Audio/MapBioV4/Gameplay/sfx_footstep_boot_2.wav",
            "Assets/Audio/MapBioV4/Gameplay/sfx_footstep_boot_3.wav"
        };

        private static readonly string[] TargetPrefabs =
        {
            "Assets/Prefab/Character/Player_V2.prefab",
            "Assets/Prefab/Character/InfectedVersion2.prefab"
        };

        [MenuItem("Tools/OUTBREAK/Setup Player Footstep Audio")]
        public static void SetupPlayerFootstepAudio()
        {
            var clips = new AudioClip[ClipPaths.Length];
            for (int i = 0; i < ClipPaths.Length; i++)
            {
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPaths[i]);
                if (clips[i] == null)
                {
                    Debug.LogError($"[SetupFootstepAudio] Missing footstep clip at '{ClipPaths[i]}'.");
                    return;
                }
            }

            int updatedCount = 0;

            foreach (string prefabPath in TargetPrefabs)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                if (root == null)
                {
                    Debug.LogError($"[SetupFootstepAudio] Could not load prefab '{prefabPath}'.");
                    continue;
                }

                try
                {
                    AudioSource source = root.GetComponent<AudioSource>();
                    if (source == null)
                        source = root.AddComponent<AudioSource>();

                    source.playOnAwake = false;
                    source.loop = false;
                    source.rolloffMode = AudioRolloffMode.Linear;
                    source.minDistance = 2f;
                    source.maxDistance = 22f;
                    source.spatialBlend = 1f;

                    PlayerFootstepAudio footstep = root.GetComponent<PlayerFootstepAudio>();
                    if (footstep == null)
                        footstep = root.AddComponent<PlayerFootstepAudio>();

                    var so = new SerializedObject(footstep);
                    so.FindProperty("footstepSource").objectReferenceValue = source;
                    so.FindProperty("walkVolume").floatValue = 0.85f;
                    so.FindProperty("sprintVolume").floatValue = 1.0f;
                    so.FindProperty("crawlVolume").floatValue = 0.45f;

                    SerializedProperty clipsProp = so.FindProperty("footstepClips");
                    clipsProp.arraySize = clips.Length;
                    for (int i = 0; i < clips.Length; i++)
                        clipsProp.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];

                    so.ApplyModifiedPropertiesWithoutUndo();

                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    updatedCount++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[SetupFootstepAudio] Configured PlayerFootstepAudio + AudioSource + {clips.Length} boot footstep clips on {updatedCount}/{TargetPrefabs.Length} prefabs.");
        }
    }
}
