using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Core
{
    public static class RuntimeAudioListenerGuard
    {
        private static bool _initialized;
        private static readonly List<AudioListener> ActiveListenersBuffer = new List<AudioListener>(4);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (!_initialized)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                SceneManager.sceneUnloaded += OnSceneUnloaded;
                _initialized = true;
            }

            EnsureSingleAudioListener();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSingleAudioListener();
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            EnsureSingleAudioListener();
        }

        public static void EnsureSingleAudioListener()
        {
            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            ActiveListenersBuffer.Clear();

            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener != null && listener.isActiveAndEnabled)
                    ActiveListenersBuffer.Add(listener);
            }

            if (ActiveListenersBuffer.Count == 1)
                return;

            if (ActiveListenersBuffer.Count > 1)
            {
                AudioListener preferred = SelectPreferredListener(ActiveListenersBuffer);
                for (int i = 0; i < ActiveListenersBuffer.Count; i++)
                {
                    AudioListener listener = ActiveListenersBuffer[i];
                    if (listener != null && listener != preferred)
                        listener.enabled = false;
                }
                return;
            }

            Camera targetCam = FindPreferredActiveCamera();
            if (targetCam != null)
            {
                if (targetCam.TryGetComponent<AudioListener>(out var existingOnCam))
                    existingOnCam.enabled = true;
                else
                    targetCam.gameObject.AddComponent<AudioListener>();
                return;
            }

            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener != null && listener.gameObject.activeInHierarchy)
                {
                    listener.enabled = true;
                    return;
                }
            }
        }

        private static AudioListener SelectPreferredListener(List<AudioListener> activeListeners)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.isActiveAndEnabled)
            {
                for (int i = 0; i < activeListeners.Count; i++)
                {
                    if (activeListeners[i].gameObject == mainCam.gameObject)
                        return activeListeners[i];
                }
            }

            for (int i = 0; i < activeListeners.Count; i++)
            {
                if (activeListeners[i].TryGetComponent<Camera>(out var cam) && cam.isActiveAndEnabled && cam.targetTexture == null)
                    return activeListeners[i];
            }

            return activeListeners[0];
        }

        private static Camera FindPreferredActiveCamera()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.isActiveAndEnabled && mainCam.targetTexture == null)
                return mainCam;

            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Camera fallback = null;
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera cam = cameras[i];
                if (cam == null || !cam.isActiveAndEnabled) continue;

                if (cam.targetTexture == null)
                    return cam;

                if (fallback == null)
                    fallback = cam;
            }

            return mainCam != null && mainCam.gameObject.activeInHierarchy ? mainCam : fallback;
        }
    }
}
