#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Multiplayer
{
    public class FusionMultiplayerTestFixture : MonoBehaviour
    {
        public NetworkRunner HostRunner { get; private set; }
        public NetworkRunner ClientRunner { get; private set; }

        public bool IsReady { get; private set; }
        public string SessionName { get; private set; }

        public IEnumerator SetupTwoInstanceSession(string sessionPrefix = "QA_SESSION", float timeout = 5f)
        {
            IsReady = false;

            // Kiểm tra môi trường batchmode không có UI loop
            if (Application.isBatchMode)
            {
                Debug.LogWarning("[FusionMultiplayerTestFixture] Batchmode CLI không hỗ trợ Photon Fusion NetworkRunner background tasks.");
                yield break;
            }

            // 1. Tạo Host Runner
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
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Host StartGame ném exception: {ex.Message}");
                Cleanup();
                yield break;
            }

            while (hostTask != null && !hostTask.IsCompleted)
            {
                yield return null;
            }

            if (hostTask == null || hostTask.IsFaulted)
            {
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Host StartGame bị lỗi task: {hostTask?.Exception?.Message}");
                Cleanup();
                yield break;
            }

            StartGameResult hostResult = default;
            try
            {
                hostResult = hostTask.Result;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FusionMultiplayerTestFixture] Host task.Result ném exception: {ex.Message}");
                Cleanup();
                yield break;
            }
            if (!hostResult.Ok)
            {
                Debug.LogError($"[FusionMultiplayerTestFixture] Host StartGame thất bại: {hostResult.ShutdownReason}");
                Cleanup();
                yield break;
            }

            Debug.Log($"[FusionMultiplayerTestFixture] Host đã sẵn sàng. Bắt đầu kết nối Client...");

            // 2. Tạo Client Runner
            var clientGo = new GameObject($"QA_ClientRunner_{SessionName}");
            ClientRunner = clientGo.AddComponent<NetworkRunner>();
            ClientRunner.ProvideInput = true;

            var clientSceneManager = clientGo.AddComponent<NetworkSceneManagerDefault>();

            var clientTask = ClientRunner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Client,
                SessionName = SessionName,
                SceneManager = clientSceneManager
            });

            while (!clientTask.IsCompleted)
            {
                yield return null;
            }

            var clientResult = clientTask.Result;
            if (!clientResult.Ok)
            {
                Debug.LogError($"[FusionMultiplayerTestFixture] Client StartGame thất bại: {clientResult.ShutdownReason}");
                Cleanup();
                yield break;
            }

            Debug.Log($"[FusionMultiplayerTestFixture] Client đã kết nối vào session: {SessionName}!");
            IsReady = true;
        }

        public void Cleanup()
        {
            if (ClientRunner != null && ClientRunner.IsRunning)
            {
                ClientRunner.Shutdown();
            }
            if (HostRunner != null && HostRunner.IsRunning)
            {
                HostRunner.Shutdown();
            }

            if (ClientRunner != null) Destroy(ClientRunner.gameObject);
            if (HostRunner != null) Destroy(HostRunner.gameObject);

            IsReady = false;
        }
    }
}
#endif

