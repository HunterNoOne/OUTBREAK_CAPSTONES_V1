using System;
using System.Collections.Generic;
using UnityEngine;
using Outbreak.Game;
using Fusion;

namespace Outbreak.DrainCleanTask
{
    /// <summary>
    /// Quản lý việc lựa chọn ngẫu nhiên 1 trong các LAB3_Drain trong mỗi trận đấu:
    ///   - Danh sách drainElements / drainGameObjects: Cho phép kéo các LAB3_Drain vào (Tạo elements trong Inspector).
    ///   - Khi bắt đầu trận: 100% chọn ngẫu nhiên 1 cống để kích hoạt nhiệm vụ.
    ///   - Đảm bảo đổi cống khác khi sang trận mới, không lặp lại vị trí cũ.
    ///   - Đồng bộ hoàn hảo qua mạng (sử dụng Session Seed của Fusion khi nối mạng)
    ///     đảm bảo Host và mọi Client luôn thống nhất 100% vị trí cống mà không gây lỗi Network.
    /// </summary>
    public class DrainCleanTaskManager : MonoBehaviour
    {
        public static DrainCleanTaskManager Instance { get; private set; }

        [Header("Drain Elements List")]
        [Tooltip("Kéo các LAB3_Drain (hoặc GameObject chứa DrainInteraction) vào danh sách này (Tạo elements)")]
        [SerializeField] private List<DrainInteraction> drainElements = new List<DrainInteraction>();

        [Tooltip("Hoặc kéo trực tiếp các GameObject LAB3_Drain vào đây nếu muốn")]
        [SerializeField] private List<GameObject> drainGameObjects = new List<GameObject>();

        [Header("Task Object (Tùy chọn)")]
        [Tooltip("GameTaskObject đại diện cho nhiệm vụ Dọn Cống Thoát Khí nếu gắn trên Manager này")]
        [SerializeField] private GameTaskObject taskObject;

        [Header("Debug Info")]
        [SerializeField] private int activeDrainIndex = -1;
        [SerializeField] private DrainInteraction currentActiveDrain;
        [SerializeField] private bool isTaskCompleted = false;

        private const string PREF_KEY_LAST_DRAIN = "DrainCleanTask_LastSelectedDrainIndex";

        public int ActiveDrainIndex => activeDrainIndex;
        public DrainInteraction CurrentActiveDrain => currentActiveDrain;
        public GameTaskObject TaskObject => taskObject;
        public bool IsTaskCompleted => isTaskCompleted || (currentActiveDrain != null && currentActiveDrain.IsTaskDone) || (taskObject != null && taskObject.IsCompleted);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (taskObject == null)
            {
                taskObject = GetComponent<GameTaskObject>();
            }
        }

        private void Start()
        {
            InitializeDrainSelection();
        }

        /// <summary>
        /// Khởi tạo và chọn 1 trong các cống 100% ngẫu nhiên, đổi khác trận trước (không lặp lại).
        /// </summary>
        public void InitializeDrainSelection()
        {
            // 1. Chuyển đổi từ drainGameObjects sang drainElements nếu người dùng kéo GameObject
            if (drainGameObjects != null && drainGameObjects.Count > 0)
            {
                foreach (var go in drainGameObjects)
                {
                    if (go == null) continue;
                    var inter = go.GetComponent<DrainInteraction>();
                    if (inter == null)
                    {
                        inter = go.AddComponent<DrainInteraction>();
                    }
                    if (!drainElements.Contains(inter))
                    {
                        drainElements.Add(inter);
                    }
                }
            }

            // 2. Tự động tìm kiếm nếu Inspector chưa kéo elements
            if (drainElements == null || drainElements.Count == 0)
            {
                DrainInteraction[] foundInScene = FindObjectsByType<DrainInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                drainElements = new List<DrainInteraction>(foundInScene);
            }

            // Nếu vẫn rỗng, tự động quét các GameObject có tên chứa "Drain" trong scene
            if (drainElements.Count == 0)
            {
                GameObject[] allGos = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var go in allGos)
                {
                    if (go.name.StartsWith("LAB3_Drain", StringComparison.OrdinalIgnoreCase))
                    {
                        var inter = go.GetComponent<DrainInteraction>();
                        if (inter == null) inter = go.AddComponent<DrainInteraction>();
                        drainElements.Add(inter);
                    }
                }
            }

            // Lọc bỏ các phần tử null
            drainElements.RemoveAll(item => item == null);

            if (drainElements.Count == 0)
            {
                Debug.LogWarning("[DrainCleanTaskManager] Không tìm thấy bất kỳ LAB3_Drain nào trong scene hoặc drainElements!");
                return;
            }

