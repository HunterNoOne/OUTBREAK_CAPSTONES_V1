using System;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine.InputSystem;
using System.Linq;
using Fusion;

/// <summary>
/// VivoxVoiceManager - Quản lý Voice Chat 3D (Proximity Audio).
/// Kế thừa NetworkBehaviour để tự detect HasInputAuthority (local player).
/// Gắn lên cả PlayerPrefab và InfectedPrefab — chỉ local player mới init Vivox.
/// </summary>
public class VivoxVoiceManager : NetworkBehaviour
{
    // isLocalPlayer tự được xác định qua HasInputAuthority (Fusion)
    // Không cần set tay nữa!
    private bool isLocalPlayer => HasInputAuthority;

    [Header("Cài đặt Voice")]
    public string roomName = "Lobby_Outbreak_01";
    public Key pushToTalkKey = Key.V;

    // ── Static event — PlayerTalkingIndicator lắng nghe ──────────────────────
    // Truyền ra GameObject của player đang nói (dùng cho World-space icon)
    public static event System.Action<GameObject, bool> OnPlayerTalkingChanged;

    // Báo cho VoiceChatHUD biết Local Player đã spawn/despawn để hiện/ẩn HUD
    public static event System.Action<bool> OnLocalPlayerSpawnStateChanged;
    public static bool IsLocalPlayerSpawned { get; private set; }

    // Mức độ âm thanh (0.0 -> 1.0) của mic local player
    public static float LocalSpeechEnergy { get; private set; }

    // ── Static: dùng chung cho tất cả instance ──────────────────────────────
    private static bool s_vivoxReady = false;       // Vivox đã init + login + join xong
    private static bool s_isInitializing = false;   // Đang trong quá trình init
    private static string s_currentChannel = null;  // Kênh đang tham gia
    // ────────────────────────────────────────────────────────────────────────

    public override void Spawned()
    {
        if (!HasInputAuthority) return;

        // Tự lấy tên session Photon Fusion làm tên kênh Vivox
        // (2 người trong cùng 1 phòng sẽ cùng 1 kênh voice)
        if (Runner != null && Runner.SessionInfo != null && !string.IsNullOrEmpty(Runner.SessionInfo.Name))
        {
            roomName = "OUTBREAK_" + Runner.SessionInfo.Name;
            Debug.Log($"[Vivox] Kênh voice: {roomName}");
        }

        IsLocalPlayerSpawned = true;
        OnLocalPlayerSpawnStateChanged?.Invoke(true);

        _ = InitVivoxAsync();
    }

    public override void Despawned(Fusion.NetworkRunner runner, bool hasState)
    {
        if (HasInputAuthority)
        {
            IsLocalPlayerSpawned = false;
            OnLocalPlayerSpawnStateChanged?.Invoke(false);
        }
    }

    async System.Threading.Tasks.Task InitVivoxAsync()
    {

        // Nếu đang init từ instance khác → chờ rồi kiểm tra lại
        if (s_isInitializing)
        {
            await WaitForVivoxReady();
            return;
        }

        // Nếu đã sẵn sàng và đang ở đúng kênh → không làm gì cả
        if (s_vivoxReady && s_currentChannel == roomName)
        {
            Debug.Log("[Vivox] Đã kết nối từ trước, bỏ qua init lại.");
            return;
        }

        s_isInitializing = true;

        try
        {
            // 1. Khởi tạo Unity Services với Profile ngẫu nhiên
            //    (Giúp 2 game trên cùng máy không trùng ID)
            var options = new InitializationOptions();
            options.SetProfile("Player_" + UnityEngine.Random.Range(0, 1000000));
            await UnityServices.InitializeAsync(options);

            // 2. Đăng nhập ẩn danh
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                try
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }
                catch (Exception ex) when (ex.Message.Contains("already") || ex.Message.Contains("Invalid state"))
                {
                    Debug.LogWarning("[Vivox] Auth đang xử lý, chờ 1.5s...");
                    await System.Threading.Tasks.Task.Delay(1500);
                }
            }

            // 3. Khởi tạo Vivox SDK (chỉ 1 lần)
            await VivoxService.Instance.InitializeAsync();

            // 4. Login Vivox (chỉ 1 lần)
            if (!VivoxService.Instance.IsLoggedIn)
            {
                await VivoxService.Instance.LoginAsync();
            }

