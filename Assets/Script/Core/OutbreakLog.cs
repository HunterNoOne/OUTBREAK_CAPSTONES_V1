using System;
using System.Collections.Generic;
using Sentry;
using Sentry.Unity;
using UnityEngine;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Central logging and telemetry facade for OUTBREAK.
    /// Encapsulates Unity Debug logging, Sentry Breadcrumbs, Sentry Metrics, and rate-limited Warnings.
    /// Ensures quota preservation by leveraging Breadcrumbs and Lightweight Metrics over raw Error events.
    /// </summary>
    public static class OutbreakLog
    {
        // ── Session & User Tracking ─────────────────────────────────────────────
        private static float _sessionStartTime;
        private static string _currentUserId = "anonymous";
        private static string _currentUsername = "Anonymous";

        // ── Auto Initialization & Scene Tracking ────────────────────────────────
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            _sessionStartTime = Time.realtimeSinceStartup;

            Application.quitting += () =>
            {
                TrackGameQuit();
            };

            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (oldScene, newScene) =>
            {
                var sceneData = new Dictionary<string, string>
                {
                    { "old_scene", string.IsNullOrEmpty(oldScene.name) ? "none" : oldScene.name },
                    { "new_scene", newScene.name }
                };

                // Tự động tag scene hiện tại vào mọi lỗi/crash tiếp theo
                SentrySdk.ConfigureScope(scope =>
                {
                    scope.SetTag("current_scene", newScene.name);
                });

                Breadcrumb($"Chuyển Scene: {oldScene.name} -> {newScene.name}", "scene.transition", BreadcrumbLevel.Info, sceneData, logToConsole: true);
            };
        }

        #region User Authentication & Session Tracking

        /// <summary>
        /// Ghi nhận khi người chơi đăng nhập thành công. Gắn định danh vào Sentry Scope và đo lường.
        /// </summary>
        public static void TrackUserLogin(string userId, string username, string email = null)
        {
            _currentUserId = userId ?? "unknown";
            _currentUsername = username ?? "Unknown";

            // Cập nhật Sentry User Context
            SentrySdk.ConfigureScope(scope =>
            {
                scope.User = new SentryUser
                {
                    Id = _currentUserId,
                    Username = _currentUsername,
                    Email = email
                };
                scope.SetTag("user.name", _currentUsername);
            });

            var data = new Dictionary<string, string>
            {
                { "user_id", _currentUserId },
                { "username", _currentUsername }
            };
            if (!string.IsNullOrEmpty(email)) data["email"] = email;

            Breadcrumb($"User đăng nhập thành công: {_currentUsername} ({_currentUserId})", "auth.login", BreadcrumbLevel.Info, data, logToConsole: true);

            // Bắn một Sentry Message mức Info để ghi nhận sự kiện Đăng nhập lên Sentry/Web Admin
            try
            {
                SentrySdk.CaptureMessage($"[AUTH] Người chơi '{_currentUsername}' đã đăng nhập thành công", SentryLevel.Info);
            }
            catch { }

            try
            {
                SentrySdk.Metrics?.EmitCounter("auth.login_success", 1);
            }
            catch { }
        }

        /// <summary>
        /// Ghi nhận khi người chơi đăng xuất. Xoá User Context trên Sentry và tính thời gian phiên.
        /// </summary>
        public static void TrackUserLogout()
        {
            float playDuration = Time.realtimeSinceStartup - _sessionStartTime;
            int minutes = Mathf.FloorToInt(playDuration / 60f);
            int seconds = Mathf.FloorToInt(playDuration % 60f);

            var data = new Dictionary<string, string>
            {
                { "user_id", _currentUserId },
                { "username", _currentUsername },
                { "play_duration", $"{minutes}m {seconds}s" },
                { "duration_seconds", playDuration.ToString("F1") }
            };

            Breadcrumb($"User đăng xuất: {_currentUsername} - Thời gian chơi phiên này: {minutes} phút {seconds} giây", "auth.logout", BreadcrumbLevel.Info, data, logToConsole: true);

            // Bắn một Sentry Message mức Info để ghi nhận sự kiện Đăng xuất & Thời lượng chơi
            try
            {
                SentrySdk.CaptureMessage($"[AUTH] Người chơi '{_currentUsername}' đã đăng xuất (Thời gian chơi: {minutes}m {seconds}s)", SentryLevel.Info);
            }
            catch { }

            try
            {
                SentrySdk.Metrics?.EmitCounter("auth.logout", 1);
            }
            catch { }

            // Reset Sentry Scope User
            SentrySdk.ConfigureScope(scope =>
            {
                scope.User = null;
                scope.UnsetTag("user.name");
            });

            _currentUserId = "anonymous";
            _currentUsername = "Anonymous";
        }

        /// <summary>
        /// Ghi nhận khi người chơi thoát hẳn game (Game Quit).
        /// </summary>
        public static void TrackGameQuit()
        {
            float totalPlayDuration = Time.realtimeSinceStartup - _sessionStartTime;
            int minutes = Mathf.FloorToInt(totalPlayDuration / 60f);
            int seconds = Mathf.FloorToInt(totalPlayDuration % 60f);

            var data = new Dictionary<string, string>
            {
                { "user_id", _currentUserId },
                { "username", _currentUsername },
                { "total_play_time", $"{minutes}m {seconds}s" },
                { "total_seconds", totalPlayDuration.ToString("F1") }
            };

            Breadcrumb($"Thoát Game - Tổng thời gian chơi: {minutes}m {seconds}s ({_currentUsername})", "app.lifecycle", BreadcrumbLevel.Info, data, logToConsole: true);

            // Bắn một Sentry Message mức Info để ghi nhận thoát game & thời gian chơi
            try
            {
                SentrySdk.CaptureMessage($"[SESSION] Người chơi '{_currentUsername}' đã thoát game (Tổng thời gian: {minutes}m {seconds}s)", SentryLevel.Info);
            }
            catch { }
        }

        #endregion

        // ── Rate Limiting / Throttling Cache ─────────────────────────────────────
        private static readonly Dictionary<string, float> LastLoggedTimestamps = new Dictionary<string, float>();

        // Default cooldown: 10 seconds for performance warnings, 5 seconds for suspicious actions
        private const float DefaultWarningCooldownSeconds = 10f;

        #region Breadcrumbs & Lifecycle Helpers (Quota-friendly)

        /// <summary>
        /// Adds a breadcrumb to the current Sentry scope and mirrors to Debug.Log if requested.
        /// </summary>
        public static void Breadcrumb(
            string message,
            string category = "gameplay",
            BreadcrumbLevel level = BreadcrumbLevel.Info,
            Dictionary<string, string> data = null,
            bool logToConsole = false)
        {
            try
            {
                SentrySdk.AddBreadcrumb(
                    message: message,
                    category: category,
                    level: level,
                    data: data
                );
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OutbreakLog] Breadcrumb capture failed: {ex.Message}");
            }

            if (logToConsole)
            {
                Debug.Log($"[{category}] {message}");
            }
        }

        #endregion

        #region Network Lifecycle Logging (Phần 1)

        public static void NetworkConnectSuccess(string runnerMode, string sessionName = null)
        {
            var data = new Dictionary<string, string>
            {
                { "mode", runnerMode ?? "unknown" }
            };
            if (!string.IsNullOrEmpty(sessionName))
            {
                data["session"] = sessionName;
            }

            Breadcrumb($"Connected to Fusion Server successfully [{runnerMode}]", "network.connect", BreadcrumbLevel.Info, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("network.connect_success", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void NetworkDisconnected(string reason)
        {
            var data = new Dictionary<string, string>
            {
                { "reason", reason ?? "Unknown" }
            };

            Breadcrumb($"Disconnected from Fusion Server: {reason}", "network.disconnect", BreadcrumbLevel.Warning, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("network.disconnected", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void NetworkConnectFailed(string address, string reason)
        {
            var data = new Dictionary<string, string>
            {
                { "address", address ?? "unknown" },
                { "reason", reason ?? "unknown" }
            };

            Breadcrumb($"Connection Failed to {address}: {reason}", "network.connect_failed", BreadcrumbLevel.Error, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("network.connect_failed", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void NetworkPlayerJoined(string playerId, bool isLocalPlayer)
        {
            var data = new Dictionary<string, string>
            {
                { "player_id", playerId ?? "unknown" },
                { "is_local", isLocalPlayer.ToString() }
            };

            Breadcrumb($"Player Joined: {playerId} (Local: {isLocalPlayer})", "network.player_joined", BreadcrumbLevel.Info, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("network.player_joined", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void NetworkPlayerLeft(string playerId, bool isLocalPlayer)
        {
            var data = new Dictionary<string, string>
            {
                { "player_id", playerId ?? "unknown" },
                { "is_local", isLocalPlayer.ToString() }
            };

            Breadcrumb($"Player Left: {playerId} (Local: {isLocalPlayer})", "network.player_left", BreadcrumbLevel.Info, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("network.player_left", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void NetworkSceneLoadStart(string sceneName)
        {
            var data = new Dictionary<string, string>
            {
                { "scene", sceneName ?? "unknown" }
            };

            Breadcrumb($"Scene Load Started: {sceneName}", "network.scene", BreadcrumbLevel.Info, data, logToConsole: true);
        }

        public static void NetworkSceneLoadDone(string sceneName, bool isServer)
        {
            var data = new Dictionary<string, string>
            {
                { "scene", sceneName ?? "unknown" },
                { "is_server", isServer.ToString() }
            };

            Breadcrumb($"Scene Load Completed: {sceneName} (IsServer: {isServer})", "network.scene", BreadcrumbLevel.Info, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("network.scene_load_done", 1);
            }
            catch { /* metrics best-effort */ }
        }

        #endregion

        #region Gameplay & Ratio Tracking / Quota Preserving (Phần 2)

        /// <summary>
        /// Logs critical gameplay states (Incapacitated, Exhausted, Infected) via breadcrumb and metric.
        /// </summary>
        public static void GameplayStateChanged(string playerId, string stateName, bool active, string context = null)
        {
            var data = new Dictionary<string, string>
            {
                { "player_id", playerId ?? "unknown" },
                { "state", stateName },
                { "active", active.ToString() }
            };
            if (!string.IsNullOrEmpty(context))
            {
                data["context"] = context;
            }

            Breadcrumb($"Gameplay State '{stateName}' = {active} for {playerId}", "gameplay.state", BreadcrumbLevel.Info, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("gameplay.state_change", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void RescueAction(string rescuerId, string targetId, bool success)
        {
            var data = new Dictionary<string, string>
            {
                { "rescuer", rescuerId ?? "unknown" },
                { "target", targetId ?? "unknown" },
                { "success", success.ToString() }
            };

            Breadcrumb($"Rescue Action by {rescuerId} on {targetId} (Success: {success})", "gameplay.rescue", BreadcrumbLevel.Info, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitCounter("gameplay.rescue", 1);
            }
            catch { /* metrics best-effort */ }
        }

        public static void TaskProgress(string taskId, string playerId, float progress01, bool completed)
        {
            var data = new Dictionary<string, string>
            {
                { "task_id", taskId ?? "unknown" },
                { "player_id", playerId ?? "unknown" },
                { "progress", progress01.ToString("P0") },
                { "completed", completed.ToString() }
            };

            Breadcrumb($"Task {taskId} progress: {progress01:P0} (Completed: {completed})", "gameplay.task", BreadcrumbLevel.Info, data, logToConsole: false);

            try
            {
                if (completed)
                {
                    SentrySdk.Metrics?.EmitCounter("gameplay.task_completed", 1);
                }
            }
            catch { /* metrics best-effort */ }
        }

        #endregion

        #region Performance & Anti-cheat Throttled Warnings (Phần 3)

        /// <summary>
        /// Logs a throttled warning if FPS drops below threshold (< 20 FPS).
        /// Cooldown prevents flooding Sentry and exhausting quota.
        /// </summary>
        public static void PerformanceFpsDrop(float currentFps, float threshold = 20f, float cooldownSeconds = DefaultWarningCooldownSeconds)
        {
            const string rateKey = "perf_fps_drop";
            if (!IsRateLimitAllowed(rateKey, cooldownSeconds))
            {
                return;
            }

            string msg = $"Low FPS detected: {currentFps:F1} FPS (Threshold: {threshold} FPS)";
            var data = new Dictionary<string, string>
            {
                { "fps", currentFps.ToString("F1") },
                { "threshold", threshold.ToString("F1") }
            };

            Breadcrumb(msg, "performance.fps", BreadcrumbLevel.Warning, data, logToConsole: true);

            try
            {
                SentrySdk.Metrics?.EmitGauge("performance.low_fps", currentFps);
            }
            catch { /* best-effort */ }
        }

        /// <summary>
        /// Logs suspicious activity or rate-limit violations (anti-cheat indicator) throttled.
        /// </summary>
        public static void SuspiciousActivity(string playerId, string reason, float cooldownSeconds = 5f)
        {
            string rateKey = $"suspicious_{playerId}_{reason}";
            if (!IsRateLimitAllowed(rateKey, cooldownSeconds))
            {
                return;
            }

            string msg = $"Suspicious activity detected for {playerId}: {reason}";
            var data = new Dictionary<string, string>
            {
                { "player_id", playerId ?? "unknown" },
                { "reason", reason ?? "unknown" }
            };

            Breadcrumb(msg, "anticheat.suspicious", BreadcrumbLevel.Warning, data, logToConsole: true);
            Debug.LogWarning($"[OutbreakLog] {msg}");

            try
            {
                SentrySdk.Metrics?.EmitCounter("anticheat.suspicious_event", 1);
            }
            catch { /* best-effort */ }
        }

        #endregion

        #region General Log / Exception Helpers

        public static void Error(Exception ex, string contextMessage = null)
        {
            if (ex == null) return;

            if (!string.IsNullOrEmpty(contextMessage))
            {
                Breadcrumb(contextMessage, "exception.context", BreadcrumbLevel.Error);
                Debug.LogError($"[OutbreakLog] {contextMessage}: {ex.Message}\n{ex.StackTrace}");
            }
            else
            {
                Debug.LogError($"[OutbreakLog] Exception: {ex.Message}\n{ex.StackTrace}");
            }

            try
            {
                SentrySdk.CaptureException(ex);
            }
            catch (Exception captureEx)
            {
                Debug.LogWarning($"[OutbreakLog] SentrySdk.CaptureException failed: {captureEx.Message}");
            }
        }

        public static void Warning(string message, string category = "warning")
        {
            Breadcrumb(message, category, BreadcrumbLevel.Warning, logToConsole: true);
        }

        #endregion

        #region Internal Rate Limiting

        private static bool IsRateLimitAllowed(string key, float cooldownSeconds)
        {
            float now = Time.realtimeSinceStartup;
            if (LastLoggedTimestamps.TryGetValue(key, out float lastTime))
            {
                if (now - lastTime < cooldownSeconds)
                {
                    return false;
                }
            }

            LastLoggedTimestamps[key] = now;
            return true;
        }

        #endregion
    }
}
