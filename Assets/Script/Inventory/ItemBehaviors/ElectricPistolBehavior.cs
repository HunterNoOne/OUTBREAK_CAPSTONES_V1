using System.Collections.Generic;
using UnityEngine;
using Outbreak.UI;
using Fusion;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi Súng Điện Tê Liệt (item_electric_pistol).
    /// - Bắn thẳng vào tâm hồng tâm Crosshair giữa màn hình.
    /// - Gây TÊ LIỆT (Stun) Infected trong 4.0 giây.
    /// - Mỗi lần nạp chỉ bắn được 1 phát duy nhất (Durability: 1 -> 0).
    /// - Khi hết pin, bấm [R] để tiêu hao 1 cục Pin (item_battery) trong túi đồ nạp lại.
    /// </summary>
    public class ElectricPistolBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_electric_pistol";
        public string ItemId => ItemIdValue;

        public const float FireRange = 25f;
        public const float StunDuration = 4.0f;
        public const float CooldownSeconds = 1.0f;

        private static readonly Dictionary<int, float> _nextFireTimes = new Dictionary<int, float>();

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            int userId = user.GetInstanceID();
            float now = Time.time;
            var invMgr = user.GetComponent<InventoryManager>() ?? user.GetComponentInChildren<InventoryManager>();
            var playerCtrl = user.GetComponent<PlayerController>() ?? user.GetComponentInChildren<PlayerController>();

            // 1. Kiểm tra Cooldown giữa các lần bóp cò
            if (_nextFireTimes.TryGetValue(userId, out float nextTime) && now < nextTime)
            {
                return false;
            }

            // 2. Kiểm tra Pin trong súng (Durability)
            int currentSlot = invMgr != null ? invMgr.SelectedSlotIndex : -1;
            if (invMgr != null && currentSlot >= 0 && currentSlot < InventoryManager.INVENTORY_SIZE)
            {
                var gunItem = invMgr.Items[currentSlot];
                if (gunItem.Durability < 0.5f)
                {
                    if (playerCtrl != null && playerCtrl.HasInputAuthority)
                    {
                        ItemToastNotificationUI.ShowNotification("⚡ Súng điện đã HẾT PIN! Bấm [R] để nạp Pin mới.");
                    }
                    PlayEmptyClickSFX(user);
                    _nextFireTimes[userId] = now + 0.4f;
                    return false;
                }
            }

            _nextFireTimes[userId] = now + CooldownSeconds;

            // 3. Lấy vị trí và hướng ngắm chuẩn xác thẳng vào tâm Crosshair giữa màn hình
            var pCam = user.GetComponent<PlayerCamera>() ?? user.GetComponentInChildren<PlayerCamera>();
            Transform camTransform = null;
            if (pCam != null && pCam.Camera != null)
            {
                camTransform = pCam.Camera.transform;
            }
            else if (Camera.main != null)
            {
                camTransform = Camera.main.transform;
            }

            Vector3 origin = camTransform != null ? camTransform.position : (user.transform.position + Vector3.up * 1.5f);
            Vector3 forward = camTransform != null ? camTransform.forward : user.transform.forward;

            // 4. Bắn Raycast tìm mục tiêu thẳng tâm
            Vector3 targetPoint = origin + forward * FireRange;
            bool hitInfected = false;

            if (Physics.Raycast(origin, forward, out RaycastHit hit, FireRange, ~0, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point;
                var targetInfected = hit.collider.GetComponentInParent<Outbreak.Infected.InfectedController>();
                var targetPlayer = hit.collider.GetComponentInParent<PlayerController>();
                var targetState = hit.collider.GetComponentInParent<OUTBREAK.Game.PlayerState>();

                if (targetInfected != null && targetInfected.gameObject != user)
                {
                    targetInfected.ApplyNPCStun(StunDuration);
                    StunVFX.Show(targetInfected, StunDuration);
                    hitInfected = true;
                }
                else if (targetPlayer != null && targetPlayer.gameObject != user && targetState != null && targetState.IsInfected)
                {
                    targetPlayer.ApplyNPCStun(StunDuration);
                    StunVFX.Show(targetPlayer, StunDuration);
                    hitInfected = true;
                }
            }

            // 5. Hiệu ứng viên đạn điện (Tia chớp Neon Cyan) & Âm thanh
            Vector3 muzzlePoint = origin + forward * 0.45f + (camTransform != null ? (camTransform.right * 0.18f - camTransform.up * 0.12f) : Vector3.zero);
            SpawnElectricTracer(muzzlePoint, targetPoint);
            SpawnElectricImpact(targetPoint, hit.normal);
            PlayElectricShotSFX(user);

            // 6. Trừ hết pin súng (1 phát bắn = hết pin)
            if (invMgr != null && currentSlot >= 0)
            {
                invMgr.UpdateItemDurability(currentSlot, 0f);
            }

            // 7. Thông báo kết quả cho chính người bắn
            if (playerCtrl != null && playerCtrl.HasInputAuthority)
            {
                if (hitInfected)
                {
                    ItemToastNotificationUI.ShowNotification("⚡ ĐÃ BẮN TRÚNG! Quái vật bị TÊ LIỆT 4.0s! (Bấm [R] để nạp Pin)");
                }
                else
                {
                    ItemToastNotificationUI.ShowNotification("⚡ Đã bắn 1 phát điện! Súng hết pin (Bấm [R] để nạp Pin)");
                }
            }

            return true;
        }

        private void SpawnElectricTracer(Vector3 start, Vector3 end)
        {
            GameObject tracerObj = new GameObject("VFX_ElectricTracer");
            var line = tracerObj.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);

            line.startWidth = 0.05f;
            line.endWidth = 0.015f;

            Shader s = Shader.Find("HDRP/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            Material mat = new Material(s);
            Color cyanGlow = new Color(0.1f, 0.95f, 1.0f, 1f);
            mat.color = cyanGlow;
            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", cyanGlow);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", cyanGlow * 2.5f);
            line.material = mat;

            Object.Destroy(tracerObj, 0.12f);
        }

        private void SpawnElectricImpact(Vector3 point, Vector3 normal)
        {
            GameObject impactObj = new GameObject("VFX_ElectricImpact");
            impactObj.transform.position = point;
            if (normal != Vector3.zero) impactObj.transform.rotation = Quaternion.LookRotation(normal);

            // Tạo tia lửa chớp điện tại điểm va chạm
            var light = impactObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3.5f;
            light.color = new Color(0.2f, 0.9f, 1f);
            light.intensity = 5f;

            Object.Destroy(impactObj, 0.15f);
        }

        private void PlayElectricShotSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>() ?? user.AddComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/NPC Tấn Công") ?? Resources.Load<AudioClip>("NPC Tấn Công");
            if (clip != null) audioSource.PlayOneShot(clip, 0.8f);
        }

        private void PlayEmptyClickSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>() ?? user.AddComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/Đèn pin bật tắt") ?? Resources.Load<AudioClip>("Đèn pin bật tắt");
            if (clip != null) audioSource.PlayOneShot(clip, 0.6f);
        }
    }
}
