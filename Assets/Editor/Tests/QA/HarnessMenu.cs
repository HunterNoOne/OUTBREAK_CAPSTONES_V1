#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using OUTBREAK.QA.Harness;

namespace OUTBREAK.QA.Editor
{
    public static class HarnessMenu
    {
        [MenuItem("OUTBREAK QA/Run Runtime Test Harness (In Editor)", false, 100)]
        public static void RunHarnessInEditor()
        {
            RunHarnessInternal(isBatch: false);
        }

        [MenuItem("OUTBREAK QA/Run Runtime Test Harness (Batchmode)", false, 101)]
        public static void RunHarnessFromBatchmode()
        {
            RunHarnessInternal(isBatch: Application.isBatchMode);
        }

        private static void RunHarnessInternal(bool isBatch)
        {
            Debug.Log($"[HarnessMenu] Khởi động Runtime Test Harness (BatchMode: {isBatch})...");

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
                    if (go != null)
                    {
                        Object.DestroyImmediate(go);
                    }
                    EditorUtility.DisplayDialog(
                        "OUTBREAK QA - Test Harness",
                        $"Đã hoàn thành chạy Test Harness!\n\n" +
                        $"• Passed: {report.passed}\n" +
                        $"• Partial: {report.partial}\n" +
                        $"• Blocked: {report.blocked}\n" +
                        $"• Failed: {report.failed}\n" +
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
                    if (isBatch)
                    {
                        EditorApplication.Exit(1);
                    }
                }
            };

            EditorApplication.update += updateCallback;
        }
    }
}
#endif