            // 5. Join kênh Positional 3D
            await JoinChannelSafeAsync(roomName);

            s_vivoxReady = true;
            s_currentChannel = roomName;
        }
        catch (Exception e)
        {
            Debug.LogError("[Vivox] Lỗi khởi tạo: " + e.Message);
            s_vivoxReady = false;
        }
        finally
        {
            s_isInitializing = false;
        }
    }

    /// <summary>Chờ instance khác init xong (tối đa 10 giây)</summary>
    private async System.Threading.Tasks.Task WaitForVivoxReady()
    {
        int waited = 0;
        while (s_isInitializing && waited < 100)
        {
            await System.Threading.Tasks.Task.Delay(100);
            waited++;
        }
        Debug.Log(s_vivoxReady
            ? "[Vivox] Dùng lại kết nối sẵn có."
            : "[Vivox] Chờ init quá thời gian, có thể Vivox lỗi.");
    }

    /// <summary>Join kênh an toàn — rời kênh cũ trước nếu cần</summary>
    private async System.Threading.Tasks.Task JoinChannelSafeAsync(string channelName)
    {
        // Rời kênh khác nếu đang ở kênh sai
        if (VivoxService.Instance.ActiveChannels.Count > 0 &&
            !VivoxService.Instance.ActiveChannels.ContainsKey(channelName))
        {
            await VivoxService.Instance.LeaveAllChannelsAsync();
        }

        // Chỉ join nếu chưa ở trong kênh này
        if (!VivoxService.Instance.ActiveChannels.ContainsKey(channelName))
        {
            var props = new Channel3DProperties(
                32,   // audibleDistance: mét
                5,    // conversationalDistance: mét
                1.0f,
                AudioFadeModel.InverseByDistance
            );

            await VivoxService.Instance.JoinPositionalChannelAsync(
                channelName,
                ChatCapability.AudioOnly,
                props
            );

            Debug.Log($"[Vivox] Đã join kênh: {channelName}");
        }

        // Tắt mic mặc định (Push-To-Talk)
        VivoxService.Instance.MuteInputDevice();
    }

    void Update()
    {
        if (!isLocalPlayer || !s_vivoxReady) return;
        if (VivoxService.Instance == null) return;
        if (!VivoxService.Instance.ActiveChannels.ContainsKey(roomName)) return;

        // Push-To-Talk
        if (Keyboard.current != null)
        {
            if (Keyboard.current[pushToTalkKey].wasPressedThisFrame)
            {
                VivoxService.Instance.UnmuteInputDevice();
                OnPlayerTalkingChanged?.Invoke(gameObject, true);  // Báo đang nói
            }
            else if (Keyboard.current[pushToTalkKey].wasReleasedThisFrame)
            {
                VivoxService.Instance.MuteInputDevice();
                OnPlayerTalkingChanged?.Invoke(gameObject, false); // Báo ngừng nói
            }
        }

        // Lấy mức độ âm thanh của mic để truyền ra cho UI
        if (VivoxService.Instance.ActiveChannels.TryGetValue(roomName, out var channelParticipants))
        {
            var localParticipant = channelParticipants.FirstOrDefault(p => p.IsSelf);
            if (localParticipant != null)
            {
                LocalSpeechEnergy = (float)localParticipant.AudioEnergy;
            }
        }
        else
        {
            LocalSpeechEnergy = 0f;
        }

        // Cập nhật vị trí 3D
        if (Camera.main != null)
        {
            var ear = Camera.main.transform;
            VivoxService.Instance.Set3DPosition(
                transform.position,
                ear.position,
                ear.forward,
                ear.up,
                roomName
            );
        }
    }

    private async void OnDestroy()
    {
        if (!isLocalPlayer) return;

        // Chỉ dọn dẹp khi object này là người đang dùng Vivox
        // (tránh instance phụ vô tình logout của instance chính)
        if (!s_vivoxReady) return;

        s_vivoxReady = false;
        s_currentChannel = null;

        try
        {
            if (VivoxService.Instance == null) return;

            if (VivoxService.Instance.ActiveChannels.Count > 0)
                await VivoxService.Instance.LeaveAllChannelsAsync();

            if (VivoxService.Instance.IsLoggedIn)
                await VivoxService.Instance.LogoutAsync();
        }
        catch { /* Bỏ qua lỗi khi thoát */ }
    }
}
