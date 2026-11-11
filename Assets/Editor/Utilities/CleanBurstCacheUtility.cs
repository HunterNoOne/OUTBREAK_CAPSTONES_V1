using UnityEditor;
using UnityEngine;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Tiện ích tự động dọn dẹp Burst Cache bị hỏng và giải phóng file lock trong Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class CleanBurstCacheUtility
    {
        private const string CleanFlagKey = "Outbreak_BurstCache_AutoCleaned";

        static CleanBurstCacheUtility()
        {
            EditorApplication.delayCall += OnEditorReady;
        }

        private static void OnEditorReady()
        {
            // Do not call invalid menu items
        }

        [MenuItem("Outbreak/Optimization/Toggle Burst Compilation")]
        public static void ToggleBurst()
        {
            EditorApplication.ExecuteMenuItem("Jobs/Burst/Enable Compilation");
            Debug.Log("<color=#00FFA3><b>[Burst Utility]</b></color> Đã chuyển đổi trạng thái Burst Compilation (Bật/Tắt).");
        }
    }
}
