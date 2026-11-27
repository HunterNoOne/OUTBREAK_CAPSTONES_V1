using System;
using Outbreak.Game;
using Outbreak.Inventory;
using Outbreak.UI;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class FormulaTerminalInteractable : MonoBehaviour, ILocalClientInteractable
    {
        [Header("Formula Terminal Config")]
        [SerializeField] private string[] requiredUsbIds =
        {
            Mg4FormulaItems.Frag1,
            Mg4FormulaItems.Frag2,
            Mg4FormulaItems.Frag3
        };
        [SerializeField] private string decodedItemId = Mg4FormulaItems.Complete;
        [SerializeField] private FormulaOverlayMinigameUI formulaOverlayUI;
        [SerializeField] private ChemicalMixingStation mixingStation;
        [SerializeField] private float interactDistance = 3f;

        private int _insertedMask;
        private bool _isDecoded;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            return Vector3.Distance(player.transform.position, transform.position) <= interactDistance;
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            if (IsDecoded(inventory))
            {
                return "[E] View Decoded Formula";
            }

            int allMask = GetAllRequiredMask(out int total);
            int inserted = CountInserted(allMask);

            if (HasUninsertedHeldUsb(inventory, allMask))
            {
                return $"[E] Plug in Formula USB ({inserted}/{total})";
            }

            if (allMask != 0 && (_insertedMask & allMask) == allMask)
            {
                return $"[E] Decode Formula ({total}/{total} USBs)";
            }

            if (inserted > 0)
            {
                return $"[E] View Loaded USB Data ({inserted}/{total})";
            }

            return $"Insert Formula USBs (0/{total})";
        }

        public void OnLocalInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            InventoryManager inventory = player.Inventory;
            if (inventory == null) return;

            ChemicalMixingStation station = ResolveMixingStation();

            if (IsDecoded(inventory))
            {
                _isDecoded = true;
                OpenAssembledOverlay(station);
                return;
            }

            int allMask = GetAllRequiredMask(out int total);
            int newlyInserted = InsertHeldUsbs(inventory, allMask);
            int currentMask = _insertedMask & allMask;

            if (currentMask == 0)
            {
                ItemToastNotificationUI.ShowNotification($"Insert Formula USBs (0/{total}). Find USB drives in the lab.");
                return;
            }

            if (allMask != 0 && currentMask == allMask)
            {
                Action onSolved = () =>
                {
                    _isDecoded = true;
                    if (inventory != null && !string.IsNullOrEmpty(decodedItemId))
                    {
                        inventory.RequestGrantDecodedFormula(decodedItemId);
                    }
                };
                OpenMergeOverlay(inventory, station, onSolved);
                return;
            }

            if (newlyInserted > 0)
            {
                int inserted = CountInserted(allMask);
                ItemToastNotificationUI.ShowNotification($"Plugged in Formula USB ({inserted}/{total}).");
            }

            OpenPartialOverlay(station, currentMask, total);
        }

        public void OnInteract(PlayerController player) { }

        public void OnHoldProgress(PlayerController player, float progress) { }

        public void OnCancelInteract(PlayerController player) { }

        private bool IsDecoded(InventoryManager inventory)
        {
            if (_isDecoded) return true;
            if (inventory == null || string.IsNullOrEmpty(decodedItemId)) return false;
            return inventory.HasItem(decodedItemId);
        }

        private int GetAllRequiredMask(out int total)
        {
            total = 0;
            int mask = 0;

            if (requiredUsbIds == null) return 0;

            int count = Mathf.Min(requiredUsbIds.Length, 31);
            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrEmpty(requiredUsbIds[i])) continue;
                mask |= (1 << i);
                total++;
            }

            return mask;
        }

        private int CountInserted(int allMask)
        {
            int active = _insertedMask & allMask;
            int count = 0;
            while (active != 0)
            {
                count += active & 1;
                active >>= 1;
            }

            return count;
        }

        private bool HasUninsertedHeldUsb(InventoryManager inventory, int allMask)
        {
            if (inventory == null || requiredUsbIds == null) return false;

            int count = Mathf.Min(requiredUsbIds.Length, 31);
            for (int i = 0; i < count; i++)
            {
                int bit = 1 << i;
                if ((allMask & bit) == 0 || (_insertedMask & bit) != 0) continue;

                if (inventory.HasItem(requiredUsbIds[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private int InsertHeldUsbs(InventoryManager inventory, int allMask)
        {
            if (inventory == null || requiredUsbIds == null) return 0;

            int newlyInserted = 0;
            int count = Mathf.Min(requiredUsbIds.Length, 31);
            for (int i = 0; i < count; i++)
            {
                int bit = 1 << i;
                if ((allMask & bit) == 0 || (_insertedMask & bit) != 0) continue;

                string usbId = requiredUsbIds[i];
                if (!inventory.HasItem(usbId)) continue;

                inventory.RequestRemoveItemById(usbId, 1);
                _insertedMask |= bit;
                newlyInserted++;
            }

            return newlyInserted;
        }

        private ChemicalMixingStation ResolveMixingStation()
        {
            if (mixingStation == null)
            {
                mixingStation = FindFirstObjectByType<ChemicalMixingStation>();
            }

            return mixingStation;
        }

        private void OpenMergeOverlay(InventoryManager inventory, ChemicalMixingStation station, Action onSolved)
        {
            if (formulaOverlayUI != null)
            {
                if (!formulaOverlayUI.gameObject.activeSelf)
                {
                    formulaOverlayUI.gameObject.SetActive(true);
                }

                formulaOverlayUI.Show(inventory, station, onSolved);
                return;
            }

            FormulaOverlayMinigameUI.Open(inventory, station, onSolved);
        }

        private void OpenPartialOverlay(ChemicalMixingStation station, int layerMask, int totalLayers)
        {
            if (formulaOverlayUI != null)
            {
                if (!formulaOverlayUI.gameObject.activeSelf)
                {
                    formulaOverlayUI.gameObject.SetActive(true);
                }

                formulaOverlayUI.ShowPartial(station, layerMask, totalLayers);
                return;
            }

            FormulaOverlayMinigameUI.OpenPartial(station, layerMask, totalLayers);
        }

        private void OpenAssembledOverlay(ChemicalMixingStation station)
        {
            if (formulaOverlayUI != null)
            {
                if (!formulaOverlayUI.gameObject.activeSelf)
                {
                    formulaOverlayUI.gameObject.SetActive(true);
                }

                formulaOverlayUI.ShowAssembled(station);
                return;
            }

            FormulaOverlayMinigameUI.OpenAssembled(station);
        }
    }
}
