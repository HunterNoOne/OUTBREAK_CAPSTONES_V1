using UnityEngine;
using UnityEngine.UI;
using Outbreak.Game;
using System.Collections;

namespace Outbreak.UI
{
    public class InfectedNoiseHUD : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Container (Panel) chứa các mũi tên chỉ hướng (nằm ở giữa màn hình)")]
        [SerializeField] private RectTransform indicatorContainer;
        [Tooltip("Prefab của mũi tên (Cần có RectTransform và Image mũi tên chỉ lên trên)")]
        [SerializeField] private GameObject indicatorPrefab;
        
        [Header("Settings")]
        [SerializeField] private float displayDuration = 3f;
        [SerializeField] private float indicatorRadius = 150f; // Khoảng cách từ tâm màn hình đến mũi tên

        private void OnEnable()
        {
            NoiseManager.OnNoiseReceived += HandleNoiseReceived;
        }

        private void OnDisable()
        {
            NoiseManager.OnNoiseReceived -= HandleNoiseReceived;
        }

        private void HandleNoiseReceived(NoiseEvent noiseEvent)
        {
            if (indicatorPrefab == null || indicatorContainer == null)
            {
                Debug.LogWarning("[InfectedNoiseHUD] Chưa gán Prefab hoặc Container trong Inspector!");
                return;
            }

            GameObject indicatorObj = Instantiate(indicatorPrefab, indicatorContainer);
            RectTransform indicatorRect = indicatorObj.GetComponent<RectTransform>();
            Image indicatorImage = indicatorObj.GetComponent<Image>();

            if (indicatorImage != null)
            {
                switch (noiseEvent.Type)
                {
                    case NoiseType.GeneratorRepairing:
                        indicatorImage.color = Color.yellow;
                        break;
                    case NoiseType.GeneratorFail:
                    case NoiseType.GeneratorComplete:
                        indicatorImage.color = Color.red;
                        break;
                    case NoiseType.DoorInteract:
                        indicatorImage.color = new Color(1f, 0.5f, 0f); // Cam
                        break;
                }
            }

            StartCoroutine(ShowIndicatorCoroutine(indicatorRect, noiseEvent.Position, displayDuration));
        }

        private IEnumerator ShowIndicatorCoroutine(RectTransform indicatorRect, Vector3 targetWorldPos, float duration)
        {
            float timer = 0f;
            CanvasGroup canvasGroup = indicatorRect.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = indicatorRect.gameObject.AddComponent<CanvasGroup>();

            while (timer < duration)
            {
                timer += Time.deltaTime;
                
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    // Hướng nhìn của Camera
                    Vector3 camForward = mainCam.transform.forward;
                    camForward.y = 0;
                    camForward.Normalize();

                    // Hướng từ Camera đến vị trí phát ra tiếng động
                    Vector3 dirToTarget = (targetWorldPos - mainCam.transform.position);
                    dirToTarget.y = 0;
                    dirToTarget.Normalize();

                    // Góc giữa hướng nhìn và mục tiêu
                    float angle = Vector3.SignedAngle(camForward, dirToTarget, Vector3.up);

                    // Xoay mũi tên (-angle vì trong UI 2D xoay âm = cùng chiều kim đồng hồ)
                    indicatorRect.localEulerAngles = new Vector3(0, 0, -angle);
                    
                    // Di chuyển mũi tên ra xa tâm màn hình một chút
                    float rad = (90f - angle) * Mathf.Deg2Rad; 
                    float x = Mathf.Cos(rad) * indicatorRadius;
                    float y = Mathf.Sin(rad) * indicatorRadius;
                    indicatorRect.anchoredPosition = new Vector2(x, y);

                    // Fade out từ từ ở 1 giây cuối
                    if (duration - timer < 1f)
                    {
                        canvasGroup.alpha = (duration - timer);
                    }
                }

                yield return null;
            }

            Destroy(indicatorRect.gameObject);
        }
    }
}
