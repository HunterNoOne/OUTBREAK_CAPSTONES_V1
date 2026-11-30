using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Tab <b>Camera An Ninh (CCTV)</b> trên Máy Tính Bảng DCA (kế thừa <see cref="DCATabletViewBase"/> - Template Method).
    /// <para>
    /// Trách nhiệm duy nhất (SRP): kích hoạt các nguồn camera 3D trong <see cref="SecurityCameraManager"/>,
    /// gán trực tiếp RenderTexture lên 6 ô <see cref="RawImage"/> tĩnh trong prefab và giải phóng sạch khi rời tab.
    /// </para>
    /// </summary>
    public sealed class DCATabletSecurityCameraView : DCATabletViewBase
    {
        private static readonly Color NoSignalLabelColor = new Color(1f, 0.3f, 0.3f, 1f);
        private const int DefaultSlotCount = 6;

        private readonly RawImage[] _rawImages;
        private readonly TextMeshProUGUI[] _labels;
        private bool _feedsActive;

        public override DCATabletScreenController.TabletView ViewType => DCATabletScreenController.TabletView.CCTV;
        public override string ModeLabel => "CAMERA CCTV";

        public DCATabletSecurityCameraView(
            GameObject viewCctv,
            RawImage[] rawImages,
            TextMeshProUGUI[] labels,
            Action<string> logMessage)
            : base(viewCctv, logMessage)
        {
            _rawImages = rawImages;
            _labels = labels;
        }

        protected override void OnViewEntered()
        {
            Log("Security Cameras (CCTV) | [E] or [ESC] Close");

            int slotCount = _rawImages != null && _rawImages.Length > 0 ? _rawImages.Length : DefaultSlotCount;
            var camMgr = ResolveCameraManager();
            if (camMgr != null)
            {
                camMgr.SetEmbeddedCameraFeedsActive(true, slotCount);
                _feedsActive = true;
            }

            BindCameraSlots(camMgr, slotCount);
        }

        protected override void OnViewExited()
        {
            ForceCloseCameraIfActive();
        }

        protected override void OnViewTick(float dt)
        {
            if (!_feedsActive) return;
            var camMgr = ResolveCameraManager();
            if (camMgr != null)
            {
                camMgr.TickEmbeddedCameraFeeds();
            }
        }

        /// <summary>Tắt toàn bộ camera nhúng, xóa texture trên các ô RawImage và ẩn View_CCTV.</summary>
        public void ForceCloseCameraIfActive()
        {
            if (_feedsActive)
            {
                _feedsActive = false;
                var camMgr = ResolveCameraManager();
                if (camMgr != null)
                {
                    camMgr.SetEmbeddedCameraFeedsActive(false);
                }
            }

            ClearCameraSlots();

            if (RootPanel != null && RootPanel.activeSelf)
            {
                RootPanel.SetActive(false);
            }
        }

        private void BindCameraSlots(global::SecurityCameraManager camMgr, int slotCount)
        {
            for (int i = 0; i < slotCount; i++)
            {
                Texture tex = null;
                string camName = "NO SIGNAL";
                bool hasSignal = camMgr != null && camMgr.GetCameraFeedInfo(i, out tex, out camName);

                if (_rawImages != null && i < _rawImages.Length && _rawImages[i] != null)
                {
                    _rawImages[i].enabled = true;
                    _rawImages[i].texture = hasSignal ? tex : null;
                    _rawImages[i].color = hasSignal ? Color.white : Color.black;
                }

                if (_labels != null && i < _labels.Length && _labels[i] != null)
                {
                    _labels[i].text = camName;
                    _labels[i].color = hasSignal ? Color.white : NoSignalLabelColor;
                }
            }
        }

        private void ClearCameraSlots()
        {
            if (_rawImages == null) return;
            for (int i = 0; i < _rawImages.Length; i++)
            {
                if (_rawImages[i] != null)
                {
                    _rawImages[i].texture = null;
                    _rawImages[i].color = Color.black;
                }
            }
        }

        private static global::SecurityCameraManager ResolveCameraManager()
        {
            if (global::SecurityCameraManager.Instance != null)
                return global::SecurityCameraManager.Instance;
            return UnityEngine.Object.FindAnyObjectByType<global::SecurityCameraManager>();
        }
    }
}
