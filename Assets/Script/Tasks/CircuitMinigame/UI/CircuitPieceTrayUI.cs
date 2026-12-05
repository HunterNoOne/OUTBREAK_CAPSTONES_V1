using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace Outbreak.CircuitMinigame
{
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

            if (slotsContainer == null) slotsContainer = GetComponent<RectTransform>();
            _slots.Clear();
            var existingSlots = slotsContainer.GetComponentsInChildren<CircuitPieceSlotUI>(true);
            _slots.AddRange(existingSlots);

            for (int i = 0; i < _currentItems.Count; i++)
            {
                if (i >= _slots.Count) break;

                int count = _counts.ContainsKey(i) ? _counts[i] : _currentItems[i].count;
                _slots[i].gameObject.SetActive(true);
                _slots[i].Configure(i, _currentItems[i], count, isSelected: (i == SelectedSlotIndex));

                _slots[i].OnSlotClicked -= HandleSlotClicked;
                _slots[i].OnSlotClicked += HandleSlotClicked;
            }

            for (int i = _currentItems.Count; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(false);
            }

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
                trayHintText.text = "<color=#00FFA3>[PART SELECTED]:</color> Click empty slot to install  |  <color=#FFAA00>[Right Click]</color> to retrieve to tray";
            }
            else
            {
                trayHintText.text = "Tray is empty  |  <color=#FFAA00>[Right Click]</color> slot on board to retrieve part";
            }
        }
    }
}
