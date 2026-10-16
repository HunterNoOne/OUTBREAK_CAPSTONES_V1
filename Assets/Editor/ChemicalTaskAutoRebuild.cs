#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// When the marker file exists, runs a full NV8 vaccine-lab remake once after scripts compile.
/// Deferred if the Editor is in Play Mode (OpenScene is illegal then).
/// </summary>
[InitializeOnLoad]
public static class ChemicalTaskAutoRebuild
{
    private const string MarkerPath = "Assets/Editor/NV8_FORCE_REBUILD.flag";
    private static bool _waitingForEditMode;

    static ChemicalTaskAutoRebuild()
    {
        EditorApplication.delayCall += TryRebuild;
    }

    private static void TryRebuild()
    {
        if (!File.Exists(MarkerPath)) return;

        // EditorSceneManager.OpenScene cannot run during Play Mode.
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (!_waitingForEditMode)
            {
                _waitingForEditMode = true;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
                Debug.LogWarning("[NV8] Auto-rebuild deferred — thoát Play Mode để remake bàn vaccine.");
            }
            return;
        }

        _waitingForEditMode = false;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        try
        {
            File.Delete(MarkerPath);
            if (File.Exists(MarkerPath + ".meta"))
                File.Delete(MarkerPath + ".meta");
        }
        catch
        {
            // Still attempt rebuild; marker may re-trigger next compile if delete failed.
        }

        Debug.Log("[NV8] Auto-rebuild marker detected — remaking vaccine lab task...");
        try
        {
            ChemicalTaskSceneInstaller.InstallGameplayMapInBackground();
            Debug.Log("[NV8] Auto-rebuild finished.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[NV8] Auto-rebuild failed: " + ex);
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        _waitingForEditMode = false;
        EditorApplication.delayCall += TryRebuild;
    }
}
#endif
