using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Điều khiển Khay Linh Kiện Tự Ghép (Spider-Man Piece Inventory Tray):
    /// - Quản lý các slot mảnh ghép khả dụng (Straight, Corner, Modifier).
    /// - Cho phép người chơi click chọn mảnh để đặt vào các ô trống (Ghost Sockets) trên bảng mạch.
    /// - Hiển thị hướng dẫn phím chuột trái (đặt/xoay) và chuột phải (gỡ về khay).
    /// </summary>
    public class CircuitPieceTrayUI : MonoBehaviour
    {
        [Header("Hierarchy")]
        public RectTransform slotsContainer;
        public TextMeshProUGUI trayHintText;

        public event Action<int> OnPieceSelected;

        public int SelectedSlotIndex { get; private set; } = -1;

        private List<CircuitPieceSlotUI> _slots = new List<CircuitPieceSlotUI>();
        private List<CircuitPieceInventoryItem> _currentItems = new List<CircuitPieceInventoryItem>();
        private Dictionary<int, int> _counts = new Dictionary<int, int>();

        public void SetupTray(List<CircuitPieceInventoryItem> items, Dictionary<int, int> remainingCounts)
        {
            _currentItems = items ?? new List<CircuitPieceInventoryItem>();
            _counts = remainingCounts ?? new Dictionary<int, int>();

            if (_currentItems.Count == 0)
            {
                gameObject.SetActive(false);
                SelectedSlotIndex = -1;
                return;
            }

            gameObject.SetActive(true);

            // Tìm hoặc đảm bảo các SlotUI con
            if (slotsContainer == null) slotsContainer = GetComponent<RectTransform>();
            _slots.Clear();
            var existingSlots = slotsContainer.GetComponentsInChildren<CircuitPieceSlotUI>(true);
            _slots.AddRange(existingSlots);

            // Cấu hình từng slot
            for (int i = 0; i < _currentItems.Count; i++)
            {
                if (i >= _slots.Count) break;

                int count = _counts.ContainsKey(i) ? _counts[i] : _currentItems[i].count;
                _slots[i].gameObject.SetActive(true);
                _slots[i].Configure(i, _currentItems[i], count, isSelected: (i == SelectedSlotIndex));

                _slots[i].OnSlotClicked -= HandleSlotClicked;
                _slots[i].OnSlotClicked += HandleSlotClicked;
            }

            // Ẩn các slot dư
            for (int i = _currentItems.Count; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(false);
            }

            // Mặc định chọn slot đầu tiên còn số lượng
            AutoSelectFirstAvailable();
            UpdateHintMessage();
        }

        public void UpdateCounts(Dictionary<int, int> remainingCounts)
        {
            _counts = remainingCounts;

            for (int i = 0; i < _currentItems.Count && i < _slots.Count; i++)
            {
                int count = _counts.ContainsKey(i) ? _counts[i] : 0;
                _slots[i].UpdateCount(count, isSelected: (i == SelectedSlotIndex));
            }

            // Nếu slot đang chọn bị hết -> Tự động chuyển sang slot khác còn số lượng
            if (SelectedSlotIndex >= 0 && (!_counts.ContainsKey(SelectedSlotIndex) || _counts[SelectedSlotIndex] <= 0))
            {
                AutoSelectFirstAvailable();
            }

            UpdateHintMessage();
        }

        private void HandleSlotClicked(int index)
        {
            SelectSlot(index);
        }

        public void SelectSlot(int index)
        {
            SelectedSlotIndex = index;

            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].SetSelected(i == SelectedSlotIndex);
            }

            OnPieceSelected?.Invoke(SelectedSlotIndex);
            UpdateHintMessage();
        }

        private void AutoSelectFirstAvailable()
        {
            SelectedSlotIndex = -1;
            for (int i = 0; i < _currentItems.Count; i++)
            {
                int count = _counts.ContainsKey(i) ? _counts[i] : _currentItems[i].count;
                if (count > 0)
                {
                    SelectSlot(i);
                    return;
                }
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].SetSelected(false);
            }
        }

        public bool GetSelectedPiece(out CircuitPieceInventoryItem piece, out int slotIndex)
        {
            slotIndex = SelectedSlotIndex;
            if (SelectedSlotIndex >= 0 && SelectedSlotIndex < _currentItems.Count)
            {
                int count = _counts.ContainsKey(SelectedSlotIndex) ? _counts[SelectedSlotIndex] : 0;
                if (count > 0)
                {
                    piece = _currentItems[SelectedSlotIndex];
                    return true;
                }
            }

            piece = default;
            return false;
        }

        private void UpdateHintMessage()
        {
            if (trayHintText == null) return;

            if (SelectedSlotIndex >= 0 && _counts.ContainsKey(SelectedSlotIndex) && _counts[SelectedSlotIndex] > 0)
            {
                trayHintText.text = "<color=#00FFA3>▶ ĐÃ CHỌN LINH KIỆN:</color> Click vào ô trống trên bảng để gắn  |  <color=#FFAA00>[Chuột Phải]</color> vào ô để gỡ lại về khay";
            }
            else
            {
                trayHintText.text = "Khay linh kiện đã hết  |  <color=#FFAA00>[Chuột Phải]</color> vào ô trên bảng để thu hồi linh kiện";
            }
        }
    }
}
