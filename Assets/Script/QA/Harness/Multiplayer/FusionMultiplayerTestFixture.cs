#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Fusion;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Multiplayer
{
    /// <summary>
    /// Provides real Photon Fusion 2 NetworkRunner test sessions:
    /// 1) SetupSingleHostSession (GameMode.Single): 100% offline StateAuthority session for testing [Networked] components.
    /// 2) SetupTwoInstanceSession (GameMode.Host + GameMode.Client): multi-peer relay session when running in PlayMode with network access.
    /// </summary>
    public class FusionMultiplayerTestFixture : MonoBehaviour
    {
        public NetworkRunner HostRunner { get; private set; }
        public NetworkRunner ClientRunner { get; private set; }

        public bool IsReady { get; private set; }
        public string SessionName { get; private set; }

        public IEnumerator SetupSingleHostSession(string sessionPrefix = "QA_SINGLE", float timeout = 8f)
        {
            IsReady = false;
            SessionName = $"{sessionPrefix}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";

            if (!Application.isPlaying)
            {
                Debug.LogWarning("[FusionMultiplayerTestFixture] GameMode.Single requires Unity PlayMode (Application.isPlaying == true).");
                yield break;
            }

            var hostGo = new GameObject($"QA_SingleHostRunner_{SessionName}");
            HostRunner = hostGo.AddComponent<NetworkRunner>();
            HostRunner.ProvideInput = true;
            var sceneMgr = hostGo.AddComponent<NetworkSceneManagerDefault>();

            System.Threading.Tasks.Task<StartGameResult> startTask = null;
            try
            {
                startTask = HostRunner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Single,
                    SessionName = SessionName,
                    SceneManager = sceneMgr
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Single StartGame threw exception: {ex.Message}");
                Cleanup();
                yield break;
            }

            float elapsed = 0f;
            while (startTask != null && !startTask.IsCompleted && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : 0.02f;
                yield return null;
            }

            if (startTask == null || !startTask.IsCompleted || startTask.IsFaulted || !startTask.Result.Ok)
            {
                string err = startTask == null
                    ? "null task"
                    : !startTask.IsCompleted
                        ? "timeout"
                        : startTask.IsFaulted
                            ? startTask.Exception?.GetBaseException().Message
                            : startTask.Result.ShutdownReason.ToString();
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Single session failed to start: {err}");
                Cleanup();
                yield break;
            }

            IsReady = true;
        }

        /// <summary>
        /// Registers runtime-created GameObjects containing <see cref="NetworkObject"/> onto the active
        /// <see cref="HostRunner"/> as scene objects so Fusion initializes all [Networked] properties,
        /// assigns StateAuthority/InputAuthority, and invokes Spawned() without needing prefab table registration.
        /// </summary>
        public bool AttachRuntimeNetworkObjects(params NetworkObject[] objects)
        {
            if (HostRunner == null || !HostRunner.IsRunning || objects == null || objects.Length == 0)
                return false;

            var baker = new NetworkObjectBaker();
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null)
                    baker.Bake(objects[i].gameObject);
            }

            HostRunner.RegisterSceneObjects(SceneRef.FromIndex(0), objects, loadId: (byte)UnityEngine.Random.Range(1, 250));
            return true;
        }

        public IEnumerator SetupTwoInstanceSession(string sessionPrefix = "QA_SESSION", float timeout = 10f)
        {
            IsReady = false;
            SessionName = $"{sessionPrefix}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";

            if (Application.isBatchMode || !Application.isPlaying)
            {
                Debug.LogWarning("[FusionMultiplayerTestFixture] Multi-peer Fusion requires interactive PlayMode (not BatchMode/EditMode).");
                yield break;
            }

            var hostGo = new GameObject($"QA_HostRunner_{SessionName}");
            HostRunner = hostGo.AddComponent<NetworkRunner>();
            HostRunner.ProvideInput = true;
            var hostSceneManager = hostGo.AddComponent<NetworkSceneManagerDefault>();

            System.Threading.Tasks.Task<StartGameResult> hostTask = null;
            try
            {
                hostTask = HostRunner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Host,
                    SessionName = SessionName,
                    SceneManager = hostSceneManager
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Host StartGame threw exception: {ex.Message}");
                Cleanup();
                yield break;
            }

            float hostElapsed = 0f;
            while (hostTask != null && !hostTask.IsCompleted && hostElapsed < timeout)
            {
                hostElapsed += Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : 0.02f;
                yield return null;
            }

            if (hostTask == null || !hostTask.IsCompleted || hostTask.IsFaulted || !hostTask.Result.Ok)
            {
                Cleanup();
                yield break;
            }

            var clientGo = new GameObject($"QA_ClientRunner_{SessionName}");
            ClientRunner = clientGo.AddComponent<NetworkRunner>();
            ClientRunner.ProvideInput = true;
            var clientSceneManager = clientGo.AddComponent<NetworkSceneManagerDefault>();

            System.Threading.Tasks.Task<StartGameResult> clientTask = null;
            try
            {
                clientTask = ClientRunner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Client,
                    SessionName = SessionName,
                    SceneManager = clientSceneManager
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Client StartGame threw exception: {ex.Message}");
                Cleanup();
                yield break;
            }

            float clientElapsed = 0f;
            while (clientTask != null && !clientTask.IsCompleted && clientElapsed < timeout)
            {
                clientElapsed += Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : 0.02f;
                yield return null;
            }

            if (clientTask == null || !clientTask.IsCompleted || clientTask.IsFaulted || !clientTask.Result.Ok)
            {
                Cleanup();
                yield break;
            }

            IsReady = true;
        }

        public void Cleanup()
        {
            try
            {
                if (ClientRunner != null && ClientRunner.IsRunning)
                    ClientRunner.Shutdown();
                if (HostRunner != null && HostRunner.IsRunning)
                    HostRunner.Shutdown();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Shutdown warning: {ex.Message}");
            }

            if (ClientRunner != null)
            {
                if (Application.isPlaying) Destroy(ClientRunner.gameObject);
                else DestroyImmediate(ClientRunner.gameObject);
                ClientRunner = null;
            }

            if (HostRunner != null)
            {
                if (Application.isPlaying) Destroy(HostRunner.gameObject);
                else DestroyImmediate(HostRunner.gameObject);
                HostRunner = null;
            }

            IsReady = false;
        }
    }
}
#endif