            int count = drainElements.Count;
            int lastIndex = PlayerPrefs.GetInt(PREF_KEY_LAST_DRAIN, -1);
            int selectedIndex = 0;

            // 3. Kiểm tra xem có đang chạy trong Fusion Network hay không
            NetworkRunner runner = FindFirstObjectByType<NetworkRunner>();
            if (runner != null && runner.SessionInfo.IsValid && !string.IsNullOrEmpty(runner.SessionInfo.Name))
            {
                // Sử dụng Session Name làm Seed ngẫu nhiên -> Host và mọi Client 100% ra cùng 1 kết quả
                int sessionSeed = runner.SessionInfo.Name.GetHashCode();
                System.Random seededRng = new System.Random(sessionSeed);
                selectedIndex = seededRng.Next(0, count);
                Debug.Log($"[DrainCleanTaskManager] [Network] Đồng bộ cống theo Session Name: {runner.SessionInfo.Name} -> Chọn index: {selectedIndex}");
            }
            else
            {
                // Chế độ Offline / Test trong Play mode:
                // Chọn ngẫu nhiên 1 trong các cống, không lặp lại cống của trận trước
                if (count > 1)
                {
                    List<int> validCandidates = new List<int>();
                    for (int i = 0; i < count; i++)
                    {
                        if (i != lastIndex && drainElements[i] != null)
                        {
                            validCandidates.Add(i);
                        }
                    }

                    if (validCandidates.Count > 0)
                    {
                        int randPick = UnityEngine.Random.Range(0, validCandidates.Count);
                        selectedIndex = validCandidates[randPick];
                    }
                    else
                    {
                        selectedIndex = UnityEngine.Random.Range(0, count);
                    }
                }
                else
                {
                    selectedIndex = 0;
                }

                // Lưu lại cho trận kế tiếp để không bị lặp lại
                PlayerPrefs.SetInt(PREF_KEY_LAST_DRAIN, selectedIndex);
                PlayerPrefs.Save();
                Debug.Log($"[DrainCleanTaskManager] [PlayMode] Đã chọn ngẫu nhiên cống index: {selectedIndex} (khác trận trước: {lastIndex}).");
            }

            activeDrainIndex = selectedIndex;

            // 4. Kích hoạt cống được chọn và vô hiệu hóa tất cả cống còn lại
            for (int i = 0; i < count; i++)
            {
                if (drainElements[i] == null) continue;

                if (i == selectedIndex)
                {
                    drainElements[i].SetDrainActive(true);
                    currentActiveDrain = drainElements[i];
                    Debug.Log($"[DrainCleanTaskManager] >>> CỐNG ĐƯỢC KÍCH HOẠT: {drainElements[i].gameObject.name} (100% hiện [E] Dọn cống thoát khí) <<<");
                }
                else
                {
                    drainElements[i].SetDrainActive(false);
                }
            }

            // Kích hoạt taskObject nếu có
            if (taskObject == null && currentActiveDrain != null)
            {
                taskObject = currentActiveDrain.GetComponent<GameTaskObject>();
            }

            if (taskObject != null)
            {
                taskObject.Activate();
            }
        }

        /// <summary>
        /// Báo cáo hoàn thành nhiệm vụ Dọn cống thoát khí:
        /// Tăng tiến độ 0/3 thành 1/3 và đánh dấu hoàn thành trên TaskListUI.
        /// </summary>
        public void ReportDrainTaskComplete()
        {
            isTaskCompleted = true;
            GameTaskObject target = taskObject;
            if (target == null && currentActiveDrain != null)
            {
                target = currentActiveDrain.GetComponent<GameTaskObject>();
            }

            if (target != null)
            {
                // Chỉ gọi ReportComplete() - hàm này đã tự gọi TaskManager.CompleteTask bên trong
                // KHÔNG gọi TaskManager.CompleteTask thêm lần nữa (gây ra +2 thay vì +1)
                target.Activate();
                target.ReportComplete();
            }
            else
            {
                // Fallback khi không tìm được GameTaskObject: chỉ gọi 1 lần
                if (TaskManager.Instance != null)
                {
                    TaskManager.Instance.CompleteTask(1);
                }
            }

            Debug.Log("[DrainCleanTaskManager] Đã hoàn thành nhiệm vụ Dọn cống thoát khí! Tiến độ tăng đúng +1.");
        }

        /// <summary>
        /// Đổi cống khác ngẫu nhiên (dùng khi restart trận hoặc debug).
        /// </summary>
        public void RerollDrain()
        {
            InitializeDrainSelection();
        }
    }
}
