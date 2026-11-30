using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Outbreak.Game;
using Fusion;

namespace Outbreak.CameraRepairTask
{
    [System.Serializable]
    public class CameraTVMapping
    {
        [Tooltip("Tên chính xác của Camera GameObject trong Hierarchy")]
        public string cameraName;

        [Tooltip("Tên của Render Texture trên TV_RawImage (ví dụ: RT_WorldTV_CAM 02)")]
        public string targetTextureName;

        [Tooltip("GameObject Camera trong Scene (để trống script sẽ tự tìm theo cameraName)")]
        public GameObject cameraObject;

        [Tooltip("TV_RawImage tương ứng (để trống script sẽ tự tìm theo targetTextureName)")]
        public RawImage tvRawImage;

        [HideInInspector]
        public CameraRepairInteraction repairInteraction;
    }

    /// <summary>
    /// Quản lý nhiệm vụ Sửa Camera (Role Survivor, DCA):
    /// - Chỉ quản lý 6 Camera được chỉ định (STORAGE, GEN_AUX, MEDICAL, SECRET_LAB, BIOLOGY, POI_ALPHA).
    /// - Khi bắt đầu game: 1 trong 6 Camera bị chọn làm camera hỏng, TV_RawImage tương ứng bị TẮT.
    /// - Khi hoàn thành nhiệm vụ: TV_RawImage bị tắt sẽ BẬT trở lại.
    /// - Đồng bộ hoàn hảo qua mạng (Session Seed + TaskManager OnTaskCompleted).
    /// </summary>
    public class CameraRepairTaskManager : MonoBehaviour
    {
        public static CameraRepairTaskManager Instance { get; private set; }

        /// <summary>
        /// Sự kiện bắn ra khi camera được sửa xong để SecurityCameraManager hoặc hệ thống khác refresh UI
        /// </summary>
        public static event Action OnCameraRepairedEvent;

        [Header("Danh Sách 6 Camera & TV Feed")]
        [SerializeField] private List<CameraTVMapping> cameraList = new List<CameraTVMapping>();

        [Header("Task Object")]
        [Tooltip("GameTaskObject đại diện cho nhiệm vụ Sửa Camera")]
        [SerializeField] private GameTaskObject taskObject;

        [Header("Debug Info")]
        [SerializeField] private int brokenCameraIndex = -1;
        [SerializeField] private bool isTaskCompleted = false;

        public int BrokenCameraIndex => brokenCameraIndex;
        public bool IsTaskCompleted => isTaskCompleted;
        public GameTaskObject TaskObject => taskObject;

        /// <summary>
        /// Lấy Transform của Camera đang bị hỏng trong ván đấu này
        /// </summary>
        public Transform GetBrokenCameraTransform()
        {
            if (cameraList != null && brokenCameraIndex >= 0 && brokenCameraIndex < cameraList.Count)
            {
                var entry = cameraList[brokenCameraIndex];
                if (entry != null && entry.cameraObject != null)
                {
                    return entry.cameraObject.transform;
                }
            }
            return null;
        }

        /// <summary>
        /// Lấy vị trí thế giới 3D chính xác của Camera đang bị hỏng
        /// </summary>
        public Vector3 GetBrokenCameraPosition()
        {
            Transform t = GetBrokenCameraTransform();
            return t != null ? t.position : transform.position;
        }

        /// <summary>
        /// Lấy tên camera đang bị hỏng
        /// </summary>
        public string GetBrokenCameraName()
        {
            if (cameraList != null && brokenCameraIndex >= 0 && brokenCameraIndex < cameraList.Count)
            {
                return cameraList[brokenCameraIndex].cameraName;
            }
            return "";
        }

        public static string GetFriendlyCameraLocation(string camName)
        {
            if (string.IsNullOrEmpty(camName)) return "Area";
            if (camName.Contains("STORAGE")) return "Kho";
            if (camName.Contains("GEN_AUX")) return "Aux Generator";
            if (camName.Contains("MEDICAL")) return "Medical";
            if (camName.Contains("SECRET_LAB")) return "Secret Lab";
            if (camName.Contains("BIOLOGY")) return "Biology";
            if (camName.Contains("POI_ALPHA")) return "Khu Alpha";
            return camName;
        }

        private const string PREF_KEY_LAST_BROKEN_CAM = "CameraRepairTask_LastBrokenCamIndex";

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

