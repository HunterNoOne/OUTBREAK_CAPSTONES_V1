using System.Collections;
using UnityEngine;
using TMPro;

public class GlitchyLEDScroller : MonoBehaviour
{
    [Header("Cấu hình Chữ Chạy")]
    [Tooltip("Tốc độ cuộn chữ")]
    public float scrollSpeed = 2f;
    [Tooltip("Tọa độ X bắt đầu và kết thúc cuộn")]
    public float startX = 2f;
    public float endX = -2f;

    [Header("Cấu hình Màu & Phát sáng")]
    public Color normalColor = new Color(1f, 0.2f, 0f, 1f);       // Màu đỏ cam sáng lúc bình thường
    public Color dimColor = new Color(0.2f, 0.05f, 0.02f, 0.8f);   // Màu tối/yếu khi chập điện

    [Header("Cấu hình Chập Chờn")]
    [Range(0f, 1f)]
    public float glitchChance = 0.08f;     // Tỉ lệ xảy ra giật điện mỗi frame (8%)
    public float minGlitchDuration = 0.05f; // Thời gian giật tối thiểu
    public float maxGlitchDuration = 0.25f; // Thời gian giật tối đa

    private TMP_Text tmpText;
    private bool isGlitching = false;

    void Awake()
    {
        // TMP_Text tự động nhận diện cả TextMeshPro (3D) lẫn TextMeshProUGUI (UI)
        tmpText = GetComponent<TMP_Text>();
        if (tmpText != null)
        {
            tmpText.color = normalColor;
        }
    }

    void Update()
    {
        // 1. Logic cuộn chữ sang trái theo trục X cục bộ
        Vector3 pos = transform.localPosition;
        pos.x -= scrollSpeed * Time.deltaTime;

        if (pos.x <= endX)
        {
            pos.x = startX;
        }
        transform.localPosition = pos;

        // 2. Kích hoạt hiệu ứng chập điện ngẫu nhiên
        if (!isGlitching && Random.value < glitchChance)
        {
            StartCoroutine(ElectricFlickerRoutine());
        }
    }

    IEnumerator ElectricFlickerRoutine()
    {
        isGlitching = true;
        float duration = Random.Range(minGlitchDuration, maxGlitchDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float state = Random.value;
            if (state < 0.4f)
            {
                tmpText.color = Color.clear; // Tắt ngúm
            }
            else if (state < 0.7f)
            {
                tmpText.color = dimColor;    // Sụt áp, sáng yếu
            }
            else
            {
                tmpText.color = normalColor; // Sáng bừng trở lại
            }

            float flickerStep = Random.Range(0.02f, 0.06f);
            elapsed += flickerStep;
            yield return new WaitForSeconds(flickerStep);
        }

        tmpText.color = normalColor;
        isGlitching = false;
    }
}