// ═══════════════════════════════════════════════════════════════════════════
// PlayerState.Equipment.cs — Wearable equipment & sedative buff state
// ═══════════════════════════════════════════════════════════════════════════
using System;
using UnityEngine;
using Fusion;
using Outbreak.Inventory;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        // ── Networked Equipment Variables ────────────────────────────────
        [Networked] public NetworkBool HasMaskEquipped   { get; set; }
        [Networked] public NetworkBool HasGlovesEquipped { get; set; }
        [Networked] public float       CalmTimer        { get; set; }

        public bool IsCalm => CalmTimer > 0f;

        // ── Visual References & Cache ─────────────────────────────────────
        private Transform _headBone;
        private Transform _leftHandBone;
        private Transform _rightHandBone;

        private GameObject _maskVisualInstance;
        private GameObject _leftGloveVisualInstance;
        private GameObject _rightGloveVisualInstance;

        private bool _lastMaskEquipped = false;
        private bool _lastGlovesEquipped = false;

        // ── Equipment Methods ─────────────────────────────────────────────

        public bool EquipMask()
        {
            bool isNetworkActive = Object != null && Runner != null && Runner.IsRunning;
            if (isNetworkActive && !HasStateAuthority) return false;
            HasMaskEquipped = true;
            Debug.Log($"[PlayerState.Equipment] Đã đeo Khẩu Trang Y Tế bảo hộ!");
            return true;
        }

        public bool EquipGloves()
        {
            bool isNetworkActive = Object != null && Runner != null && Runner.IsRunning;
            if (isNetworkActive && !HasStateAuthority) return false;
            HasGlovesEquipped = true;
            Debug.Log($"[PlayerState.Equipment] Đã đeo Găng Tay Y Tế Tiệt Trùng!");
            return true;
        }

        public void ApplySedative(float duration = 30f)
        {
            if (!HasStateAuthority) return;
            CalmTimer = duration;
            FrenzyMeter = Mathf.Max(0f, FrenzyMeter - 60f);
            Debug.Log($"[PlayerState.Equipment] {Object.InputAuthority} đã uống Thuốc An Thần! Giảm căng thẳng, ổn định tâm lý trong {duration}s.");
        }

        public void BreakMask()
        {
            if (!HasStateAuthority) return;
            HasMaskEquipped = false;
            Debug.Log($"[PlayerState.Equipment] Khẩu trang y tế của {Object.InputAuthority} đã hấp thụ mầm bệnh và bị vỡ!");
        }

        public void ConsumeGloves()
        {
            if (!HasStateAuthority) return;
            HasGlovesEquipped = false;
            Debug.Log($"[PlayerState.Equipment] Găng tay y tế tiệt trùng của {Object.InputAuthority} đã tiêu hao sau khi hoàn thành sửa máy!");
        }

        // ── Visual Sync (chạy trên MỌI client trong Render) ───────────────

        internal void UpdateEquipmentVisuals()
        {
            bool maskOn = (bool)HasMaskEquipped;
            bool glovesOn = (bool)HasGlovesEquipped;

            if (maskOn != _lastMaskEquipped)
            {
                _lastMaskEquipped = maskOn;
                if (maskOn)
                {
                    AttachMaskVisual();
                }
                else
                {
                    DetachMaskVisual();
                }
            }

            if (glovesOn != _lastGlovesEquipped)
            {
                _lastGlovesEquipped = glovesOn;
                if (glovesOn)
                {
                    AttachGlovesVisual();
                }
                else
                {
                    DetachGlovesVisual();
                }
            }
        }

        private void EnsureEquipmentBones()
        {
            if (_headBone == null)
                _headBone = FindDeepChild(transform, "Head");
            if (_leftHandBone == null)
                _leftHandBone = FindDeepChild(transform, "L_Hand");
            if (_rightHandBone == null)
                _rightHandBone = FindDeepChild(transform, "R_Hand");
        }

        private Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (string.Equals(child.name, name, StringComparison.OrdinalIgnoreCase))
                    return child;
                Transform result = FindDeepChild(child, name);
                if (result != null) return result;
            }
            return null;
        }

        private void AttachMaskVisual()
        {
            if (_maskVisualInstance != null) return;
            EnsureEquipmentBones();
            if (_headBone == null) return;

            var inv = GetComponent<InventoryManager>();
            GameObject srcPrefab = null;
            if (inv != null && inv.itemDatabase != null)
            {
                var data = inv.itemDatabase.GetById("Mask");
                if (data != null && data.dropPrefab != null)
                {
                    srcPrefab = data.dropPrefab.gameObject;
                }
            }

            if (srcPrefab != null)
            {
                _maskVisualInstance = Instantiate(srcPrefab, _headBone);
                _maskVisualInstance.name = "Equipped_Mask_Visual";
                StripVisualComponents(_maskVisualInstance);

                _maskVisualInstance.transform.localPosition = new Vector3(0f, 0.05f, 0.12f);
                _maskVisualInstance.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                _maskVisualInstance.transform.localScale = Vector3.one * 0.85f;
            }
        }

        private void DetachMaskVisual()
        {
            if (_maskVisualInstance != null)
            {
                Destroy(_maskVisualInstance);
                _maskVisualInstance = null;
            }
        }

        private void AttachGlovesVisual()
        {
            EnsureEquipmentBones();

            if (_leftHandBone != null && _leftGloveVisualInstance == null)
            {
                _leftGloveVisualInstance = CreateGloveMeshVisual(_leftHandBone, "L_Glove_Visual");
            }
            if (_rightHandBone != null && _rightGloveVisualInstance == null)
            {
                _rightGloveVisualInstance = CreateGloveMeshVisual(_rightHandBone, "R_Glove_Visual");
            }
        }

        private GameObject CreateGloveMeshVisual(Transform handBone, string name)
        {
            GameObject gloveObj = new GameObject(name);
            gloveObj.transform.SetParent(handBone, false);
            gloveObj.transform.localPosition = Vector3.zero;
            gloveObj.transform.localRotation = Quaternion.identity;
            gloveObj.transform.localScale = Vector3.one;

            GameObject cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cuff.name = "Glove_Cuff";
            cuff.transform.SetParent(gloveObj.transform, false);
            cuff.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            cuff.transform.localScale = new Vector3(0.085f, 0.045f, 0.085f);
            cuff.transform.localRotation = Quaternion.identity;

            StripVisualComponents(cuff);

            Renderer r = cuff.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material mat = new Material(s);
                mat.color = new Color(0.2f, 0.75f, 0.85f, 1f); // Xanh tiệt trùng y tế
                r.material = mat;
            }

            return gloveObj;
        }

        private void DetachGlovesVisual()
        {
            if (_leftGloveVisualInstance != null)
            {
                Destroy(_leftGloveVisualInstance);
                _leftGloveVisualInstance = null;
            }
            if (_rightGloveVisualInstance != null)
            {
                Destroy(_rightGloveVisualInstance);
                _rightGloveVisualInstance = null;
            }
        }

        private void StripVisualComponents(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }
            foreach (var nb in go.GetComponentsInChildren<NetworkBehaviour>(true))
                Destroy(nb);
            var no = go.GetComponent<NetworkObject>();
            if (no != null)
                Destroy(no);

            go.layer = LayerMask.NameToLayer("Default");
            foreach (Transform c in go.transform)
                c.gameObject.layer = LayerMask.NameToLayer("Default");
        }
    }
}
