#if UNITY_EDITOR
using System;
using System.Reflection;
using Outbreak.UI;
using UnityEditor;
using UnityEngine;

namespace Outbreak.Game.Editor
{
    /// <summary>
    /// Inspector cho VictoryPlaylist: mỗi bài có nút nghe thử ngay từ điểm bắt đầu (không cần Play Mode),
    /// nút lùi/tiến 1s để dò khúc hay, và thời lượng còn lại của bài.
    /// </summary>
    [CustomEditor(typeof(VictoryPlaylist))]
    public class VictoryPlaylistEditor : UnityEditor.Editor
    {
        private static MethodInfo _playPreview;
        private static MethodInfo _stopAllPreviews;
        private static double _previewStartedAt;
        private static float _previewFrom;
        private static AudioClip _previewClip;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty tracks = serializedObject.FindProperty("tracks");

            EditorGUILayout.HelpBox(
                "Mỗi trận chọn ngẫu nhiên 1 bài. Bấm ▶ để nghe từ 'Start At'; dùng −1s / +1s để dò tới khúc hay. " +
                "Âm lượng thật = Volume của bài × Infected Victory Volume trên WinScreenUI.",
                MessageType.Info);

            int removeIndex = -1;
            for (int i = 0; i < tracks.arraySize; i++)
            {
                SerializedProperty track = tracks.GetArrayElementAtIndex(i);
                SerializedProperty clipProp = track.FindPropertyRelative("clip");
                SerializedProperty startProp = track.FindPropertyRelative("startAtSeconds");
                SerializedProperty volumeProp = track.FindPropertyRelative("volume");
                var clip = clipProp.objectReferenceValue as AudioClip;

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"Bài {i + 1}", EditorStyles.boldLabel, GUILayout.Width(50));
                        EditorGUILayout.PropertyField(clipProp, GUIContent.none);
                        if (GUILayout.Button("✕", GUILayout.Width(24)))
                            removeIndex = i;
                    }

                    float length = clip != null ? clip.length : 0f;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField("Start At (giây)", GUILayout.Width(100));
                        startProp.floatValue = length > 0f
                            ? EditorGUILayout.Slider(startProp.floatValue, 0f, Mathf.Max(0f, length - 0.1f))
                            : Mathf.Max(0f, EditorGUILayout.FloatField(startProp.floatValue));
                        if (GUILayout.Button("−1s", GUILayout.Width(36))) startProp.floatValue = Mathf.Max(0f, startProp.floatValue - 1f);
                        if (GUILayout.Button("+1s", GUILayout.Width(36))) startProp.floatValue = Mathf.Min(Mathf.Max(0f, length - 0.1f), startProp.floatValue + 1f);
                    }

                    EditorGUILayout.PropertyField(volumeProp, new GUIContent("Volume"));

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(clip != null
                            ? $"{Format(startProp.floatValue)} / {Format(length)}  (còn {Format(length - startProp.floatValue)})"
                            : "Chưa gán AudioClip", EditorStyles.miniLabel);

                        using (new EditorGUI.DisabledScope(clip == null))
                        {
                            if (GUILayout.Button("▶ Nghe thử", GUILayout.Width(90)))
                                Play(clip, startProp.floatValue);
                        }
                        if (GUILayout.Button("■ Dừng", GUILayout.Width(70)))
                            Stop();
                    }
                }
            }

            if (removeIndex >= 0)
                tracks.DeleteArrayElementAtIndex(removeIndex);

            if (GUILayout.Button("+ Thêm bài"))
            {
                tracks.arraySize++;
                SerializedProperty added = tracks.GetArrayElementAtIndex(tracks.arraySize - 1);
                added.FindPropertyRelative("clip").objectReferenceValue = null;
                added.FindPropertyRelative("startAtSeconds").floatValue = 0f;
                added.FindPropertyRelative("volume").floatValue = 1f;
            }

            if (_previewClip != null)
            {
                float playhead = _previewFrom + (float)(EditorApplication.timeSinceStartup - _previewStartedAt);
                EditorGUILayout.LabelField($"Đang phát '{_previewClip.name}': {Format(Mathf.Min(playhead, _previewClip.length))}",
                    EditorStyles.boldLabel);
                Repaint();
                if (playhead >= _previewClip.length) _previewClip = null;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void OnDisable() => Stop();

        private static string Format(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            return $"{(int)(seconds / 60)}:{seconds % 60f:00.0}";
        }

        private static void Play(AudioClip clip, float fromSeconds)
        {
            Stop();
            if (!ResolvePreviewMethods()) return;

            int startSample = Mathf.Clamp((int)(fromSeconds * clip.frequency), 0, Mathf.Max(0, clip.samples - 1));
            _playPreview.Invoke(null, new object[] { clip, startSample, false });
            _previewClip = clip;
            _previewFrom = fromSeconds;
            _previewStartedAt = EditorApplication.timeSinceStartup;
        }

        private static void Stop()
        {
            _previewClip = null;
            if (ResolvePreviewMethods()) _stopAllPreviews.Invoke(null, null);
        }

        // UnityEditor.AudioUtil là API nội bộ (chính là thứ nút ▶ trong Inspector của AudioClip dùng).
        private static bool ResolvePreviewMethods()
        {
            if (_playPreview != null && _stopAllPreviews != null) return true;

            Type audioUtil = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            if (audioUtil != null)
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                _playPreview = audioUtil.GetMethod("PlayPreviewClip", flags, null,
                    new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
                _stopAllPreviews = audioUtil.GetMethod("StopAllPreviewClips", flags);
            }

            if (_playPreview == null || _stopAllPreviews == null)
            {
                Debug.LogWarning("[VictoryPlaylist] Bản Unity này không hỗ trợ nghe thử từ Inspector. " +
                                 "Hãy dò thời điểm bằng trình nghe nhạc ngoài rồi nhập vào Start At.");
                return false;
            }
            return true;
        }
    }
}
#endif
