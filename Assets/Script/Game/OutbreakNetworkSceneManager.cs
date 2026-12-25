using System.Collections;
using System.IO;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Custom Photon Fusion scene manager that reports real AsyncOperation scene-loading progress
    /// (Stage 1: 0% -> 75%) and target scene metadata to <see cref="LoadingScreenManager"/>.
    /// </summary>
    public sealed class OutbreakNetworkSceneManager : NetworkSceneManagerDefault
    {
        public static string LastTargetSceneName { get; private set; } = string.Empty;

        protected override IEnumerator LoadSceneCoroutine(SceneRef sceneRef, NetworkLoadSceneParameters sceneParams)
        {
            string sceneName = ResolveSceneName(sceneRef);
            LastTargetSceneName = sceneName;

            var (title, desc) = LoadingScreenManager.ResolveSceneLoadingCopy(sceneName);
            LoadingScreenManager.GetOrCreate()?.ShowLoading(title, $"{desc} (0%)", useRealProgress: true);

            return base.LoadSceneCoroutine(sceneRef, sceneParams);
        }

        protected override void OnLoadSceneProgress(SceneRef sceneRef, float progress)
        {
            base.OnLoadSceneProgress(sceneRef, progress);
            LoadingScreenManager.Instance?.SetSceneLoadProgress(progress, 0.75f, "Loading map environment...");
        }

        private static string ResolveSceneName(SceneRef sceneRef)
        {
            if (sceneRef.IsIndex)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(sceneRef.AsIndex);
                if (!string.IsNullOrEmpty(path))
                    return Path.GetFileNameWithoutExtension(path);
            }

            return sceneRef.ToString();
        }
    }
}
