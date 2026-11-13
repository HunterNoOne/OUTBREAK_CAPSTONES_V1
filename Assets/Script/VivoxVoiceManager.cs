using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using Fusion;
using OUTBREAK.Core;

/// <summary>
/// VivoxVoiceManager — Quản lý Voice Chat 3D Proximity Audio chất lượng cao:
/// - Đồng bộ trạng thái đang nói (IsSpeaking) qua Photon Fusion để toàn bộ người chơi khác đều thấy.
/// - Hỗ trợ 3 chế độ Micro: Push-To-Talk (Giữ để nói), Toggle (Bấm để bật/tắt mic), Voice Activity (Tự động mở mic khi nói).
/// - Quản lý âm lượng Microphone và âm lượng đầu ra (Voice Output Volume).
/// - Tự động đồng bộ tên người chơi (SpeakerName) hiển thị trên HUD đồng đội.
/// - Đồng bộ 3D Positional Audio theo vị trí nhân vật và góc tai nghe Camera.
/// </summary>
public class VivoxVoiceManager : NetworkBehaviour
{
    public enum MicMode
    {
        PushToTalk = 0,
        Toggle = 1,
        VoiceActivity = 2
    }

    [Header("Cài đặt Phím & Kênh")]
    public string roomName = "Lobby_Outbreak_01";
    public Key pushToTalkKey = Key.V;

    [Header("Cấu hình Chế Độ Micro")]
    [Tooltip("Chế độ micro: PushToTalk (Giữ V), Toggle (Bấm V bật/tắt), VoiceActivity (Nói tự do)")]
    [SerializeField] private MicMode defaultMicMode = MicMode.PushToTalk;

    [Tooltip("Ngưỡng năng lượng âm thanh để tự mở mic ở chế độ Voice Activity (0.01 -> 0.2)")]
    [SerializeField] private float voiceActivationThreshold = 0.04f;

    // ── Networked Variables (Fusion) ─────────────────────────────────────────
    [Networked] public NetworkBool IsSpeaking { get; set; }
    [Networked] public NetworkString<_32> SpeakerName { get; set; }

    // ── Static Events & Registry ─────────────────────────────────────────────
    public static VivoxVoiceManager LocalInstance { get; private set; }
    public static readonly List<VivoxVoiceManager> AllVoiceManagers = new List<VivoxVoiceManager>();

    // Báo cho PlayerTalkingIndicator hiển thị icon trên đầu nhân vật
    public static event Action<GameObject, bool> OnPlayerTalkingChanged;

    // Báo cho VoiceChatHUD hiển thị danh sách người đang nói trên màn hình
    public static event Action<VivoxVoiceManager, bool> OnAnyPlayerSpeakingChanged;

    // Báo cho VoiceChatHUD biết Local Player đã spawn/despawn để hiện/ẩn HUD
    public static event Action<bool> OnLocalPlayerSpawnStateChanged;

    public static event Action<MicMode> OnMicModeChanged;
    public static event Action<Key> OnPushToTalkKeyChanged;

    public static bool IsLocalPlayerSpawned { get; private set; }
    public static float LocalSpeechEnergy { get; private set; }

    // Cài đặt lưu trữ PlayerPrefs
    public const string PREF_MIC_MODE = "Voice_MicMode";
    public const string PREF_MIC_VOLUME = "Voice_MicVolume";
    public const string PREF_OUTPUT_VOLUME = "Voice_OutputVolume";
    public const string PREF_PTT_KEY = "Voice_PushToTalkKey";
    public const Key DEFAULT_PTT_KEY = Key.V;

    public static Key CurrentPushToTalkKey { get; private set; } = DEFAULT_PTT_KEY;

    public MicMode CurrentMicMode { get; private set; } = MicMode.PushToTalk;

    // ── Internal State ───────────────────────────────────────────────────────
    private bool isLocalPlayer => HasInputAuthority;
    private static bool s_vivoxReady = false;
    public static bool IsVivoxReady => s_vivoxReady;
    public static bool IsChannelConnected => s_vivoxReady && !string.IsNullOrEmpty(s_currentChannel) && VivoxService.Instance != null && VivoxService.Instance.ActiveChannels != null && VivoxService.Instance.ActiveChannels.ContainsKey(s_currentChannel);
    private static bool s_isInitializing = false;
    private static string s_currentChannel = null;

