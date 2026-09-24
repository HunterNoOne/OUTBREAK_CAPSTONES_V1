using System.Collections;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.Interaction.Implementations;
using Outbreak.Inventory;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Outbreak.Test
{
    /// <summary>
    /// Tự động sinh 3 mô hình đồng đội giả lập (Test Dummies) ngay trước mặt người chơi khi vào trận:
    /// - Dummy 1: Đồng đội Gục ngã (Incapacitated) -> Test tiêm Vaccine hồi sinh (2s) hoặc sơ cứu (5s).
    /// - Dummy 2: Đồng đội Nhiễm virus Tê Liệt (Paralysis) -> Test tiêm Vaccine giải độc (1.5s).
    /// - Dummy 3: Đồng đội Bị thương & Chảy máu (Bleeding) -> Test dùng Medkit băng bó (2.5s).
    /// Đồng thời rải thêm các vật phẩm Medkit, Vaccine, Adrenaline dưới đất để người chơi nhặt test liên tục.
    /// </summary>
    public class TestTeammateSpawner : MonoBehaviour
    {
        public static TestTeammateSpawner Instance { get; private set; }

        [Header("Spawn Settings")]
        [SerializeField] private bool autoSpawnOnStart = true;
        [SerializeField] private float distanceFromPlayer = 4.0f;
        [SerializeField] private bool spawnTestItemsOnGround = true;

        private bool _hasSpawned = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (autoSpawnOnStart)
            {
                StartCoroutine(WaitAndSpawnDummies());
            }
        }

        private IEnumerator WaitAndSpawnDummies()
        {
            // Đợi 1.5s để người chơi và Fusion NetworkRunner khởi tạo hoàn chỉnh
            yield return new WaitForSeconds(1.5f);

            if (!_hasSpawned)
            {
                SpawnDummiesAroundPlayer();
            }
        }

        public void SpawnDummiesAroundPlayer()
        {
            if (_hasSpawned) return;

            // Tìm vị trí của Player
            PlayerController player = FindAnyObjectByType<PlayerController>();
            Vector3 centerPos = Vector3.zero;
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (player != null)
            {
                centerPos = player.transform.position;
                forward = player.transform.forward;
                right = player.transform.right;
            }

            Vector3 basePoint = centerPos + forward * distanceFromPlayer;

            // 1. Dummy 1: Đồng đội Gục Ngã (Incapacitated)
            Vector3 pos1 = basePoint - right * 2.5f;
            CreateDummyObject(pos1, Quaternion.identity, DummyScenario.Incapacitated, "Đồng Đội 1 (Gục Ngã)");

            // 2. Dummy 2: Đồng đội Nhiễm Bệnh Tê Liệt (Paralysis)
            Vector3 pos2 = basePoint;
            CreateDummyObject(pos2, Quaternion.identity, DummyScenario.Infected_Paralysis, "Đồng Đội 2 (Tê Liệt)");

            // 3. Dummy 3: Đồng đội Bị Thương Chảy Máu (Bleeding)
            Vector3 pos3 = basePoint + right * 2.5f;
            CreateDummyObject(pos3, Quaternion.identity, DummyScenario.Injured_Bleeding, "Đồng Đội 3 (Chảy Máu)");

            // 4. Rải vật phẩm tiếp tế dưới đất nếu bật
            if (spawnTestItemsOnGround)
            {
                SpawnTestItemsNearby(basePoint - forward * 1.5f);
            }

            _hasSpawned = true;
            Debug.Log("<color=#00FF88>[TestTeammateSpawner] Đã tạo thành công 3 Mô hình Đồng đội Test & Vật phẩm tiếp tế quanh người chơi!</color>");
        }

        public static GameObject CreateDummyObject(Vector3 position, Quaternion rotation, DummyScenario scenario, string name)
        {
            GameObject dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummy.name = $"Teammate_Dummy_{scenario}";
            dummy.transform.position = position;
            dummy.transform.rotation = rotation;
            dummy.tag = "Player";

            // Collider
            var col = dummy.GetComponent<CapsuleCollider>();
            if (col != null)
            {
                col.center = Vector3.zero;
                col.radius = 0.5f;
                col.height = 2.0f;
            }

            // Material
            var renderer = dummy.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                Material dummyMat = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit"));
                dummyMat.color = new Color(0.2f, 0.6f, 0.95f);
                renderer.material = dummyMat;
            }

            // Components đúng chuẩn Player
            var playerState = dummy.AddComponent<PlayerState>();
            var playerCtrl = dummy.AddComponent<PlayerController>();
            var rescueInteract = dummy.AddComponent<RescueInteractable>();
            var testDummy = dummy.AddComponent<TeammateTestDummy>();

            testDummy.SetupScenario(scenario, name);
            return dummy;
        }

        private void SpawnTestItemsNearby(Vector3 itemCenter)
        {
            SpawnItemPrefab("Assets/Prefab/Invertory/Medkit.prefab", itemCenter - Vector3.right * 1.2f);
            SpawnItemPrefab("Assets/Prefab/Invertory/Vaccine.prefab", itemCenter);
            SpawnItemPrefab("Assets/Prefab/Invertory/Adrenaline.prefab", itemCenter + Vector3.right * 1.2f);
        }

        private void SpawnItemPrefab(string prefabPath, Vector3 pos)
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                GameObject inst = Instantiate(prefab, pos + Vector3.up * 0.2f, Quaternion.identity);
                inst.name = prefab.name + "_TestSpawn";
            }
#endif
        }

#if UNITY_EDITOR
        // [MenuItem("OUTBREAK/Testing/Spawn 3 Teammate Dummies in Scene", false, 20)]
        public static void MenuSpawnDummies()
        {
            Vector3 center = Vector3.zero;
            Camera sceneCam = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
            if (sceneCam != null)
            {
                center = sceneCam.transform.position + sceneCam.transform.forward * 4.0f;
                center.y = 0f;
            }

            CreateDummyObject(center - Vector3.right * 2.5f, Quaternion.identity, DummyScenario.Incapacitated, "Đồng Đội 1 (Gục Ngã)");
            CreateDummyObject(center, Quaternion.identity, DummyScenario.Infected_Paralysis, "Đồng Đội 2 (Tê Liệt)");
            CreateDummyObject(center + Vector3.right * 2.5f, Quaternion.identity, DummyScenario.Injured_Bleeding, "Đồng Đội 3 (Chảy Máu)");

            Debug.Log("<color=#00FF88>[TestTeammateSpawner] Đã spawn 3 Teammate Dummies vào Scene hiện tại!</color>");
        }
#endif
    }
}
