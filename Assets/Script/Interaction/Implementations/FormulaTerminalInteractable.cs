using System;
using Fusion;
using Outbreak.Game;
using Outbreak.Inventory;
using Outbreak.UI;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class FormulaTerminalInteractable : NetworkBehaviour, ILocalClientInteractable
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

        [Networked] private int NetworkedInsertedMask { get; set; }
        [Networked] private NetworkBool NetworkedIsDecoded { get; set; }

        private int _localInsertedMask;
        private bool _localIsDecoded;

        private bool HasValidNetworkObject => Object != null && Object.IsValid;
        private int EffectiveInsertedMask => HasValidNetworkObject ? (NetworkedInsertedMask | _localInsertedMask) : _localInsertedMask;
        private bool EffectiveIsDecoded => HasValidNetworkObject ? ((bool)NetworkedIsDecoded || _localIsDecoded) : _localIsDecoded;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public override void Spawned()
        {
            _localInsertedMask = NetworkedInsertedMask;
            _localIsDecoded = NetworkedIsDecoded;
        }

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

            if (allMask != 0 && (EffectiveInsertedMask & allMask) == allMask)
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
                SyncDecodedState();
                OpenAssembledOverlay(station);
                return;
            }

            int allMask = GetAllRequiredMask(out int total);
            int newlyInsertedMask = InsertHeldUsbs(inventory, allMask, out int newlyInsertedCount);
            if (newlyInsertedMask != 0)
            {
                SyncInsertedUsbs(newlyInsertedMask);
            }

            int currentMask = (EffectiveInsertedMask | newlyInsertedMask) & allMask;

            if (currentMask == 0)
            {
                ItemToastNotificationUI.ShowNotification($"Insert Formula USBs (0/{total}). Find USB drives in the lab.");
                return;
            }

            if (allMask != 0 && currentMask == allMask)
            {
                Action onSolved = () =>
                {
                    SyncDecodedState();
                    if (inventory != null && !string.IsNullOrEmpty(decodedItemId))
                    {
                        inventory.RequestGrantDecodedFormula(decodedItemId);
                    }
                };
                OpenMergeOverlay(inventory, station, onSolved);
                return;
            }

            if (newlyInsertedCount > 0)
            {
                int inserted = CountBits(currentMask);
                ItemToastNotificationUI.ShowNotification($"Plugged in Formula USB ({inserted}/{total}).");
            }

            OpenPartialOverlay(station, currentMask, total);
        }

        public void OnInteract(PlayerController player) { }

        public void OnHoldProgress(PlayerController player, float progress) { }

        public void OnCancelInteract(PlayerController player) { }

        private void SyncInsertedUsbs(int addedMask)
        {
            if (addedMask == 0) return;

            _localInsertedMask |= addedMask;

            if (!HasValidNetworkObject) return;

            if (HasStateAuthority)
            {
                NetworkedInsertedMask |= addedMask;
            }
            else
            {
                RPC_ReportInsertedUsbs(addedMask);
            }
        }

        private void SyncDecodedState()
        {
            _localIsDecoded = true;

            if (!HasValidNetworkObject) return;

            if (HasStateAuthority)
            {
                NetworkedIsDecoded = true;
            }
            else
            {
                RPC_ReportDecoded();
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportInsertedUsbs(int addedMask)
        {
            int allMask = GetAllRequiredMask(out _);
            int validAdded = addedMask & allMask;
            if (validAdded == 0) return;

            NetworkedInsertedMask |= validAdded;
            _localInsertedMask = NetworkedInsertedMask;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportDecoded()
        {
            NetworkedIsDecoded = true;
            _localIsDecoded = true;
        }

        private bool IsDecoded(InventoryManager inventory)
        {
            if (EffectiveIsDecoded) return true;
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
            return CountBits(EffectiveInsertedMask & allMask);
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            while (mask != 0)
            {
                count += mask & 1;
                mask >>= 1;
            }

            return count;
        }

        private bool HasUninsertedHeldUsb(InventoryManager inventory, int allMask)
        {
            if (inventory == null || requiredUsbIds == null) return false;

            int currentMask = EffectiveInsertedMask;
            int count = Mathf.Min(requiredUsbIds.Length, 31);
            for (int i = 0; i < count; i++)
            {
                int bit = 1 << i;
                if ((allMask & bit) == 0 || (currentMask & bit) != 0) continue;

                if (inventory.HasItem(requiredUsbIds[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private int InsertHeldUsbs(InventoryManager inventory, int allMask, out int newlyInsertedCount)
        {
            newlyInsertedCount = 0;
            if (inventory == null || requiredUsbIds == null) return 0;

            int currentMask = EffectiveInsertedMask;
            int addedMask = 0;
            int count = Mathf.Min(requiredUsbIds.Length, 31);
            for (int i = 0; i < count; i++)
            {
                int bit = 1 << i;
                if ((allMask & bit) == 0 || (currentMask & bit) != 0) continue;

                string usbId = requiredUsbIds[i];
                if (!inventory.HasItem(usbId)) continue;

                inventory.RequestRemoveItemById(usbId, 1);
                addedMask |= bit;
                newlyInsertedCount++;
            }

            return addedMask;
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