    private bool _isToggleUnmuted = false;
    private float _voiceActivityHoldTimer = 0f;
    private bool _lastLocalSpeaking = false;
    private bool _lastSpeakingState = false;

    public override void Spawned()
    {
        if (!AllVoiceManagers.Contains(this))
        {
            AllVoiceManagers.Add(this);
        }

        if (!HasInputAuthority) return;

        LocalInstance = this;

        // Tự lấy tên session Photon Fusion làm tên kênh Vivox
        if (Runner != null && Runner.SessionInfo != null && !string.IsNullOrEmpty(Runner.SessionInfo.Name))
        {
            roomName = "OUTBREAK_" + Runner.SessionInfo.Name;
            Debug.Log($"[Vivox] Kênh voice: {roomName}");
        }

        LoadVoiceSettings();

        // Đồng bộ tên người chơi
        string myName = GetLocalPlayerDisplayName();
        if (HasStateAuthority)
        {
            SpeakerName = myName;
        }
        else
        {
            RPC_SetSpeakerName(myName);
        }

        IsLocalPlayerSpawned = true;
        OnLocalPlayerSpawnStateChanged?.Invoke(true);

        _ = InitVivoxAsync();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        AllVoiceManagers.Remove(this);

        if (HasInputAuthority)
        {
            if (LocalInstance == this) LocalInstance = null;
            IsLocalPlayerSpawned = false;
            OnLocalPlayerSpawnStateChanged?.Invoke(false);
        }
    }

    public override void Render()
    {
        // Khi giá trị IsSpeaking thay đổi qua mạng, thông báo cho các component hiển thị
        if (_lastSpeakingState != IsSpeaking)
        {
            _lastSpeakingState = IsSpeaking;
            OnPlayerTalkingChanged?.Invoke(gameObject, IsSpeaking);
            OnAnyPlayerSpeakingChanged?.Invoke(this, IsSpeaking);
        }
    }

    #region Vivox Initialization

