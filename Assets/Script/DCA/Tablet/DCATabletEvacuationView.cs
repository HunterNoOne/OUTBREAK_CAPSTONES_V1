using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Outbreak.Game;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Tab <b>Sơ Tán (Evacuation)</b> trên Máy Tính Bảng DCA (kế thừa <see cref="DCATabletViewBase"/> - Template Method).
    /// <para>
    /// Trách nhiệm duy nhất (SRP): hiển thị trạng thái Sơ tán theo từng pha trận đấu
    /// (Chưa mở khóa → Chọn vùng A/B → Đang phòng thủ / Trực thăng hạ cánh / Kết thúc) và nhận click chọn bãi đáp.
    /// </para>
    /// </summary>
    public sealed class DCATabletEvacuationView : DCATabletViewBase
    {
        private readonly TextMeshProUGUI _textEvacTimer;
        private readonly Button _btnHelipadAlpha;
        private readonly Button _btnHelipadBeta;
        private readonly Action<int> _onSelectHelipad;

        private bool _buttonsBound;
        private int _lastDisplayedTimer = -1;
        private string _lastStatusText;

        public override DCATabletScreenController.TabletView ViewType => DCATabletScreenController.TabletView.Evacuation;
        public override string ModeLabel => "CHOOSE THE EVACUATE ZONE";

        public DCATabletEvacuationView(
            GameObject panelEvacChoice,
            TextMeshProUGUI textEvacTimer,
            Button btnHelipadAlpha,
            Button btnHelipadBeta,
            Action<int> onSelectHelipad,
            Action<string> logMessage)
            : base(panelEvacChoice, logMessage)
        {
            _textEvacTimer = textEvacTimer;
            _btnHelipadAlpha = btnHelipadAlpha;
            _btnHelipadBeta = btnHelipadBeta;
            _onSelectHelipad = onSelectHelipad;
        }

        /// <summary>Gắn sự kiện click cho 2 nút A / B đúng 1 lần duy nhất (tránh cộng dồn listener).</summary>
        public void BindButtons() => BindButtonsOnce();

        private void BindButtonsOnce()
        {
            if (_buttonsBound) return;
            _buttonsBound = true;

            if (_btnHelipadAlpha != null)
            {
                _btnHelipadAlpha.onClick.RemoveAllListeners();
                _btnHelipadAlpha.onClick.AddListener(() => _onSelectHelipad?.Invoke(0));
            }

            if (_btnHelipadBeta != null)
            {
                _btnHelipadBeta.onClick.RemoveAllListeners();
                _btnHelipadBeta.onClick.AddListener(() => _onSelectHelipad?.Invoke(1));
            }
        }

        /// <summary>Kiểm tra hiện tại có đang trong pha DCA chọn vùng sơ tán A/B hay không.</summary>
        public bool CanChooseHelipad()
        {
            var tm = TaskManager.Instance;
            return tm != null &&
                   tm.CurrentAct == MatchAct.Evacuation &&
                   tm.CurrentEvacState == EvacSubState.ChoosingHelipad &&
                   tm.SelectedHelipadIndex == -1;
        }

        protected override void OnViewEntered()
        {
            _lastDisplayedTimer = -1;
            _lastStatusText = null;
            RefreshState(forceLog: true);
        }

        protected override void OnViewExited()
        {
            _lastDisplayedTimer = -1;
            _lastStatusText = null;
        }

        protected override void OnViewTick(float dt)
        {
            RefreshState(forceLog: false);
        }

        /// <summary>Cập nhật giao diện theo trạng thái hiện tại của TaskManager.</summary>
        public void RefreshState(bool forceLog = false)
        {
            var tm = TaskManager.Instance;

            if (tm == null || tm.CurrentAct != MatchAct.Evacuation)
            {
                ShowLockedState(forceLog);
                return;
            }

            if (tm.CurrentEvacState == EvacSubState.ChoosingHelipad && tm.SelectedHelipadIndex == -1)
            {
                ShowChoosingState(tm, forceLog);
                return;
            }

            ShowActiveEvacState(tm, forceLog);
        }

        /// <summary>Nhắc DCA trên thanh log khi đang ở tab khác mà đã tới lúc chọn vùng Sơ tán.</summary>
        public void TickInactivePrompt()
        {
            if (!CanChooseHelipad())
            {
                _lastDisplayedTimer = -1;
                return;
            }

            int remaining = Mathf.CeilToInt(TaskManager.Instance.EvacChoiceTimer);
            if (_lastDisplayedTimer != remaining)
            {
                _lastDisplayedTimer = remaining;
                Log($"[EVACUATION] Tap [EVACUATION] to select an evacuation zone. ({remaining}s)");
            }
        }

        private void ShowLockedState(bool forceLog)
        {
            SetChoiceButtonsInteractable(false);
            SetTitleText("EVACUATION PHASE NOT YET REACHED\n<size=70%>Complete vaccine preparation for activation</size>");
            if (forceLog)
            {
                Log("Not yet in the Evacuation phase | [E] or [ESC] Close");
            }
        }

        private void ShowChoosingState(TaskManager tm, bool forceLog)
        {
            SetChoiceButtonsInteractable(true);
            int remaining = Mathf.CeilToInt(tm.EvacChoiceTimer);
            SetTitleText($"CHOOSE THE EVACUATE ZONE ({remaining}s)");

            if (forceLog || _lastDisplayedTimer != remaining)
            {
                _lastDisplayedTimer = remaining;
                Log($"[EVACUATION] CHOOSE [A] (Alpha) or [B] (Beta) ({remaining}s)");
            }
        }

        private void ShowActiveEvacState(TaskManager tm, bool forceLog)
        {
            SetChoiceButtonsInteractable(false);
            string padLetter = tm.SelectedHelipadIndex == 1 ? "B" : "A";
            string statusText = BuildActiveStatusText(tm, padLetter);

            SetTitleText(statusText);
            if (forceLog || _lastStatusText != statusText)
            {
                _lastStatusText = statusText;
                Log($"{statusText} | [E] or [ESC] Close");
            }
        }

        private static string BuildActiveStatusText(TaskManager tm, string padLetter)
        {
            switch (tm.CurrentEvacState)
            {
                case EvacSubState.InboundToHelipad:
                    return $"ZONE {padLetter} SELECTED · AWAITING VACCINE";

                case EvacSubState.DefendingZone:
                    float defenseTime = Mathf.Max(0f, tm.EvacDefenseTimer);
                    int min = Mathf.FloorToInt(defenseTime / 60f);
                    int sec = Mathf.FloorToInt(defenseTime % 60f);
                    string suffix = !tm.IsVaccineInZone
                        ? " (PAUSED)"
                        : (tm.IsEvacContested ? " (CONTESTED)" : string.Empty);
                    return $"DEFENDING ZONE {padLetter} · {min:D2}:{sec:D2}{suffix}";

                case EvacSubState.BoardingWindow:
                    return $"HELICOPTER LANDING AT ZONE {padLetter} · {Mathf.CeilToInt(tm.EvacBoardingTimer)}s";

                case EvacSubState.EvacSuccess:
                    return "EVACUATION SUCCESSFUL!";

                case EvacSubState.EvacFailed:
                    return "EVACUATION FAILED!";

                default:
                    return $"ZONE {padLetter} SELECTED";
            }
        }

        private void SetChoiceButtonsInteractable(bool interactable)
        {
            if (_btnHelipadAlpha != null) _btnHelipadAlpha.interactable = interactable;
            if (_btnHelipadBeta != null) _btnHelipadBeta.interactable = interactable;
        }

        private void SetTitleText(string text)
        {
            if (_textEvacTimer != null && _textEvacTimer.text != text)
            {
                _textEvacTimer.text = text;
            }
        }
    }
}
