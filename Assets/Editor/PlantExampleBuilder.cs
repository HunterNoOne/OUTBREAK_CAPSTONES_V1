using Outbreak.Crafting;
using Outbreak.Inventory;
using UnityEditor;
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

        [MenuItem("OUTBREAK/Plant/Create Example Pot")]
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
