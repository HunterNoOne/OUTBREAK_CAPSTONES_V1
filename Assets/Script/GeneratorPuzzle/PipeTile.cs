using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class PipeTile : MonoBehaviour
    {
        [Header("Pipe Exits (Up, Right, Down, Left)")]
        public bool exitUp;
        public bool exitRight;
        public bool exitDown;
        public bool exitLeft;

        [Header("Colors")]
        public Color defaultColor = new Color(0.278f, 0.416f, 0.510f, 1f); // #476A82 Dim Tactical Cyan khi chưa có điện
        public Color poweredColor = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981 Emerald/Mint khi có điện
        public Color startColor = new Color(0.063f, 0.725f, 0.506f, 1f);   // #10B981 Emerald nguồn IN
        public Color endColor = new Color(0.961f, 0.620f, 0.043f, 1f);     // #F59E0B Amber đích đến OUT

        [Header("Visual Elements")]
        public Image pipeImage; // Khung nút bấm ngoài
        private Transform visualContainer;
        private Image armUp;
        private Image armRight;
        private Image armDown;
        private Image armLeft;
        private Image centerNode;
        private Text markerText;
        private Button myButton;

        public bool isPowered = false;
        public bool isStartPoint = false;
        public bool isEndPoint = false;

        private void Awake()
        {
            myButton = GetComponent<Button>();
            ResetTransformRotation();
            EnsureVisuals();
            UpdateVisual();
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (UnityEditor.BuildPipeline.isBuildingPlayer || Application.isPlaying) return;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
#endif
            ResetTransformRotation();
            EnsureVisuals();
            UpdateVisual();
        }

        public void ResetTransformRotation()
        {
            // Đảm bảo không bị lệch trục Z làm méo hướng ống
            if (transform.localEulerAngles != Vector3.zero)
            {
                transform.localEulerAngles = Vector3.zero;
            }
        }

        private void EnsureVisuals()
        {
            if (pipeImage == null) pipeImage = GetComponent<Image>();
            if (myButton == null) myButton = GetComponent<Button>();

            Transform existing = transform.Find("PipeVisuals");
            if (existing == null)
            {
                GameObject root = new GameObject("PipeVisuals", typeof(RectTransform));
                root.transform.SetParent(transform, false);
                RectTransform rt = root.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                visualContainer = root.transform;
            }
            else
            {
                visualContainer = existing;
            }

            // Tâm ô
            if (centerNode == null)
                centerNode = CreateSegment("Center", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(32, 32), Vector2.zero);

            // 4 Nhánh ống nối rộng 22px
            if (armUp == null)
                armUp = CreateSegment("ArmUp", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(22, 0), Vector2.zero);
            if (armDown == null)
                armDown = CreateSegment("ArmDown", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(22, 0), Vector2.zero);
            if (armLeft == null)
                armLeft = CreateSegment("ArmLeft", new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 22), Vector2.zero);
            if (armRight == null)
                armRight = CreateSegment("ArmRight", new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0, 22), Vector2.zero);

            // Chữ Start / End
            if (markerText == null)
            {
                Transform txtTrans = visualContainer.Find("MarkerText");
                GameObject txtObj = txtTrans != null ? txtTrans.gameObject : new GameObject("MarkerText", typeof(RectTransform), typeof(Text));
                txtObj.transform.SetParent(visualContainer, false);
                RectTransform txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.sizeDelta = Vector2.zero;
                markerText = txtObj.GetComponent<Text>();
                markerText.alignment = TextAnchor.MiddleCenter;
                markerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (markerText.font == null) markerText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                markerText.fontSize = 13;
                markerText.fontStyle = FontStyle.Bold;
                markerText.color = new Color(0.027f, 0.082f, 0.133f, 1f); // #071522 Deep Tactical Navy
                markerText.raycastTarget = false;
            }
        }

        private Image CreateSegment(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta, Vector2 anchoredPos)
        {
            Transform existing = visualContainer.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(visualContainer, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;

            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        public void SetExits(bool up, bool right, bool down, bool left)
        {
            exitUp = up;
            exitRight = right;
            exitDown = down;
            exitLeft = left;
            UpdateVisual();
        }

        public void SetPointType(bool isStart, bool isEnd)
        {
            isStartPoint = isStart;
            isEndPoint = isEnd;

            if (myButton == null) myButton = GetComponent<Button>();
            if (myButton != null)
            {
                // Khóa bấm nếu là ô Start hoặc End
                myButton.interactable = !(isStart || isEnd);
            }

            UpdateVisual();
        }

        // Bấm chuột xoay ống 90 độ
        public void RotatePipe()
        {
            // Ô Start và End TUYỆT ĐỐI KHÔNG ĐƯỢC XOAY
            if (isStartPoint || isEndPoint) return;

            RotatePipeClockwise();
            Stage1_Routing.Instance?.CheckNetwork();
        }

        /// <summary>
        /// Xoay theo CHIỀU KIM ĐỒNG HỒ (Clockwise):
        /// Up -> Right -> Down -> Left -> Up
        /// </summary>
        public void RotatePipeClockwise()
        {
            bool oldUp = exitUp;
            bool oldRight = exitRight;
            bool oldDown = exitDown;
            bool oldLeft = exitLeft;

            exitRight = oldUp;
            exitDown = oldRight;
            exitLeft = oldDown;
            exitUp = oldLeft;

            UpdateVisual();
        }

        public void RotatePipeTurns(int turns)
        {
            turns = ((turns % 4) + 4) % 4;
            for (int i = 0; i < turns; i++)
            {
                RotatePipeClockwise();
            }
        }

        public void UpdateVisual()
        {
            EnsureVisuals();

            // Xác định màu
            Color mainColor = defaultColor;
            if (isPowered) mainColor = poweredColor;
            else if (isStartPoint) mainColor = startColor;
            else if (isEndPoint) mainColor = endColor;

            // Bật/tắt và tô màu từng nhánh ống
            if (armUp != null)
            {
                armUp.gameObject.SetActive(exitUp);
                armUp.color = mainColor;
            }
            if (armRight != null)
            {
                armRight.gameObject.SetActive(exitRight);
                armRight.color = mainColor;
            }
            if (armDown != null)
            {
                armDown.gameObject.SetActive(exitDown);
                armDown.color = mainColor;
            }
            if (armLeft != null)
            {
                armLeft.gameObject.SetActive(exitLeft);
                armLeft.color = mainColor;
            }

            if (centerNode != null)
            {
                centerNode.gameObject.SetActive(exitUp || exitRight || exitDown || exitLeft || isStartPoint || isEndPoint);
                centerNode.color = mainColor;
            }

            // Đổi màu khung viền ngoài của nút theo bảng màu Tactical Sci-Fi
            if (pipeImage != null)
            {
                if (isStartPoint) pipeImage.color = new Color(0.039f, 0.235f, 0.192f, 0.95f);      // #0A3C31 Deep Emerald Node
                else if (isEndPoint) pipeImage.color = new Color(0.235f, 0.157f, 0.039f, 0.95f);   // #3C280A Deep Amber Node
                else if (isPowered) pipeImage.color = new Color(0.024f, 0.196f, 0.161f, 0.85f);    // #063229 Powered Tile Bg
                else pipeImage.color = new Color(0.043f, 0.098f, 0.173f, 0.90f);                   // #0B192C Unpowered Tile Bg
            }

            // Ký hiệu chữ
            if (markerText != null)
            {
                markerText.color = new Color(0.027f, 0.082f, 0.133f, 1f);
                if (isStartPoint)
                {
                    markerText.text = "IN";
                    markerText.gameObject.SetActive(true);
                }
                else if (isEndPoint)
                {
                    markerText.text = "OUT";
                    markerText.gameObject.SetActive(true);
                }
                else
                {
                    markerText.gameObject.SetActive(false);
                }
            }
        }

        public void SetPowered(bool powered)
        {
            isPowered = powered;
            UpdateVisual();
        }
    }
}
