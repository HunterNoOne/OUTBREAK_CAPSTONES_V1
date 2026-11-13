using System;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public static class SyncInfectedHitboxEditor
    {
        private const string InfectedPrefabPath = "Assets/Prefab/Character/InfectedVersion2.prefab";
        private const string PlayerPrefabPath = "Assets/Prefab/Character/Player_V2.prefab";

        [MenuItem("Outbreak/Hitbox/Sync Infected Hitbox With Player")]
        public static void SyncHitbox()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[SyncInfectedHitbox] Không tìm thấy {PlayerPrefabPath}");
                return;
            }

            CapsuleCollider playerCapsule = playerPrefab.GetComponent<CapsuleCollider>();
            CharacterController playerCC = playerPrefab.GetComponent<CharacterController>();

            GameObject infectedContents = PrefabUtility.LoadPrefabContents(InfectedPrefabPath);
            if (infectedContents == null)
            {
                Debug.LogError($"[SyncInfectedHitbox] Không thể mở {InfectedPrefabPath}");
                return;
            }

            try
            {
                // 1. Đồng bộ hoặc thêm CapsuleCollider cho Infected
                CapsuleCollider infectedCapsule = infectedContents.GetComponent<CapsuleCollider>();
                if (infectedCapsule == null)
                {
                    infectedCapsule = infectedContents.AddComponent<CapsuleCollider>();
                    Debug.Log("<color=#00FFA3>[SyncInfectedHitbox]</color> Đã thêm CapsuleCollider vào InfectedVersion2");
                }

                if (playerCapsule != null)
                {
                    infectedCapsule.isTrigger = playerCapsule.isTrigger;
                    infectedCapsule.radius = playerCapsule.radius;
                    infectedCapsule.height = playerCapsule.height;
                    infectedCapsule.direction = playerCapsule.direction;
                    infectedCapsule.center = playerCapsule.center;
                }
                else
                {
                    infectedCapsule.isTrigger = true;
                    infectedCapsule.radius = 0.45f;
                    infectedCapsule.height = 1.6f;
                    infectedCapsule.direction = 1;
                    infectedCapsule.center = new Vector3(0f, 0.8f, 0f);
                }

                // 2. Đồng bộ CharacterController để việc di chuyển và tương tác vật lý tương đương Player
                CharacterController infectedCC = infectedContents.GetComponent<CharacterController>();
                if (infectedCC != null && playerCC != null)
                {
                    infectedCC.height = playerCC.height;
                    infectedCC.radius = playerCC.radius;
                    infectedCC.center = playerCC.center;
                    infectedCC.stepOffset = playerCC.stepOffset;
                    infectedCC.slopeLimit = playerCC.slopeLimit;
                }

                PrefabUtility.SaveAsPrefabAsset(infectedContents, InfectedPrefabPath);
                Debug.Log("<color=#00FFA3><b>[SyncInfectedHitbox]</b></color> ĐÃ ĐỒNG BỘ HOÀN TOÀN HITBOX CỦA INFECTED TƯƠNG ĐƯƠNG PLAYER_V2!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(infectedContents);
            }
        }
    }
}