            EnsureDefaultCameraList();
        }

        private void OnEnable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompletedNetwork;
            }
        }

        private void OnDisable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompletedNetwork;
            }
        }

        private void Start()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompletedNetwork;
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompletedNetwork;
            }

            ResolveSceneReferences();
            InitializeBrokenCamera();
        }

        /// <summary>
        /// Khởi tạo 6 Camera và Texture TV mặc định theo yêu cầu chính xác 100%
        /// </summary>
        private void EnsureDefaultCameraList()
        {
            if (cameraList == null || cameraList.Count == 0 || string.IsNullOrEmpty(cameraList[0].cameraName))
            {
                cameraList = new List<CameraTVMapping>
                {
                    new CameraTVMapping { cameraName = "LAB3_CCTV_STORAGE.001",    targetTextureName = "RT_WorldTV_CAM 02" },
                    new CameraTVMapping { cameraName = "LAB3_CCTV_GEN_AUX.001",    targetTextureName = "RT_WorldTV_CAM 04" },
                    new CameraTVMapping { cameraName = "LAB3_CCTV_MEDICAL.001",    targetTextureName = "RT_WorldTV_CAM 06" },
                    new CameraTVMapping { cameraName = "LAB3_CCTV_SECRET_LAB.001", targetTextureName = "RT_WorldTV_CAM 07" },
                    new CameraTVMapping { cameraName = "LAB3_CCTV_BIOLOGY.001",    targetTextureName = "RT_WorldTV_CAM 08" },
                    new CameraTVMapping { cameraName = "LAB3_CCTV_POI_ALPHA.001",  targetTextureName = "RT_WorldTV_CAM 10" }
                };
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Tự Động Điền & Tìm Kiếm 6 Camera")]
        public void AutoFillAndFind6Cameras()
        {
            cameraList = new List<CameraTVMapping>
            {
                new CameraTVMapping { cameraName = "LAB3_CCTV_STORAGE.001",    targetTextureName = "RT_WorldTV_CAM 02" },
                new CameraTVMapping { cameraName = "LAB3_CCTV_GEN_AUX.001",    targetTextureName = "RT_WorldTV_CAM 04" },
                new CameraTVMapping { cameraName = "LAB3_CCTV_MEDICAL.001",    targetTextureName = "RT_WorldTV_CAM 06" },
                new CameraTVMapping { cameraName = "LAB3_CCTV_SECRET_LAB.001", targetTextureName = "RT_WorldTV_CAM 07" },
                new CameraTVMapping { cameraName = "LAB3_CCTV_BIOLOGY.001",    targetTextureName = "RT_WorldTV_CAM 08" },
                new CameraTVMapping { cameraName = "LAB3_CCTV_POI_ALPHA.001",  targetTextureName = "RT_WorldTV_CAM 10" }
            };
            ResolveSceneReferences();
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[CameraRepairTaskManager] Đã tự động điền và kết nối thành công 6 Camera & TV_RawImage!");
        }

        private void Reset()
        {
            AutoFillAndFind6Cameras();
        }
#endif

        /// <summary>
        /// Tự động tìm Camera GameObject và TV_RawImage trên Scene nếu chưa kéo vào Inspector
        /// </summary>
        public void ResolveSceneReferences()
        {
            // 1. Quét tìm tất cả RawImage trong scene (đặc biệt dưới LAB3_Wall_276.001)
            RawImage[] allRawImages = FindObjectsByType<RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < cameraList.Count; i++)
            {
                var entry = cameraList[i];

                // Tìm Camera Object
                if (entry.cameraObject == null)
                {
                    GameObject foundCam = GameObject.Find(entry.cameraName);
                    if (foundCam != null) entry.cameraObject = foundCam;
                }

                // Tìm TV_RawImage theo tên Render Texture
                if (entry.tvRawImage == null && allRawImages != null)
                {
                    foreach (var rawImg in allRawImages)
                    {
                        if (rawImg != null && rawImg.texture != null)
                        {
                            if (rawImg.texture.name.Equals(entry.targetTextureName, StringComparison.OrdinalIgnoreCase)
                                || rawImg.texture.name.Contains(entry.targetTextureName))
                            {
                                entry.tvRawImage = rawImg;
                                break;
                            }
                        }
                    }
                }

                // Gắn và cấu hình CameraRepairInteraction lên Camera
                if (entry.cameraObject != null)
                {
                    // Model camera trong map có mesh nhưng nhiều cái không có Collider.
                    // Trigger giúp người chơi ngắm trúng và tương tác để lau chất nhờn.
                    // Dùng chung helper: model scale ~200 nên bán kính phải quy đổi ra mét thật.
                    if (entry.cameraObject.GetComponent<Collider>() == null)
                        global::SecurityCameraManager.AddAimTarget(entry.cameraObject.transform);
                    entry.repairInteraction = entry.cameraObject.GetComponent<CameraRepairInteraction>();
                    if (entry.repairInteraction == null)
                    {
                        entry.repairInteraction = entry.cameraObject.AddComponent<CameraRepairInteraction>();
                    }
                    entry.repairInteraction.Configure(i, entry.cameraName, this);
                }
            }
        }

        /// <summary>
        /// Lựa chọn 1 trong 6 Camera để làm camera hỏng. Đồng bộ qua mạng bằng Session Seed của Fusion.
        /// </summary>
        public void InitializeBrokenCamera()
        {
            if (cameraList == null || cameraList.Count == 0) return;

            int count = cameraList.Count;
            int selectedIndex = 0;

            NetworkRunner runner = FindFirstObjectByType<NetworkRunner>();
            if (runner != null && runner.SessionInfo.IsValid && !string.IsNullOrEmpty(runner.SessionInfo.Name))
            {
                // Sử dụng Session Name Seed để Host và tất cả Client ra cùng 1 camera hỏng
                int sessionSeed = runner.SessionInfo.Name.GetHashCode() + 2026;
                System.Random rng = new System.Random(sessionSeed);
                selectedIndex = rng.Next(0, count);
                Debug.Log($"[CameraRepairTaskManager] [Network] Đồng bộ Camera hỏng theo Session Seed -> Chọn: {cameraList[selectedIndex].cameraName} (index: {selectedIndex})");
            }
            else
            {
                // Test Offline / Play mode: Random không trùng ván trước
                int lastIndex = PlayerPrefs.GetInt(PREF_KEY_LAST_BROKEN_CAM, -1);
                if (count > 1)
                {
                    List<int> valid = new List<int>();
                    for (int i = 0; i < count; i++)
                    {
                        if (i != lastIndex) valid.Add(i);
                    }
                    selectedIndex = valid[UnityEngine.Random.Range(0, valid.Count)];
                }
                else
                {
                    selectedIndex = 0;
                }

                PlayerPrefs.SetInt(PREF_KEY_LAST_BROKEN_CAM, selectedIndex);
                PlayerPrefs.Save();
                Debug.Log($"[CameraRepairTaskManager] [Offline] Chọn camera hỏng index: {selectedIndex} ({cameraList[selectedIndex].cameraName})");
            }

            brokenCameraIndex = selectedIndex;
            isTaskCompleted = false;

            // Áp dụng trạng thái cho 6 camera:
            for (int i = 0; i < count; i++)
            {
                var entry = cameraList[i];
                bool isBroken = (i == brokenCameraIndex);

                // TV_RawImage: Tắt cái bị hỏng, bật 5 cái còn lại
                if (entry.tvRawImage != null)
                {
                    entry.tvRawImage.gameObject.SetActive(!isBroken);
                    entry.tvRawImage.enabled = !isBroken;
                }

                // Camera interaction
                if (entry.repairInteraction != null)
                {
                    entry.repairInteraction.SetBrokenState(isBroken);
                }
            }

            // Kích hoạt GameTaskObject để hiển thị trên TaskListUI và cập nhật tên phòng
            if (taskObject != null)
            {
                if (brokenCameraIndex >= 0 && brokenCameraIndex < cameraList.Count)
                {
                    string loc = GetFriendlyCameraLocation(cameraList[brokenCameraIndex].cameraName);
                    taskObject.displayName = $"Repair Camera ({loc})";
                }
                taskObject.Activate();
            }
        }

        /// <summary>
        /// Gọi khi người chơi hoàn thành giữ E 8s sửa camera
        /// </summary>
        public void CompleteCameraRepair()
        {
            if (isTaskCompleted) return;

            Debug.Log("[CameraRepairTaskManager] Hoàn thành sửa camera! Đang báo cáo cho TaskManager...");

            // Báo cáo hoàn thành cho GameTaskObject
            if (taskObject != null)
            {
                taskObject.Activate();
                taskObject.ReportComplete();
            }
            else if (TaskManager.Instance != null)
            {
                TaskManager.Instance.CompleteTask(1);
            }

            // Bật lại TV_RawImage và cập nhật camera cục bộ
            OnCameraRepaired(brokenCameraIndex);
        }

        /// <summary>
        /// Xử lý sự kiện hoàn thành nhận từ mạng (Host / các Client khác)
        /// </summary>
        private void HandleTaskCompletedNetwork(GameTaskObject completedTask)
        {
            if (completedTask == null) return;

            // Nếu đúng task sửa camera hoàn thành
            if (completedTask == taskObject || completedTask.displayName.IndexOf("Camera", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                OnCameraRepaired(brokenCameraIndex);
            }
        }

        /// <summary>
        /// Bật lại TV_RawImage bị tắt và đánh dấu camera đã được sửa
        /// </summary>
        public void OnCameraRepaired(int index)
        {
            if (index < 0 || index >= cameraList.Count) return;

            isTaskCompleted = true;
            if (taskObject != null)
            {
                taskObject.MarkComplete();
            }
            var entry = cameraList[index];

            // Bật lại TV_RawImage đang tắt
            if (entry.tvRawImage != null)
            {
                entry.tvRawImage.gameObject.SetActive(true);
                entry.tvRawImage.enabled = true;
                Debug.Log($"[CameraRepairTaskManager] >>> ĐÃ BẬT TRỞ LẠI TV_RawImage: {entry.targetTextureName} ({entry.cameraName})! <<<");
            }

            if (entry.repairInteraction != null)
            {
                entry.repairInteraction.MarkRepaired();
            }

            // Kích hoạt sự kiện toàn cục để CCTV_Canvas / DCA Tablet refresh realtime
            OnCameraRepairedEvent?.Invoke();
        }

        /// <summary>
        /// Kiểm tra xem camera có tên/mã tương ứng có đang bị hỏng không.
        /// Tự động xử lý chuẩn hóa tiền tố như LAB3_CAM_CCTV_ vs LAB3_CCTV_ và so khớp theo từ khóa phòng.
        /// </summary>
        public bool IsCameraBroken(string camIdentifier)
        {
            if (isTaskCompleted) return false;
            if (brokenCameraIndex < 0 || brokenCameraIndex >= cameraList.Count) return false;
            if (string.IsNullOrEmpty(camIdentifier)) return false;

            var brokenEntry = cameraList[brokenCameraIndex];
            string brokenName = brokenEntry.cameraName;
            if (string.IsNullOrEmpty(brokenName)) return false;

            // 1. So khớp trực tiếp tên GameObject
            if (camIdentifier.Equals(brokenName, StringComparison.OrdinalIgnoreCase))
                return true;

            // 2. Chuẩn hóa loại bỏ _CAM_ (ví dụ LAB3_CAM_CCTV_ vs LAB3_CCTV_)
            string normInput = camIdentifier.Replace("_CAM_", "_");
            string normBroken = brokenName.Replace("_CAM_", "_");
            if (normInput.Equals(normBroken, StringComparison.OrdinalIgnoreCase))
                return true;

            // 3. So khớp theo Render Texture name nếu có (ví dụ RT_WorldTV_CAM 06)
            if (!string.IsNullOrEmpty(brokenEntry.targetTextureName) &&
                camIdentifier.IndexOf(brokenEntry.targetTextureName, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // 4. So khớp theo từ khóa phòng đặc trưng
            string[] roomKeywords = { "STORAGE", "GEN_AUX", "MEDICAL", "SECRET_LAB", "BIOLOGY", "POI_ALPHA" };
            foreach (var kw in roomKeywords)
            {
                if (camIdentifier.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    brokenName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Kiểm tra SecurityCameraPoint có đang bị hỏng không
        /// </summary>
        public bool IsCameraBroken(global::SecurityCameraPoint camPoint)
        {
            if (camPoint == null) return false;
            if (isTaskCompleted) return false;

            // Kiểm tra tên GameObject
            if (IsCameraBroken(camPoint.gameObject.name)) return true;

            // Kiểm tra targetTexture của worldTVTarget nếu có
            if (camPoint.worldTVTarget != null && camPoint.worldTVTarget.texture != null)
            {
                if (IsCameraBroken(camPoint.worldTVTarget.texture.name)) return true;
            }

            return false;
        }
    }
}
