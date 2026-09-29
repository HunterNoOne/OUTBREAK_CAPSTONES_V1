using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Interaction;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Hiển thị và theo dõi Trạng Thái Máy Móc (6 Máy Phát Điện Generators) trong DCA Dashboard.
    /// Tự động liên kết với GameObject "Generators" và các đối tượng GEN_1 đến GEN_6
    /// (chứa Body và WarningLight_Red như thiết kế trong Hierarchy).
    /// </summary>
    public class DCAGeneratorStatusUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Container chứa danh sách 6 item máy phát điện (Vertical Layout Group)")]
        [SerializeField] private Transform generatorListContainer;

        [Tooltip("Prefab của 1 dòng hiển thị trạng thái máy phát điện")]
        [SerializeField] private GameObject generatorItemPrefab;

        [Header("Summary Info")]
        [SerializeField] private TextMeshProUGUI textSummaryCount; // VD: 2/6 Máy đã sửa

        private class GeneratorItemView
        {
            public string genName;
            public GeneratorInteractable interactable;
            public Transform warningLightTransform;
            public TextMeshProUGUI txtName;
            public TextMeshProUGUI txtProgress;
            public TextMeshProUGUI txtState;
            public Image imgIndicatorLight;
            public Slider sliderProgress;
        }

        private List<GeneratorItemView> itemViews = new List<GeneratorItemView>();

        private void Start()
        {
            InitializeGenerators();
        }

        private void OnEnable()
        {
            UpdateAllGeneratorsUI();
        }

        private void Update()
        {
            // Nếu chưa tìm thấy máy nào (do Fusion chưa spawn kịp), thử lại
            if (itemViews.Count == 0)
            {
                InitializeGenerators();
                return;
            }
            // Cập nhật thông số tiến độ theo thời gian thực
            UpdateAllGeneratorsUI();
        }

        /// <summary>
        /// Tìm kiếm GameObject "Generators" cha và 6 máy con GEN_1..6 để hiển thị lên giao diện.
        /// </summary>
        public void InitializeGenerators()
        {
            itemViews.Clear();

            // Xóa các item cũ trong container nếu có
            if (generatorListContainer != null)
            {
                foreach (Transform child in generatorListContainer)
                {
                    Destroy(child.gameObject);
                }
            }

            // 1. Tìm GameObject cha "Generators"
            GameObject generatorsParent = GameObject.Find("Generators");
            Transform[] genTransforms = null;

            if (generatorsParent != null)
            {
                int count = generatorsParent.transform.childCount;
                genTransforms = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    genTransforms[i] = generatorsParent.transform.GetChild(i);
                }
            }
            else
            {
                // Fallback: Tìm tất cả GeneratorInteractable trong Scene
                var foundInteractables = FindObjectsByType<GeneratorInteractable>(FindObjectsSortMode.None);
                if (foundInteractables != null && foundInteractables.Length > 0)
                {
                    genTransforms = new Transform[foundInteractables.Length];
                    for (int i = 0; i < foundInteractables.Length; i++)
                    {
                        genTransforms[i] = foundInteractables[i].transform;
                    }
                }
            }

            if (genTransforms == null || genTransforms.Length == 0)
            {
                Debug.LogWarning("[DCAGeneratorStatusUI] Không tìm thấy Generators trong Scene!");
                return;
            }

            // 2. Tạo UI Item cho từng máy phát điện
            for (int i = 0; i < genTransforms.Length; i++)
            {
                Transform genT = genTransforms[i];
                if (genT == null) continue;

                GeneratorInteractable gi = genT.GetComponent<GeneratorInteractable>();
                if (gi == null) gi = genT.GetComponentInChildren<GeneratorInteractable>();

                Transform lightT = genT.Find("WarningLight_Red");

                var view = new GeneratorItemView
                {
                    genName = genT.name,
                    interactable = gi,
                    warningLightTransform = lightT
                };

                if (generatorListContainer != null && generatorItemPrefab != null)
                {
                    GameObject itemObj = Instantiate(generatorItemPrefab, generatorListContainer);
                    itemObj.SetActive(true);

                    view.txtName = itemObj.transform.Find("Text_Name")?.GetComponent<TextMeshProUGUI>();
                    view.txtProgress = itemObj.transform.Find("Text_Progress")?.GetComponent<TextMeshProUGUI>();
                    view.txtState = itemObj.transform.Find("Text_State")?.GetComponent<TextMeshProUGUI>();
                    view.imgIndicatorLight = itemObj.transform.Find("Image_Indicator")?.GetComponent<Image>();
                    view.sliderProgress = itemObj.GetComponentInChildren<Slider>();

                    if (view.txtName != null)
                    {
                        view.txtName.text = FormatGenName(genT.name);
                    }
                }

                // Luôn thêm vào danh sách để đếm đúng tổng số máy kể cả khi không có prefab
                itemViews.Add(view);
            }

            UpdateAllGeneratorsUI();
        }

        private void UpdateAllGeneratorsUI()
        {
            int repairedCount = 0;
            int total = itemViews.Count;

            for (int i = 0; i < itemViews.Count; i++)
            {
                var view = itemViews[i];
                if (view == null) continue;

                float progressPercent = 0f;
                bool isRepaired = false;

                if (view.interactable != null)
                {
                    isRepaired = view.interactable.IsRepaired;
                    float currentProg = view.interactable.RepairProgress;
                    float repairMax = view.interactable.TotalRepairTime;
                    progressPercent = (repairMax > 0f) ? Mathf.Clamp01(currentProg / repairMax) : 0f;
                }

                if (isRepaired)
                {
                    repairedCount++;
                    if (view.txtState != null) view.txtState.text = "<color=#2ECC71>HOẠT ĐỘNG (100%)</color>";
                    if (view.txtProgress != null) view.txtProgress.text = "100%";
                    if (view.sliderProgress != null) view.sliderProgress.value = 1f;
                    if (view.imgIndicatorLight != null) view.imgIndicatorLight.color = new Color(0.18f, 0.8f, 0.44f); // Xanh lá
                }
                else
                {
                    int pct = Mathf.RoundToInt(progressPercent * 100f);
                    if (view.sliderProgress != null) view.sliderProgress.value = progressPercent;
                    if (view.txtProgress != null) view.txtProgress.text = $"{pct}%";

                    if (progressPercent > 0.01f)
                    {
                        if (view.txtState != null) view.txtState.text = "<color=#F39C12>ĐANG SỬA CHỮA</color>";
                        if (view.imgIndicatorLight != null) view.imgIndicatorLight.color = new Color(0.95f, 0.61f, 0.07f); // Vàng
                    }
                    else
                    {
                        if (view.txtState != null) view.txtState.text = "<color=#E74C3C>CHƯA SỬA (NGẮT ĐIỆN)</color>";
                        if (view.imgIndicatorLight != null) view.imgIndicatorLight.color = new Color(0.9f, 0.2f, 0.2f); // Đỏ cảnh báo (như WarningLight_Red)
                    }
                }
            }

            if (textSummaryCount != null)
            {
                textSummaryCount.text = $"MÁY PHÁT ĐIỆN HOÀN THÀNH: {repairedCount} / {total}";
            }
        }

        private string FormatGenName(string rawName)
        {
            // Xử lý tên dạng "GEN_1_ICU_Ward" hoặc "May phat so 1" / "May phat dien so 2"
            if (rawName.StartsWith("GEN_", System.StringComparison.OrdinalIgnoreCase))
            {
                string clean = rawName.Replace("GEN_", "MÁY ").Replace("_", " ").ToUpper();
                return clean;
            }
            // Tên tiếng Việt như "May phat so 1", "May phat dien so 2" -> giữ nguyên và viết hoa
            return rawName.ToUpper();
        }
    }
}
