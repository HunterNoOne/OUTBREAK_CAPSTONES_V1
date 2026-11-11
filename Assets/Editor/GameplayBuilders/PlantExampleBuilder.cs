using System.Collections.Generic;
using Outbreak.Crafting;
using Outbreak.Interaction;
using Outbreak.Inventory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OUTBREAK.EditorTools
{
    public static class PlantExampleBuilder
    {
        private const string PotPath = "Assets/Stylized Plants in Pots/Prefabs/Pots/Pot_1.prefab";
        private const string SeedMeshPath = "Assets/Plants/WheatSeeds/SM_WheatSeeds_001.fbx";
        private const string SproutPath = "Assets/Stylized Plants in Pots/Prefabs/Plants/Plant_1.prefab";
        private const string YoungPath = "Assets/Stylized Plants in Pots/Prefabs/Plants/Plant_6.prefab";
        private const string MaturePath = "Assets/Stylized Plants in Pots/Prefabs/Plants/Plant_12.prefab";
        private const string PrefabPath = "Assets/Prefab/Crafting/ExamplePlantPot.prefab";

        [MenuItem("Outbreak/Items & Crafting/Plant - Create Example Pot")]
        public static void Create()
        {
            GameObject potModel = AssetDatabase.LoadAssetAtPath<GameObject>(PotPath);
            GameObject seedModel = AssetDatabase.LoadAssetAtPath<GameObject>(SeedMeshPath);
            GameObject sprout = AssetDatabase.LoadAssetAtPath<GameObject>(SproutPath);
            GameObject young = AssetDatabase.LoadAssetAtPath<GameObject>(YoungPath);
            GameObject mature = AssetDatabase.LoadAssetAtPath<GameObject>(MaturePath);
            if (potModel == null || seedModel == null || sprout == null || young == null || mature == null)
            {
                Debug.LogError("[Plant] Thiếu model chậu, hạt hoặc cây. Import asset trước khi tạo chậu mẫu.");
                return;
            }

            GameObject root = new GameObject("ExamplePlantPot");
            root.AddComponent<BoxCollider>().size = new Vector3(0.8f, 0.9f, 0.8f);
            root.GetComponent<BoxCollider>().center = new Vector3(0f, 0.45f, 0f);
            PlantPotInteractable pot = root.AddComponent<PlantPotInteractable>();
            root.AddComponent<Fusion.NetworkObject>();

            GameObject potVisual = (GameObject)PrefabUtility.InstantiatePrefab(potModel, root.transform);
            potVisual.name = "Pot";
            potVisual.transform.localPosition = Vector3.zero;

            CreateStage(root.transform, "Stage_Seed", seedModel, new Vector3(0f, 0.42f, 0f), 0.35f);
            CreateStage(root.transform, "Stage_Sprout", sprout, new Vector3(0f, 0.35f, 0f), 0.55f);
            CreateStage(root.transform, "Stage_Young", young, new Vector3(0f, 0.35f, 0f), 0.8f);
            CreateStage(root.transform, "Stage_Mature", mature, new Vector3(0f, 0.35f, 0f), 1f);

            SerializedObject serialized = new SerializedObject(pot);
            Assign(serialized, "seedVisual", root.transform.Find("Stage_Seed").gameObject);
            Assign(serialized, "sproutVisual", root.transform.Find("Stage_Sprout").gameObject);
            Assign(serialized, "youngVisual", root.transform.Find("Stage_Young").gameObject);
            Assign(serialized, "matureVisual", root.transform.Find("Stage_Mature").gameObject);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            CreateSeedPickup();
            AssetDatabase.SaveAssets();
            Debug.Log("[Plant] Đã tạo ExamplePlantPot và ExampleSeedPickup trong Assets/Prefab/Crafting. Kéo cả hai vào map.");
        }

        [MenuItem("Outbreak/Items & Crafting/Plant - Scatter Seed Bags")]
        public static void ScatterSeedBags()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Crafting/ExampleSeedPickup.prefab");
            GameObject example = GameObject.Find("ExampleSeedPickup");
            if (prefab == null || example == null)
            {
                Debug.LogError("[Plant] Mở map có ExampleSeedPickup rồi chạy lại. Prefab example không bị đổi.");
                return;
            }

            Vector3 origin = example.transform.position;
            string[] ids = { "item_seed_mint", "item_seed_aloe", "item_seed_herb" };
            string[] labels = { "Hạt bạc hà", "Hạt nha đam", "Hạt thảo dược" };
            var occupied = new List<Vector3> { origin };
            foreach (ItemPickupInteractable pickup in Object.FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None))
                occupied.Add(pickup.transform.position);

            int placed = 0;
            for (int attempt = 0; attempt < 80 && placed < 6; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(4.5f, 16f);
                Vector3 flat = origin + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                Vector3 point = flat;
                if (Physics.Raycast(flat + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 8f))
                    point = hit.point;
                point.y = origin.y;

                bool crowded = false;
                foreach (Vector3 taken in occupied)
                {
                    if (Vector3.Distance(new Vector3(taken.x, 0f, taken.z), new Vector3(point.x, 0f, point.z)) < 2.4f)
                    {
                        crowded = true;
                        break;
                    }
                }
                if (crowded) continue;

                int kind = placed % 3;
                GameObject bag = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                bag.name = $"SeedBag_{kind}_{placed + 1}";
                bag.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                ItemPickupInteractable item = bag.GetComponent<ItemPickupInteractable>();
                SerializedObject serialized = new SerializedObject(item);
                serialized.FindProperty("itemId").stringValue = ids[kind];
                serialized.FindProperty("itemName").stringValue = labels[kind];
                serialized.FindProperty("amount").intValue = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Undo.RegisterCreatedObjectUndo(bag, "Rải bịch hạt");
                occupied.Add(point);
                placed++;
            }

            if (placed > 0)
                EditorSceneManager.MarkSceneDirty(example.scene);
            Debug.Log($"[Plant] Đã rải {placed} bịch hạt quanh example. ExampleSeedPickup giữ nguyên tại {origin}.");
        }

        [MenuItem("Outbreak/Items & Crafting/Plant - Scatter Pots")]
        public static void ScatterPots()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject roundPot = AssetDatabase.LoadAssetAtPath<GameObject>(PotPath);
            GameObject shortPot = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized Plants in Pots/Prefabs/Pots/Pot_2.prefab");
            GameObject example = GameObject.Find("ExamplePlantPot");
            if (prefab == null || roundPot == null || shortPot == null || example == null)
            {
                Debug.LogError("[Plant] Mở map có ExamplePlantPot rồi chạy lại. Chậu example không bị đổi.");
                return;
            }

            Vector3 origin = example.transform.position;
            GameObject[] potModels = { roundPot, shortPot };
            var occupied = new List<Vector3> { origin };
            foreach (PlantPotInteractable existing in Object.FindObjectsByType<PlantPotInteractable>(FindObjectsSortMode.None))
                occupied.Add(existing.transform.position);

            int placed = 0;
            for (int attempt = 0; attempt < 80 && placed < 4; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(5f, 14f);
                Vector3 flat = origin + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                Vector3 point = flat;
                if (Physics.Raycast(flat + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 8f))
                    point = hit.point;
                point.y = origin.y;

                bool crowded = false;
                foreach (Vector3 taken in occupied)
                {
                    if (Vector3.Distance(new Vector3(taken.x, 0f, taken.z), new Vector3(point.x, 0f, point.z)) < 3f)
                    {
                        crowded = true;
                        break;
                    }
                }
                if (crowded) continue;

                GameObject pot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                pot.name = $"PlantPot_{placed + 1}";
                pot.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                ReplacePotMesh(pot.transform, potModels[placed % potModels.Length]);
                Undo.RegisterCreatedObjectUndo(pot, "Rải chậu");
                occupied.Add(point);
                placed++;
            }

            if (placed > 0)
                EditorSceneManager.MarkSceneDirty(example.scene);
            Debug.Log($"[Plant] Đã rải {placed} chậu quanh example. Không dùng chậu dài Pot_3. ExamplePlantPot giữ nguyên.");
        }

        private static void ReplacePotMesh(Transform potRoot, GameObject potModel)
        {
            Transform oldPot = potRoot.Find("Pot");
            if (oldPot != null)
                Object.DestroyImmediate(oldPot.gameObject);
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(potModel, potRoot);
            visual.name = "Pot";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.SetAsFirstSibling();
        }

        private static void CreateSeedPickup()
        {
            GameObject seedModel = AssetDatabase.LoadAssetAtPath<GameObject>(SeedMeshPath);
            GameObject root = new GameObject("ExampleSeedPickup");
            root.AddComponent<BoxCollider>().size = new Vector3(0.4f, 0.25f, 0.4f);
            root.GetComponent<BoxCollider>().center = new Vector3(0f, 0.12f, 0f);
            var pickup = root.AddComponent<Outbreak.Interaction.ItemPickupInteractable>();
            root.AddComponent<Fusion.NetworkObject>();
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(seedModel, root.transform);
            visual.transform.localScale = Vector3.one * 0.4f;
            SerializedObject serialized = new SerializedObject(pickup);
            serialized.FindProperty("itemId").stringValue = PlantPotInteractable.SeedItemId;
            serialized.FindProperty("itemName").stringValue = "Hạt giống";
            serialized.FindProperty("amount").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefab/Crafting/ExampleSeedPickup.prefab");
            Object.DestroyImmediate(root);
        }

        private static void CreateStage(Transform parent, string name, GameObject model, Vector3 position, float scale)
        {
            GameObject stage = new GameObject(name);
            stage.transform.SetParent(parent, false);
            stage.transform.localPosition = position;
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model, stage.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one * scale;
            stage.SetActive(false);
        }

        private static void Assign(SerializedObject serialized, string propertyName, Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null) property.objectReferenceValue = value;
        }
    }
}
