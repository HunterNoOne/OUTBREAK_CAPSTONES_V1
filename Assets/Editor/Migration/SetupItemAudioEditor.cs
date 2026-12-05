using OUTBREAK.Audio;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.EditorTools
{
    public static class SetupItemAudioEditor
    {
        private const string PrefabPath = "Assets/Prefab/Character/Player_V2.prefab";
        private const string InjectClipPath = "Assets/Audio/MapBioV4/Gameplay/sfx_item_inject.wav";
        private const string HealClipPath = "Assets/Audio/MapBioV4/Gameplay/sfx_item_heal.wav";
        private const string PillsClipPath = "Assets/Audio/MapBioV4/Gameplay/sfx_item_pills.wav";
        private const string GenericUseClipPath = "Assets/Audio/MapBioV4/Gameplay/sfx_item_use_generic.wav";

        [MenuItem("Tools/OUTBREAK/Setup Player Item Audio")]
        public static void SetupPlayerItemAudio()
        {
            var injectClip = AssetDatabase.LoadAssetAtPath<AudioClip>(InjectClipPath);
            var healClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HealClipPath);
            var pillsClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PillsClipPath);
            var genericClip = AssetDatabase.LoadAssetAtPath<AudioClip>(GenericUseClipPath);

            if (injectClip == null || healClip == null || pillsClip == null || genericClip == null)
            {
                Debug.LogError("[SetupItemAudio] Missing one or more item audio clips in Assets/Audio/MapBioV4/Gameplay/.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null)
            {
                Debug.LogError($"[SetupItemAudio] Could not load prefab '{PrefabPath}'.");
                return;
            }

            try
            {
                PlayerItemAudio itemAudio = root.GetComponent<PlayerItemAudio>();
                if (itemAudio == null)
                    itemAudio = root.AddComponent<PlayerItemAudio>();

                var so = new SerializedObject(itemAudio);
                SerializedProperty sourceProp = so.FindProperty("itemAudioSource");
                AudioSource source = sourceProp.objectReferenceValue as AudioSource;

                if (source == null)
                {
                    // Use a dedicated AudioSource so footstep pitch variations never affect item SFX.
                    AudioSource footstepSrc = null;
                    PlayerFootstepAudio footstep = root.GetComponent<PlayerFootstepAudio>();
                    if (footstep != null)
                        footstepSrc = new SerializedObject(footstep).FindProperty("footstepSource").objectReferenceValue as AudioSource;

                    foreach (AudioSource candidate in root.GetComponents<AudioSource>())
                    {
                        if (candidate != null && candidate != footstepSrc)
                        {
                            source = candidate;
                            break;
                        }
                    }

                    if (source == null)
                        source = root.AddComponent<AudioSource>();
                }

                source.playOnAwake = false;
                source.loop = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = 18f;
                source.spatialBlend = 1f;

                sourceProp.objectReferenceValue = source;
                so.FindProperty("injectClip").objectReferenceValue = injectClip;
                so.FindProperty("healClip").objectReferenceValue = healClip;
                so.FindProperty("pillsClip").objectReferenceValue = pillsClip;
                so.FindProperty("genericUseClip").objectReferenceValue = genericClip;
                so.FindProperty("volume").floatValue = 0.9f;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[SetupItemAudio] Configured PlayerItemAudio + dedicated AudioSource + 4 item SFX clips on '{PrefabPath}'.");
        }
    }
}
