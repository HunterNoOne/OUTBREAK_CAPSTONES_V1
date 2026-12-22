using TMPro;
using UnityEngine;

namespace OUTBREAK.UI
{
    public class WorldLocationLabel : MonoBehaviour
    {
        [Header("Label Content")]
        [SerializeField] private string labelText = "WARDROBE";
        [SerializeField] private TMP_FontAsset customFont;
        [SerializeField] private Color textColor = new Color(0f, 0.96f, 1f, 1f);
        [SerializeField] private float fontSize = 36f;

        [Header("Position & Motion")]
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 2.2f, 0f);
        [SerializeField] private float labelScale = 0.008f;
        [SerializeField] private bool faceCamera = true;
        [SerializeField] private float bobAmplitude = 0.06f;
        [SerializeField] private float bobSpeed = 2f;

        [Header("Visibility")]
        [SerializeField] private float maxVisibleDistance = 0f;

        private Transform _labelRoot;
        private TextMeshProUGUI _tmp;
        private Camera _cachedCamera;

        private void Awake()
        {
            BuildLabelIfNeeded();
            ApplyStyle();
        }

        private void OnValidate()
        {
            if (_tmp != null)
            {
                ApplyStyle();
            }
        }

        private void LateUpdate()
        {
            if (_labelRoot == null) return;

            float bobY = bobAmplitude > 0f ? Mathf.Sin(Time.time * bobSpeed) * bobAmplitude : 0f;
            _labelRoot.localPosition = localOffset + new Vector3(0f, bobY, 0f);

            if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
            {
                _cachedCamera = Camera.main;
            }
            Camera cam = _cachedCamera;
            if (cam == null) return;

            if (maxVisibleDistance > 0f)
            {
                float dist = Vector3.Distance(cam.transform.position, _labelRoot.position);
                bool shouldShow = dist <= maxVisibleDistance;
                if (_labelRoot.gameObject.activeSelf != shouldShow)
                {
                    _labelRoot.gameObject.SetActive(shouldShow);
                }
                if (!shouldShow) return;
            }

            if (faceCamera)
            {
                _labelRoot.rotation = Quaternion.LookRotation(_labelRoot.position - cam.transform.position, Vector3.up);
            }
        }

        public void SetLabelText(string text)
        {
            labelText = text;
            if (_tmp != null)
            {
                _tmp.text = labelText;
            }
        }

        private void BuildLabelIfNeeded()
        {
            if (_labelRoot != null) return;

            GameObject canvasObj = new GameObject("WorldLocationLabel_Canvas");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.transform.localPosition = localOffset;
            canvasObj.transform.localScale = Vector3.one * labelScale;

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 80f);

            GameObject textObj = new GameObject("LabelText", typeof(RectTransform));
            textObj.transform.SetParent(canvasObj.transform, false);

            var textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            _tmp = textObj.AddComponent<TextMeshProUGUI>();
            _tmp.alignment = TextAlignmentOptions.Center;
            _tmp.fontStyle = FontStyles.Bold;
            _tmp.raycastTarget = false;

            _labelRoot = canvasObj.transform;
        }

        private void ApplyStyle()
        {
            if (_tmp == null) return;
            _tmp.text = labelText;
            _tmp.color = textColor;
            _tmp.fontSize = fontSize;
            if (customFont != null)
            {
                _tmp.font = customFont;
            }
            if (_labelRoot != null)
            {
                _labelRoot.localScale = Vector3.one * labelScale;
            }
        }
    }
}
