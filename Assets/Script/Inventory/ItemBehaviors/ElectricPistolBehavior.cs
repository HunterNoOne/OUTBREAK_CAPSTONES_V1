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
                        ItemToastNotificationUI.ShowNotification("⚡ Stun Gun OUT OF BATTERY! Press [R] to reload.");
                    }
                    PlayEmptyClickSFX(user);
                    _nextFireTimes[userId] = now + 0.4f;
                    return false;
                }
            }

            _nextFireTimes[userId] = now + CooldownSeconds;

            // 3. Xác định tia ngắm (Ray) đồng bộ trên Server / StateAuthority
            Vector3 origin = user.transform.position + Vector3.up * 1.5f;
            Vector3 forward = user.transform.forward;

            var pCam = user.GetComponent<PlayerCamera>() ?? user.GetComponentInChildren<PlayerCamera>();
            if (pCam != null)
            {
                if (playerCtrl != null && playerCtrl.HasInputAuthority && pCam.Camera != null)
                {
                    origin = pCam.Camera.transform.position;
                    forward = pCam.Camera.transform.forward;
                }
                else if (playerCtrl != null && playerCtrl.GetInput(out NetworkInputData netInput))
                {
                    Ray aimRay = pCam.GetAimRay(netInput.Yaw, netInput.Pitch);
                    origin = aimRay.origin;
                    forward = aimRay.direction;
                }
                else if (pCam.Camera != null && pCam.Camera.gameObject.activeInHierarchy)
                {
                    origin = pCam.Camera.transform.position;
                    forward = pCam.Camera.transform.forward;
                }
                else if (Camera.main != null && Camera.main.gameObject.activeInHierarchy)
                {
                    origin = Camera.main.transform.position;
                    forward = Camera.main.transform.forward;
                }
            }

            Vector3 targetPoint = origin + forward * FireRange;
            Vector3 impactNormal = -forward;
            bool hitInfected = false;

            // 4. Hit Detection:
            // Quét tia đạn điện với bán kính hào quang điện 0.55m
            // và cho phép va chạm cả Trigger (vì Collider chính của Player_V2 là Trigger CapsuleCollider)
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.55f, forward, FireRange, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                if (h.collider == null) continue;

                // Bỏ qua chính người bắn hoặc con của người bắn
                if (h.collider.transform.IsChildOf(user.transform) || h.collider.gameObject == user)
                    continue;

                // Resolve Collider trúng đạn về đúng Network Object / Controller
                var targetInfected = h.collider.GetComponentInParent<Outbreak.Infected.InfectedController>();
                var targetPlayer = h.collider.GetComponentInParent<PlayerController>();
                var targetState = h.collider.GetComponentInParent<OUTBREAK.Game.PlayerState>();

                if (targetInfected != null && targetInfected.gameObject != user)
                {
                    // Kiểm tra tính hợp lệ của Infected NetworkObject
                    if (targetInfected.Object != null && targetInfected.Object.IsValid)
                    {
                        targetPoint = h.point != Vector3.zero ? h.point : (origin + forward * h.distance);
                        impactNormal = h.normal != Vector3.zero ? h.normal : -forward;
                        Debug.Log($"<color=#00FFA3>[ElectricPistol]</color> Bắn trúng InfectedController: {targetInfected.name}");
                        targetInfected.ApplyNPCStun(StunDuration);
                        hitInfected = true;
                    }
                    break;
                }
                else if (targetPlayer != null && targetPlayer.gameObject != user)
                {
                    // Bắn trúng Player: Choáng Infected Player (hoặc áp dụng hiệu ứng cho người chơi nếu hợp lệ)
                    if (targetPlayer.Object != null && targetPlayer.Object.IsValid)
                    {
                        bool isTargetInfected = targetState != null && targetState.IsInfected;
                        if (isTargetInfected && !targetState.IsIncapacitated)
                        {
                            targetPoint = h.point != Vector3.zero ? h.point : (origin + forward * h.distance);
                            impactNormal = h.normal != Vector3.zero ? h.normal : -forward;
                            Debug.Log($"<color=#00FFA3>[ElectricPistol]</color> Bắn trúng Infected Player: {targetPlayer.name}");
                            targetPlayer.ApplyNPCStun(StunDuration);
                            StunVFX.Show(targetPlayer, StunDuration);
                            hitInfected = true;
                        }
                    }
                    break;
                }
                else
                {
                    // Nếu trúng vật cản môi trường (tường, cửa, sàn...) không phải trigger
                    // Dừng ngay lập tức tại bề mặt va chạm, đạn không xuyên qua và không gây stun cho ai
                    if (!h.collider.isTrigger)
                    {
                        targetPoint = h.point != Vector3.zero ? h.point : (origin + forward * h.distance);
                        impactNormal = h.normal != Vector3.zero ? h.normal : -forward;
                        hitInfected = false;
                        break;
                    }
                }
            }

            // 5. Đồng bộ hiệu ứng hình ảnh & âm thanh đến tất cả người chơi qua RPC trên StateAuthority
            Vector3 muzzlePoint = origin + forward * 0.45f;
            if (pCam != null && pCam.Camera != null)
            {
                muzzlePoint += (pCam.Camera.transform.right * 0.18f - pCam.Camera.transform.up * 0.12f);
            }

            if (playerCtrl != null)
            {
                playerCtrl.RPC_PlayElectricShotFX(muzzlePoint, targetPoint, impactNormal);
            }
            else
            {
                PlayFXOnClient(user, muzzlePoint, targetPoint, impactNormal);
            }

            // 6. Trừ hết pin súng (1 phát bắn = hết pin)
            if (invMgr != null && currentSlot >= 0)
            {
                invMgr.UpdateItemDurability(currentSlot, 0f);
            }

            // 7. Đồng bộ thông báo Toast đến chính người bắn qua RPC
            if (playerCtrl != null)
            {
                playerCtrl.RPC_NotifyAttackerHit(hitInfected);
            }
            else if (playerCtrl != null && playerCtrl.HasInputAuthority)
            {
                if (hitInfected)
                {
                    ItemToastNotificationUI.ShowNotification("⚡ HIT! Monster STUNNED for 4.0s! (Press [R] to reload Battery)");
                }
                else
                {
                    ItemToastNotificationUI.ShowNotification("⚡ Fired stun shot! Gun out of ammo (Press [R] to reload Battery)");
                }
            }

            return true;
        }

        public static void PlayFXOnClient(GameObject user, Vector3 muzzlePoint, Vector3 targetPoint, Vector3 impactNormal)
        {
            SpawnElectricTracer(muzzlePoint, targetPoint);
            SpawnElectricImpact(targetPoint, impactNormal);
            if (user != null)
            {
                PlayElectricShotSFX(user);
            }
        }

        private static void SpawnElectricTracer(Vector3 start, Vector3 end)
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

        private static void SpawnElectricImpact(Vector3 point, Vector3 normal)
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

        private static void PlayElectricShotSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>() ?? user.AddComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/NPC Tấn Công") ?? Resources.Load<AudioClip>("NPC Tấn Công");
            if (clip != null) audioSource.PlayOneShot(clip, 0.8f);
        }

        private static void PlayEmptyClickSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>() ?? user.AddComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/Đèn pin bật tắt") ?? Resources.Load<AudioClip>("Đèn pin bật tắt");
            if (clip != null) audioSource.PlayOneShot(clip, 0.6f);
        }
    }
}
