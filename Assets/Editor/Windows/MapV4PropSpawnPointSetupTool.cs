using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Outbreak.Game.Items;
using Outbreak.Inventory;

namespace Outbreak.Editor
{
    public static class MapV4PropSpawnPointSetupTool
    {
        private const string RootName = "--- [PROP SPAWN POINTS - MAP V4] ---";

        private readonly struct ZoneSpawnRule
        {
            public readonly string ZoneObjectName;
            public readonly string Label;
            public readonly int Count;
            public readonly float SpreadRadius;
            public readonly ItemType[] AllowedTypes;

            public ZoneSpawnRule(string zoneObjectName, string label, int count, float spreadRadius, params ItemType[] allowedTypes)
            {
                ZoneObjectName = zoneObjectName;
                Label = label;
                Count = count;
                SpreadRadius = spreadRadius;
                AllowedTypes = allowedTypes;
            }
        }

        private static readonly ZoneSpawnRule[] Rules =
        {
            new ZoneSpawnRule("Zone_MEDICAL",       "Medical",       4, 2.2f, ItemType.Consumable),
            new ZoneSpawnRule("Zone_QUARANTINE",    "Quarantine",    3, 2.0f, ItemType.Consumable, ItemType.Misc),
            new ZoneSpawnRule("Zone_BIOLOGY",       "Biology",       3, 2.2f, ItemType.Consumable, ItemType.Resource),
            new ZoneSpawnRule("Zone_MAIN_RESEARCH", "MainResearch",  3, 2.4f, ItemType.Consumable, ItemType.Resource),
            new ZoneSpawnRule("Zone_SECRET_LAB",    "SecretLab",     2, 1.8f, ItemType.Consumable, ItemType.Resource),
            new ZoneSpawnRule("Zone_ARMORY",        "Armory",        2, 1.6f, ItemType.Weapon, ItemType.Misc),
            new ZoneSpawnRule("Zone_SECURITY",      "Security",      2, 1.8f, ItemType.Weapon, ItemType.Misc),
            new ZoneSpawnRule("Zone_TECHNOLOGY",    "Technology",    3, 2.2f, ItemType.Resource, ItemType.Consumable),
            new ZoneSpawnRule("Zone_GEN_MAIN",      "GenMain",       2, 2.0f, ItemType.Resource),
            new ZoneSpawnRule("Zone_GEN_AUX",       "GenAux",        2, 1.8f, ItemType.Resource),
            new ZoneSpawnRule("Zone_WORKSHOP",      "Workshop",      2, 2.0f, ItemType.Weapon, ItemType.Resource),
            new ZoneSpawnRule("Zone_EQUIPMENT",     "Equipment",     2, 1.8f, ItemType.Weapon, ItemType.Resource),
            new ZoneSpawnRule("Zone_STORAGE",       "Storage",       3, 2.2f, ItemType.Resource, ItemType.Consumable),
            new ZoneSpawnRule("Zone_SUPPLY",        "Supply",        2, 2.0f),
            new ZoneSpawnRule("Zone_HUB",           "Hub",           2, 2.5f),
            new ZoneSpawnRule("Zone_POI_ALPHA",     "PoiAlpha",      1, 1.2f),
            new ZoneSpawnRule("Zone_POI_BETA",      "PoiBeta",       1, 1.2f)
        };

        [MenuItem("Outbreak/Items/Setup PropSpawnPoints (Map V4)", false, 20)]
        public static void SetupMapV4SpawnPoints()
        {
            GameObject root = GameObject.Find(RootName);
            if (root != null)
            {
                if (!EditorUtility.DisplayDialog(
                    "Setup PropSpawnPoints (Map V4)",
                    $"Đã có sẵn nhóm '{RootName}'. Bạn có muốn xóa nhóm cũ và tạo lại bộ 39 điểm mới không?",
                    "Tạo lại",
                    "Hủy"))
                {
                    return;
                }
                Undo.DestroyObjectImmediate(root);
            }

            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Map V4 PropSpawnPoints Root");

            int totalCreated = 0;
            int missingZones = 0;

            for (int r = 0; r < Rules.Length; r++)
            {
                ZoneSpawnRule rule = Rules[r];
                GameObject zoneObj = FindSceneObjectByName(rule.ZoneObjectName);
                if (zoneObj == null)
                {
                    missingZones++;
                    Debug.LogWarning($"[MapV4SpawnSetup] Không tìm thấy '{rule.ZoneObjectName}' trong Scene hiện tại.");
                    continue;
                }

                GameObject group = new GameObject($"Group_{rule.Label}");
                group.transform.SetParent(root.transform, false);
                Undo.RegisterCreatedObjectUndo(group, $"Create Group_{rule.Label}");

                Vector3 center = GetZoneCenter(zoneObj);
                for (int i = 0; i < rule.Count; i++)
                {
                    Vector3 candidate = ComputeOffsetPosition(center, i, rule.Count, rule.SpreadRadius);
                    Vector3 grounded = SnapToFloor(candidate);

                    GameObject pointGo = new GameObject($"PropSpawnPoint_{rule.Label}_{i + 1:00}");
                    pointGo.transform.SetParent(group.transform, false);
                    pointGo.transform.position = grounded;
                    pointGo.transform.rotation = Quaternion.Euler(0f, (i * 90f) % 360f, 0f);
                    Undo.RegisterCreatedObjectUndo(pointGo, $"Create {pointGo.name}");

                    PropSpawnPoint spawnPoint = pointGo.AddComponent<PropSpawnPoint>();
                    spawnPoint.allowedTypes = rule.AllowedTypes != null && rule.AllowedTypes.Length > 0
                        ? new List<ItemType>(rule.AllowedTypes)
                        : new List<ItemType>();

                    EditorUtility.SetDirty(spawnPoint);
                    totalCreated++;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = root;

            Debug.Log($"<color=#00FFA3>[MapV4SpawnSetup] Đã tạo {totalCreated} PropSpawnPoint theo các Zone (thiếu {missingZones} Zone). Hãy kiểm tra vị trí trên Scene View rồi Ctrl+S để lưu!</color>");
        }

        private static GameObject FindSceneObjectByName(string objectName)
        {
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name == objectName)
                {
                    return allTransforms[i].gameObject;
                }
            }
            return null;
        }

        private static Vector3 GetZoneCenter(GameObject zoneObj)
        {
            Collider col = zoneObj.GetComponent<Collider>();
            if (col != null)
            {
                return col.bounds.center;
            }
            return zoneObj.transform.position;
        }

        private static Vector3 ComputeOffsetPosition(Vector3 center, int index, int count, float radius)
        {
            if (count <= 1) return center;
            float angleRad = (index / (float)count) * Mathf.PI * 2f;
            return center + new Vector3(Mathf.Cos(angleRad) * radius, 0f, Mathf.Sin(angleRad) * radius);
        }

        private static Vector3 SnapToFloor(Vector3 position)
        {
            Vector3 rayOrigin = position + Vector3.up * 2.0f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 8.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * 0.05f;
            }
            return position;
        }
    }
}
