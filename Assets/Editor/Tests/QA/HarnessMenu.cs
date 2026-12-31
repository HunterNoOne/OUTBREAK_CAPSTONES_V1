#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using OUTBREAK.QA.Harness;

namespace OUTBREAK.QA.Editor
{
    [InitializeOnLoad]
    public static class HarnessMenu
    {
        private const string AutoRunPlayModeKey = "OUTBREAK_QA_AUTORUN_PLAYMODE";
        private const string BatchQuitAfterPlayModeKey = "OUTBREAK_QA_BATCH_QUIT";

        static HarnessMenu()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("OUTBREAK QA/Run Runtime Test Harness (PlayMode - Full Real Flows)", false, 100)]
        public static void RunHarnessInPlayMode()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.Log("[HarnessMenu] Entering PlayMode to execute full Runtime Test Harness with Photon Fusion Single/Host runners...");
                if (Application.isBatchMode)
                {
                    UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                        UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                        UnityEditor.SceneManagement.NewSceneMode.Single);
                }
                SessionState.SetBool(BatchQuitAfterPlayModeKey, Application.isBatchMode);
                SessionState.SetBool(AutoRunPlayModeKey, true);
                EditorApplication.EnterPlaymode();
                return;
            }

            StartPlayModeHarnessCoroutine(exitPlayModeWhenDone: false);
        }

        [MenuItem("OUTBREAK QA/Run Runtime Test Harness (Quick EditMode)", false, 101)]
        public static void RunHarnessInEditor()
        {
            RunHarnessEditModeInternal(isBatch: false);
        }

        [MenuItem("OUTBREAK QA/Run Runtime Test Harness (Batchmode)", false, 102)]
        public static void RunHarnessFromBatchmode()
        {
            RunHarnessInPlayMode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(BatchQuitAfterPlayModeKey, false))
            {
                int exitCode = SessionState.GetInt("OUTBREAK_QA_BATCH_EXITCODE", 0);
                SessionState.SetBool(BatchQuitAfterPlayModeKey, false);
                EditorApplication.Exit(exitCode);
                return;
            }

            if (state != PlayModeStateChange.EnteredPlayMode) return;
            if (!SessionState.GetBool(AutoRunPlayModeKey, false)) return;

            SessionState.SetBool(AutoRunPlayModeKey, false);
            StartPlayModeHarnessCoroutine(exitPlayModeWhenDone: true);
        }

        private static void StartPlayModeHarnessCoroutine(bool exitPlayModeWhenDone)
        {
            var go = new GameObject("RuntimeTestHarness_PlayModeRunner");
            var harness = go.AddComponent<RuntimeTestHarness>();
            harness.RegisterDefaultScenarios();

            harness.ExecuteAllScenarios(report =>
            {
                Debug.Log($"[HarnessMenu] PlayMode Harness Finished! Passed: {report.passed}, Partial: {report.partial}, Blocked: {report.blocked}, Failed: {report.failed} / Total: {report.totalScenarios}");

                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "OUTBREAK QA - PlayMode Full Flow Report",
                        $"Hoàn thành chạy toàn bộ luồng thật trong PlayMode!\n\n" +
                        $"• Passed: {report.passed}\n" +
                        $"• Failed: {report.failed}\n" +
                        $"• Partial: {report.partial}\n" +
                        $"• Blocked (Manual/2-PC): {report.blocked}\n" +
                        $"• Total: {report.totalScenarios}\n\n" +
                        $"Biên bản JSON chi tiết đã lưu tại:\nTestResults/RuntimeHarness/",
                        "OK"
                    );
                }
                else
                {
                    SessionState.SetInt("OUTBREAK_QA_BATCH_EXITCODE", 0);
                }

                if (go != null) Object.Destroy(go);
                if (exitPlayModeWhenDone && EditorApplication.isPlaying)
                    EditorApplication.ExitPlaymode();
            });
        }

        private static void RunHarnessEditModeInternal(bool isBatch)
        {
            Debug.Log($"[HarnessMenu] Khởi động Runtime Test Harness (EditMode / BatchMode: {isBatch})...");

            var go = new GameObject("RuntimeTestHarness_Runner");
            var harness = go.AddComponent<RuntimeTestHarness>();
            harness.RegisterDefaultScenarios();

            IEnumerator runnerRoutine = harness.RunDirectSyncRoutine(report =>
            {
                Debug.Log($"[HarnessMenu] Đã hoàn thành toàn bộ kịch bản! Passed: {report.passed}, Partial: {report.partial}, Blocked: {report.blocked}, Failed: {report.failed} / Total: {report.totalScenarios}");

                if (isBatch)
                {
                    EditorApplication.Exit(report.failed > 0 ? 1 : 0);
                }
                else
                {
                    if (go != null) Object.DestroyImmediate(go);
                    EditorUtility.DisplayDialog(
                        "OUTBREAK QA - Test Harness (EditMode)",
                        $"Đã hoàn thành chạy Test Harness!\n\n" +
                        $"• Passed: {report.passed}\n" +
                        $"• Failed: {report.failed}\n" +
                        $"• Partial: {report.partial}\n" +
                        $"• Blocked: {report.blocked}\n" +
                        $"• Total: {report.totalScenarios}\n\n" +
                        $"Báo cáo JSON đã lưu tại:\nTestResults/RuntimeHarness/",
                        "OK"
                    );
                }
            });

            EditorApplication.CallbackFunction updateCallback = null;
            updateCallback = () =>
            {
                try
                {
                    if (!runnerRoutine.MoveNext())
                    {
                        EditorApplication.update -= updateCallback;
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[HarnessMenu] Exception trong editor update loop: {ex.Message}\n{ex.StackTrace}");
                    EditorApplication.update -= updateCallback;
                    if (isBatch) EditorApplication.Exit(1);
                }
            };

            EditorApplication.update += updateCallback;
        }
    }
}
#endif
