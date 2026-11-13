#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;

namespace OUTBREAK.QA.Harness
{
    public static class TestResultRecorder
    {
        public static string SaveReport(RuntimeHarnessReport report, string filenamePrefix = "runtime_harness_report")
        {
            string dirPath = Path.Combine(Application.dataPath, "..", "TestResults", "RuntimeHarness");
            if (!Directory.Exists(dirPath))
            {
                Directory.CreateDirectory(dirPath);
            }

            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            string filename = $"{filenamePrefix}_{timestamp}.json";
            string fullPath = Path.Combine(dirPath, filename);

            string json = JsonUtility.ToJson(report, true);
            File.WriteAllText(fullPath, json);

            Debug.Log($"[TestResultRecorder] Đã lưu báo cáo Runtime Harness tại: {fullPath}");
            return fullPath;
        }
    }
}
#endif

