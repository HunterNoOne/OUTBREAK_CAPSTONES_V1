using System;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine.InputSystem;

public class VivoxVoiceManager : MonoBehaviour
{
    // Đổi biến này thành biến kiểm tra Local Player của mạng bạn đang dùng
    // (Ví dụ: HasInputAuthority nếu dùng Fusion, IsOwner nếu dùng Netcode)
    public bool isLocalPlayer = true; 

    [Header("Cài đặt Voice")]
    public string roomName = "Lobby_Outbreak_01"; // Tên phòng (cùng phòng mới nghe thấy nhau)
    public Key pushToTalkKey = Key.V; // Phím bấm để nói (Dùng Input System mới)
    
    private bool isVivoxInitialized = false;
    private bool isJoiningChannel = false; // Chặn gọi Join nhiều lần cùng lúc

    async void Start()
    {
        // CHÚ Ý: Chỉ local player (người cầm máy) mới kết nối Mic và đăng nhập
        if (!isLocalPlayer) return;

        try
        {
            // 1. Dọn dẹp phiên cũ nếu có (QUAN TRỌNG: Ngăn lỗi 5049 "Only one ether channel")
            //    Khi player bị Destroy rồi Spawn lại (đổi scene/respawn), Vivox vẫn giữ kênh cũ
            if (VivoxService.Instance != null)
            {
                try
                {
                    if (VivoxService.Instance.ActiveChannels.Count > 0)
                        await VivoxService.Instance.LeaveAllChannelsAsync();

                    if (VivoxService.Instance.IsLoggedIn)
                        await VivoxService.Instance.LogoutAsync();
                }
                catch { /* Bỏ qua lỗi dọn dẹp — có thể chưa init lần đầu */ }
            }

            // 2. Khởi tạo Unity Services với Profile ngẫu nhiên 
            // (Giúp mở 2 game trên cùng 1 máy tính mà không bị trùng ID)
            InitializationOptions options = new InitializationOptions();
            options.SetProfile("Player_" + UnityEngine.Random.Range(0, 1000000).ToString());
            await UnityServices.InitializeAsync(options);

            // 3. Đăng nhập ẩn danh Unity Authentication
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            // 4. Khởi tạo Vivox SDK
            await VivoxService.Instance.InitializeAsync();
            isVivoxInitialized = true;

            // 5. Đăng nhập Vivox rồi mới Join kênh
            await VivoxService.Instance.LoginAsync();
            await JoinPositionalVoiceChannelAsync(roomName);
        }
        catch (Exception e)
        {
            Debug.LogError("[Vivox] Lỗi khởi tạo: " + e.Message);
        }
    }

    private async System.Threading.Tasks.Task JoinPositionalVoiceChannelAsync(string channelName)
    {
        // Chặn gọi trùng lặp
        if (isJoiningChannel) return;
        isJoiningChannel = true;

        try
        {
            // Đảm bảo không còn kênh nào đang mở (phòng khi gọi Join lại sau Respawn)
            if (VivoxService.Instance.ActiveChannels.Count > 0)
                await VivoxService.Instance.LeaveAllChannelsAsync();

            // Tùy chọn âm thanh 3D Positional
            Channel3DProperties positionalProps = new Channel3DProperties(
                32,      // audibleDistance: Xa 32 mét là không nghe thấy
                5,       // conversationalDistance: Cách 5 mét nghe rõ 100%
                1.0f,    // audioFadeIntensityByDistance
                AudioFadeModel.InverseByDistance
            );

            await VivoxService.Instance.JoinPositionalChannelAsync(
                channelName,
                ChatCapability.AudioOnly,
                positionalProps
            );

            Debug.Log($"[Vivox] Đã join kênh Voice 3D: {channelName}");

            // Mặc định tắt Mic khi mới vào (bấm V để nói)
            VivoxService.Instance.MuteInputDevice();
        }
        catch (Exception e)
        {
            Debug.LogError("[Vivox] Lỗi join kênh: " + e.Message);
        }
        finally
        {
            isJoiningChannel = false;
        }
    }

    void Update()
    {
        if (!isLocalPlayer || !isVivoxInitialized) return;
        if (VivoxService.Instance == null) return;
        if (!VivoxService.Instance.ActiveChannels.ContainsKey(roomName)) return;

        // --- PUSH-TO-TALK: Bấm V để nói ---
        if (Keyboard.current != null)
        {
            if (Keyboard.current[pushToTalkKey].wasPressedThisFrame)
                VivoxService.Instance.UnmuteInputDevice();
            else if (Keyboard.current[pushToTalkKey].wasReleasedThisFrame)
                VivoxService.Instance.MuteInputDevice();
        }

        // --- Cập nhật vị trí 3D liên tục ---
        if (Camera.main != null)
        {
            Transform earTransform = Camera.main.transform;
            VivoxService.Instance.Set3DPosition(
                gameObject.transform.position, // Vị trí miệng (phát tiếng)
                earTransform.position,         // Vị trí tai (nghe tiếng)
                earTransform.forward,          // Hướng nhìn
                earTransform.up,               // Hướng lên
                roomName
            );
        }
    }

    private async void OnDestroy()
    {
        if (!isVivoxInitialized || !isLocalPlayer) return;
        if (VivoxService.Instance == null) return;

        try
        {
            if (VivoxService.Instance.ActiveChannels.ContainsKey(roomName))
                await VivoxService.Instance.LeaveChannelAsync(roomName);

            if (VivoxService.Instance.IsLoggedIn)
                await VivoxService.Instance.LogoutAsync();
        }
        catch { /* Bỏ qua lỗi khi thoát */ }
    }
}