    private async Task InitVivoxAsync()
    {
        if (s_isInitializing)
        {
            await WaitForVivoxReady();
            return;
        }

        if (s_vivoxReady && s_currentChannel == roomName)
        {
            Debug.Log("[Vivox] Đã kết nối từ trước, bỏ qua init lại.");
            return;
        }

        s_isInitializing = true;

        try
        {
            // 1. Khởi tạo Unity Services (nếu chưa init)
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
                options.SetProfile("Player_" + UnityEngine.Random.Range(0, 1000000));
                await UnityServices.InitializeAsync(options);
            }

            // 2. Đăng nhập ẩn danh
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                try
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }
                catch (Exception ex) when (ex.Message.Contains("already") || ex.Message.Contains("Invalid state"))
                {
                    Debug.LogWarning("[Vivox] Auth đang xử lý, chờ 1s...");
                    await Task.Delay(1000);
                }
            }

            // 3. Khởi tạo Vivox SDK (chỉ 1 lần)
            await VivoxService.Instance.InitializeAsync();

            // 4. Login Vivox
            if (!VivoxService.Instance.IsLoggedIn)
            {
                await VivoxService.Instance.LoginAsync();
            }

            // Cấu hình chống nổ âm, chống clipping, lọc ồn và AGC của Vivox
            ConfigureGlobalAudioQuality();

            // 5. Join kênh Positional 3D
            await JoinChannelSafeAsync(roomName);

            // 6. Áp dụng âm lượng đã lưu
            ApplySavedVolumes();

            s_vivoxReady = true;
            s_currentChannel = roomName;
            Debug.Log("[Vivox] Voice Chat 3D đã sẵn sàng!");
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

    private void ConfigureGlobalAudioQuality()
    {
        try
        {
            if (VivoxService.Instance != null && VivoxService.Instance.VivoxGlobalAudioSettings != null)
            {
                var settings = VivoxService.Instance.VivoxGlobalAudioSettings;
                settings.AudioClippingProtectorEnabled = true;
                settings.PositionalChannelVolumeProtectionEnabled = true;
                settings.AutomaticGainControlEnabled = true;
                settings.NoiseSuppressionEnabled = true;
                settings.VivoxAcousticEchoCancellationEnabled = true;
                Debug.Log("[Vivox] Đã kích hoạt bộ bảo vệ âm thanh: AudioClippingProtector, PositionalVolumeProtection, AGC, NoiseSuppression.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Vivox] Cảnh báo cấu hình âm thanh nâng cao: {ex.Message}");
        }
    }

    private async Task WaitForVivoxReady()
    {
        int waited = 0;
        while (s_isInitializing && waited < 100)
        {
            await Task.Delay(100);
            waited++;
        }
    }

    private async Task JoinChannelSafeAsync(string channelName)
    {
        if (VivoxService.Instance.ActiveChannels.Count > 0 &&
            !VivoxService.Instance.ActiveChannels.ContainsKey(channelName))
        {
            await VivoxService.Instance.LeaveAllChannelsAsync();
        }

        if (!VivoxService.Instance.ActiveChannels.ContainsKey(channelName))
        {
            // Bán kính 3D: nghe rõ nhất ở 2m (đứng cạnh nhau), giảm dần tự nhiên và tắt hẳn ở 28m
            var props = new Channel3DProperties(
                28,   // audibleDistance: mét
                2,    // conversationalDistance: mét (theo chuẩn tầm vóc nhân vật của Vivox, tránh bị hét sát tai khi đứng xa)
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

        // Tắt mic mặc định lúc đầu
        VivoxService.Instance.MuteInputDevice();
        _isToggleUnmuted = false;
    }

    #endregion

    #region Update & Voice Processing

    private void Update()
    {
        if (!isLocalPlayer || !s_vivoxReady) return;
        if (VivoxService.Instance == null) return;
        if (!VivoxService.Instance.ActiveChannels.ContainsKey(roomName)) return;

        // 1. Đo mức độ âm thanh Mic của local player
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

        // 2. Xử lý trạng thái nói theo MicMode
        bool shouldSpeak = false;

        switch (CurrentMicMode)
        {
            case MicMode.PushToTalk:
                if (Keyboard.current != null)
                {
                    Key activeKey = CurrentPushToTalkKey != Key.None ? CurrentPushToTalkKey : pushToTalkKey;
                    shouldSpeak = Keyboard.current[activeKey].isPressed;
                }
                break;

            case MicMode.Toggle:
                if (Keyboard.current != null)
                {
                    Key activeKey = CurrentPushToTalkKey != Key.None ? CurrentPushToTalkKey : pushToTalkKey;
                    if (Keyboard.current[activeKey].wasPressedThisFrame)
                    {
                        _isToggleUnmuted = !_isToggleUnmuted;
                    }
                }
                shouldSpeak = _isToggleUnmuted;
                break;

            case MicMode.VoiceActivity:
                if (LocalSpeechEnergy >= voiceActivationThreshold)
                {
                    _voiceActivityHoldTimer = 0.45f; // Giữ mic mở thêm 0.45s để không bị cụt câu
                }
                else if (_voiceActivityHoldTimer > 0f)
                {
                    _voiceActivityHoldTimer -= Time.deltaTime;
                }
                shouldSpeak = _voiceActivityHoldTimer > 0f;
                break;
        }

        // 3. Đổi trạng thái mic trên Vivox và đồng bộ qua mạng
        if (shouldSpeak != _lastLocalSpeaking)
        {
            _lastLocalSpeaking = shouldSpeak;

            if (shouldSpeak)
            {
                VivoxService.Instance.UnmuteInputDevice();
            }
            else
            {
                VivoxService.Instance.MuteInputDevice();
            }

            SetSpeakingNetworked(shouldSpeak);
        }

        // 4. Cập nhật vị trí âm thanh 3D liên tục theo nhân vật và Camera tai nghe (có giãn cách 10Hz)
        Update3DAudioPosition();
    }

    private float _last3DPosUpdateTime = 0f;
    private Vector3 _lastSpeakerPos;
    private Vector3 _lastListenerPos;
    private Vector3 _lastListenerForward;
    private const float MIN_3D_POS_INTERVAL = 0.1f; // Tối đa 10 Hz theo khuyến nghị của Vivox SDK

    private void Update3DAudioPosition()
    {
        if (Time.unscaledTime - _last3DPosUpdateTime < MIN_3D_POS_INTERVAL) return;
        if (string.IsNullOrEmpty(roomName)) return;
        if (VivoxService.Instance == null || !s_vivoxReady) return;
        if (VivoxService.Instance.ActiveChannels == null || !VivoxService.Instance.ActiveChannels.ContainsKey(roomName)) return;

        Transform listener = Camera.main != null ? Camera.main.transform : transform;
        if (listener == null) return;

        // Vị trí miệng người nói: ngang tầm đầu/mặt nhân vật (tránh bị lệch âm từ dưới chân)
        Vector3 curSpeakerPos = transform.position + Vector3.up * 1.6f;
        Vector3 curListenerPos = listener.position;
        Vector3 curListenerForward = listener.forward;

        // Chỉ gửi cập nhật nếu có di chuyển (> 0.05m) hoặc xoay góc nhìn (> 2 độ) để tránh làm nghẽn hàng đợi Vivox
        if ((curSpeakerPos - _lastSpeakerPos).sqrMagnitude < 0.0025f &&
            (curListenerPos - _lastListenerPos).sqrMagnitude < 0.0025f &&
            Vector3.Angle(curListenerForward, _lastListenerForward) < 2.0f)
        {
            return;
        }

        _last3DPosUpdateTime = Time.unscaledTime;
        _lastSpeakerPos = curSpeakerPos;
        _lastListenerPos = curListenerPos;
        _lastListenerForward = curListenerForward;

        try
        {
            VivoxService.Instance.Set3DPosition(
                curSpeakerPos,
                curListenerPos,
                curListenerForward,
                listener.up,
                roomName
            );
        }
        catch (VivoxApiException vxEx)
        {
            // Bỏ qua lỗi 1001 (Target Object Does Not Exist) khi kênh đang ngắt kết nối hoặc phiên chưa sẵn sàng
            if (vxEx.StatusCode != 1001)
            {
                Debug.LogWarning($"[Vivox] 3D Position update warning: {vxEx.Message}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Vivox] 3D Audio update exception: {ex.Message}");
        }
    }

    #endregion

    #region Network Synchronization

    private void SetSpeakingNetworked(bool speaking)
    {
        if (HasStateAuthority)
        {
            IsSpeaking = speaking;
        }
        else
        {
            RPC_SetSpeaking(speaking);
        }

        // Kích hoạt ngay cục bộ cho mượt mà không có độ trễ
        OnPlayerTalkingChanged?.Invoke(gameObject, speaking);
        OnAnyPlayerSpeakingChanged?.Invoke(this, speaking);
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_SetSpeaking(NetworkBool speaking)
    {
        IsSpeaking = speaking;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_SetSpeakerName(NetworkString<_32> name)
    {
        SpeakerName = name;
    }

    private string GetLocalPlayerDisplayName()
    {
        if (GameSession.IsAuthenticated &&
            GameSession.CurrentUser != null &&
            !string.IsNullOrEmpty(GameSession.CurrentUser.username))
        {
            return GameSession.CurrentUser.username;
        }

        if (Runner != null && Runner.LocalPlayer != PlayerRef.None)
        {
            return $"Player_{Runner.LocalPlayer.PlayerId}";
        }

        return "Người Chơi";
    }

    #endregion

    #region Settings & Preferences

    public void SetMicMode(MicMode mode)
    {
        CurrentMicMode = mode;
        _isToggleUnmuted = false;
        _voiceActivityHoldTimer = 0f;

        if (VivoxService.Instance != null && s_vivoxReady)
        {
            VivoxService.Instance.MuteInputDevice();
        }
        SetSpeakingNetworked(false);

        PlayerPrefs.SetInt(PREF_MIC_MODE, (int)mode);
        PlayerPrefs.Save();

        OnMicModeChanged?.Invoke(mode);
        Debug.Log($"[Vivox] Đã đổi chế độ Mic: {mode}");
    }

    /// <summary>
    /// Chuyển đổi giá trị thanh trượt 0.0 -> 1.0 sang decibel Vivox (-50 -> 0 dB).
    /// Mức mặc định chuẩn của Vivox là 0 dB (Nominal Gain, không khuếch đại làm vỡ tiếng/nổ loa).
    /// </summary>
    public static int VolumeToVivoxDb(float volume01)
    {
        float clamped = Mathf.Clamp01(volume01);
        if (clamped <= 0.01f) return -50; // Mute hoàn toàn

        // 100% (1.0) -> 0 dB (chuẩn gốc của Vivox, trong trẻo, không vỡ tiếng)
        // 50%  (0.5) -> ~-15 dB (khoảng 30% âm lượng tai người cảm nhận)
        // 0%   (0.0) -> -50 dB (tắt âm)
        return Mathf.RoundToInt(Mathf.Lerp(-50f, 0f, Mathf.Sqrt(clamped)));
    }

    public static void SetMicrophoneVolume(float volume01)
    {
        float clamped = Mathf.Clamp01(volume01);
        PlayerPrefs.SetFloat(PREF_MIC_VOLUME, clamped);
        PlayerPrefs.Save();

        try
        {
            if (VivoxService.Instance != null && VivoxService.Instance.IsLoggedIn)
            {
                int vivoxVol = VolumeToVivoxDb(clamped);
                VivoxService.Instance.SetInputDeviceVolume(vivoxVol);
            }
        }
        catch { }
    }

    public static void SetOutputVolume(float volume01)
    {
        float clamped = Mathf.Clamp01(volume01);
        PlayerPrefs.SetFloat(PREF_OUTPUT_VOLUME, clamped);
        PlayerPrefs.Save();

        try
        {
            if (VivoxService.Instance != null && VivoxService.Instance.IsLoggedIn)
            {
                int vivoxVol = VolumeToVivoxDb(clamped);
                VivoxService.Instance.SetOutputDeviceVolume(vivoxVol);
            }
        }
        catch { }
    }

    private void LoadVoiceSettings()
    {
        int modeIdx = PlayerPrefs.GetInt(PREF_MIC_MODE, (int)defaultMicMode);
        CurrentMicMode = (MicMode)Mathf.Clamp(modeIdx, 0, 2);

        string savedKeyStr = PlayerPrefs.GetString(PREF_PTT_KEY, DEFAULT_PTT_KEY.ToString());
        if (Enum.TryParse<Key>(savedKeyStr, out var parsedKey))
        {
            CurrentPushToTalkKey = parsedKey;
        }
        else
        {
            CurrentPushToTalkKey = DEFAULT_PTT_KEY;
        }
    }

    public static void SetPushToTalkKey(Key key)
    {
        CurrentPushToTalkKey = key;
        PlayerPrefs.SetString(PREF_PTT_KEY, key.ToString());
        PlayerPrefs.Save();
        OnPushToTalkKeyChanged?.Invoke(key);
        Debug.Log($"[Vivox] Đã cập nhật phím Push-to-Talk: {key}");
    }

    private void ApplySavedVolumes()
    {
        float micVol = PlayerPrefs.GetFloat(PREF_MIC_VOLUME, 1.0f);
        float outVol = PlayerPrefs.GetFloat(PREF_OUTPUT_VOLUME, 1.0f);
        SetMicrophoneVolume(micVol);
        SetOutputVolume(outVol);
    }

    #endregion

    private async void OnDestroy()
    {
        AllVoiceManagers.Remove(this);

        if (!isLocalPlayer) return;
        if (!s_vivoxReady) return;

        s_vivoxReady = false;
        s_currentChannel = null;

        try
        {
            if (VivoxService.Instance != null)
            {
                if (VivoxService.Instance.ActiveChannels.Count > 0)
                    await VivoxService.Instance.LeaveAllChannelsAsync();

                if (VivoxService.Instance.IsLoggedIn)
                    await VivoxService.Instance.LogoutAsync();
            }
        }
        catch { }
    }
}
