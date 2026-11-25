using System;
using UnityEngine;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Lớp cơ sở trừu tượng áp dụng mẫu thiết kế <b>Template Method</b> cho tất cả các tab của Máy Tính Bảng DCA.
    /// <para>
    /// - Tập trung hóa việc bật/tắt <see cref="RootPanel"/>, theo dõi trạng thái <see cref="IsActive"/> và ghi log ra thanh trạng thái.<br/>
    /// - Các lớp con chỉ cần override <see cref="OnViewEntered"/>, <see cref="OnViewExited"/>, <see cref="OnViewTick"/> cho logic riêng (SRP).
    /// </para>
    /// </summary>
    public abstract class DCATabletViewBase : IDCATabletView
    {
        private readonly Action<string> _logMessage;

        public abstract DCATabletScreenController.TabletView ViewType { get; }
        public abstract string ModeLabel { get; }
        public GameObject RootPanel { get; }
        public bool IsActive { get; protected set; }

        protected DCATabletViewBase(GameObject rootPanel, Action<string> logMessage)
        {
            RootPanel = rootPanel;
            _logMessage = logMessage;
        }

        /// <summary>Template Method: bật RootPanel, đánh dấu IsActive = true rồi gọi hook OnViewEntered().</summary>
        public void OnEnter()
        {
            IsActive = true;
            if (RootPanel != null && !RootPanel.activeSelf)
            {
                RootPanel.SetActive(true);
            }
            OnViewEntered();
        }

        /// <summary>Template Method: đánh dấu IsActive = false, gọi hook OnViewExited() rồi tắt RootPanel.</summary>
        public void OnExit()
        {
            IsActive = false;
            OnViewExited();
            if (RootPanel != null && RootPanel.activeSelf)
            {
                RootPanel.SetActive(false);
            }
        }

        /// <summary>Template Method: chỉ chạy OnViewTick(dt) khi tab đang thực sự mở.</summary>
        public void OnTick(float dt)
        {
            if (!IsActive) return;
            OnViewTick(dt);
        }

        /// <summary>Gửi thông báo ngắn lên thanh log của Tablet.</summary>
        protected void Log(string message) => _logMessage?.Invoke(message);

        /// <summary>Hook cho lớp con xử lý khi tab vừa mở.</summary>
        protected virtual void OnViewEntered() { }

        /// <summary>Hook cho lớp con dọn dẹp tài nguyên khi rời tab.</summary>
        protected virtual void OnViewExited() { }

        /// <summary>Hook cho lớp con cập nhật dữ liệu mỗi frame khi tab đang mở.</summary>
        protected virtual void OnViewTick(float dt) { }
    }
}
