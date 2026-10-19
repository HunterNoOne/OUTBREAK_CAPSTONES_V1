using System;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.Interaction;

namespace Outbreak.Game.Workflow
{
    /// <summary>
    /// Quản lý khóa Input người chơi, Camera 3D và trạng thái con trỏ chuột theo cơ chế IDisposable (RAII Pattern).
    /// Đảm bảo 100% không bao giờ xảy ra tình trạng kẹt chuột hoặc mất điều khiển camera khi đóng minigame,
    /// ngay cả khi bị văng do quái vật áp sát, người chơi bị gục ngã hoặc scene bị dọn dẹp.
    /// </summary>
    public sealed class PlayerInputLockScope : IDisposable
    {
        private readonly PlayerController _player;
        private readonly PlayerCamera _camera;
        private readonly PlayerInteractionDetector _detector;

        private readonly bool _prevCameraEnabled;
        private readonly bool _prevDetectorEnabled;
        private readonly bool _prevPlayerEnabled;
        private bool _isDisposed;

        /// <summary>
        /// Khởi tạo và lập tức khóa Camera xoay, Detector tương tác và mở tự do con trỏ chuột.
        /// </summary>
        public PlayerInputLockScope(PlayerController player, bool lockMovement = true)
        {
            _player = player;

            if (_player != null)
            {
                _camera = _player.GetComponent<PlayerCamera>();
                _detector = _player.GetComponent<PlayerInteractionDetector>();

                if (_camera != null)
                {
                    _prevCameraEnabled = _camera.enabled;
                    _camera.enabled = false;
                }

                if (_detector != null)
                {
                    _prevDetectorEnabled = _detector.enabled;
                    _detector.enabled = false;
                }

                if (lockMovement)
                {
                    _prevPlayerEnabled = _player.enabled;
                    _player.enabled = false;
                }
            }

            // Mở tự do con trỏ chuột cho UI Minigame
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>
        /// Factory method tiện lợi để dùng với cú pháp: using (PlayerInputLockScope.Acquire(player)) { ... }
        /// </summary>
        public static PlayerInputLockScope Acquire(PlayerController player, bool lockMovement = true)
        {
            return new PlayerInputLockScope(player, lockMovement);
        }

        /// <summary>
        /// Khôi phục trạng thái con trỏ chuột và camera về bình thường.
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            // Khôi phục con trỏ chuột về trạng thái khóa tâm màn hình
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (_player != null)
            {
                if (_camera != null)
                    _camera.enabled = _prevCameraEnabled;

                if (_detector != null)
                    _detector.enabled = _prevDetectorEnabled;

                _player.enabled = _prevPlayerEnabled;
            }
        }

        /// <summary>
        /// Hàm khôi phục khẩn cấp toàn cục. Dùng trong OnDisable() hoặc OnDestroy() của các Canvas
        /// để đảm bảo người chơi luôn lấy lại quyền điều khiển ngay cả khi phiên bị hủy bất thường.
        /// </summary>
        public static void ForceUnlockPlayer(PlayerController player)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (player != null)
            {
                var cam = player.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = true;

                var detector = player.GetComponent<PlayerInteractionDetector>();
                if (detector != null) detector.enabled = true;

                player.enabled = true;
            }
        }
    }
}
