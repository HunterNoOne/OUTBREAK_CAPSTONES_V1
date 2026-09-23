using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Client-only Map 1 HUD. It only reads the transform it is attached to, so remote
    /// players are never represented on this minimap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocalPlayerMiniMap : MonoBehaviour
    {
        private const string Map1ConfigPath = "Minimap/Map1MinimapConfig";

        [SerializeField, Min(100f)] private float mapSize = 615f;
        [SerializeField, Min(12f)] private float markerSize = 22f;

        private PlayerController owner;
        private MinimapMapConfig config;
        private GameObject canvasObject;
        private RectTransform marker;
        private GameObject mapPanel;
        private Text toggleLabel;
        private float mapHeight;

        private void Awake() => owner = GetComponent<PlayerController>();

        private void Start()
        {
            if (!IsMap1Scene() || !IsLocalPlayer())
            {
                Destroy(this);
                return;
            }

            config = Resources.Load<MinimapMapConfig>(Map1ConfigPath);
            if (config == null || config.mapSprite == null)
            {
                Debug.LogWarning("[LocalPlayerMiniMap] Missing Map1MinimapConfig or Map 1 sprite.");
                Destroy(this);
                return;
            }

            BuildHud();
            UpdateMarker();
        }

        private void LateUpdate()
        {
            if (marker != null) UpdateMarker();
        }

        private void OnDestroy()
        {
            if (canvasObject != null)
                Destroy(canvasObject);
        }

        private bool IsLocalPlayer()
        {
            return owner != null && owner.Object != null && owner.Object.IsValid && owner.HasInputAuthority;
        }

        private static bool IsMap1Scene() => SceneManager.GetActiveScene().name.StartsWith("Map1");

        private void BuildHud()
        {
            canvasObject = new GameObject("LocalPlayerMiniMapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(canvasObject);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            mapPanel = CreateImage("MiniMapPanel", canvasObject.transform, new Color(0.015f, 0.035f, 0.055f, 0.96f));
            mapHeight = mapSize * config.mapSprite.rect.height / config.mapSprite.rect.width;
            RectTransform panelRect = mapPanel.GetComponent<RectTransform>();
            // The map is intentionally centered when opened.
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(mapSize + 12f, mapHeight + 38f);

            GameObject title = CreateText("Title", mapPanel.transform, "MINIMAP · BẠN", 20, TextAnchor.UpperLeft);
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(8f, -5f);
            titleRect.sizeDelta = new Vector2(-16f, 22f);

            GameObject map = CreateImage("Map 1", mapPanel.transform, Color.white);
            Image mapImage = map.GetComponent<Image>();
            mapImage.sprite = config.mapSprite;
            RectTransform mapRect = map.GetComponent<RectTransform>();
            mapRect.anchorMin = mapRect.anchorMax = new Vector2(0.5f, 0f);
            mapRect.pivot = new Vector2(0.5f, 0f);
            mapRect.anchoredPosition = new Vector2(0f, 6f);
            mapRect.sizeDelta = new Vector2(mapSize, mapHeight);

            // Graphic requires CanvasRenderer. The previous marker omitted it, causing
            // MissingComponentException in Unity when the minimap was created.
            GameObject markerObject = new GameObject("LocalPlayerMarker", typeof(RectTransform), typeof(CanvasRenderer), typeof(MinimapMarkerGraphic));
            markerObject.transform.SetParent(map.transform, false);
            markerObject.GetComponent<MinimapMarkerGraphic>().color = GetMarkerColor();
            marker = markerObject.GetComponent<RectTransform>();
            marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = Vector2.one * markerSize;

            GameObject toggle = CreateImage("ToggleMiniMap", canvasObject.transform, new Color(0.04f, 0.37f, 0.55f, 0.98f));
            RectTransform toggleRect = toggle.GetComponent<RectTransform>();
            toggleRect.anchorMin = toggleRect.anchorMax = Vector2.one;
            toggleRect.pivot = Vector2.one;
            toggleRect.anchoredPosition = new Vector2(-22f, -22f);
            toggleRect.sizeDelta = new Vector2(118f, 34f);
            Button button = toggle.AddComponent<Button>();
            button.targetGraphic = toggle.GetComponent<Image>();
            button.onClick.AddListener(ToggleVisibility);

            GameObject label = CreateText("Label", toggle.transform, "HIỆN MINIMAP", 13, TextAnchor.MiddleCenter);
            toggleLabel = label.GetComponent<Text>();
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.sizeDelta = Vector2.zero;

            // Initially only the show button is visible.
            mapPanel.SetActive(false);
        }

        private void ToggleVisibility()
        {
            bool show = !mapPanel.activeSelf;
            mapPanel.SetActive(show);
            toggleLabel.text = show ? "ẨN MINIMAP" : "HIỆN MINIMAP";
        }

        private void UpdateMarker()
        {
            Vector3 position = transform.position;
            float x = Mathf.Clamp01(Mathf.InverseLerp(config.worldMin.x, config.worldMax.x, position.x));
            float y = Mathf.Clamp01(Mathf.InverseLerp(config.worldMin.y, config.worldMax.y, position.z));
            marker.anchoredPosition = new Vector2((x - 0.5f) * mapSize, (y - 0.5f) * mapHeight);
            marker.GetComponent<MinimapMarkerGraphic>().color = GetMarkerColor();
        }

        private Color GetMarkerColor()
        {
            OUTBREAK.Game.PlayerState state = GetComponent<OUTBREAK.Game.PlayerState>();
            if (state == null || !state.IsNetworkReady) return Color.white;
            switch (state.CurrentRole)
            {
                case OUTBREAK.Core.PlayerRole.DCA: return new Color(0.15f, 0.9f, 1f);
                case OUTBREAK.Core.PlayerRole.Infected: return new Color(1f, 0.25f, 0.25f);
                case OUTBREAK.Core.PlayerRole.Survivor: return new Color(0.25f, 1f, 0.45f);
                default: return Color.white;
            }
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject result = new GameObject(name, typeof(RectTransform), typeof(Image));
            result.transform.SetParent(parent, false);
            result.GetComponent<Image>().color = color;
            return result;
        }

        private static GameObject CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment)
        {
            GameObject result = new GameObject(name, typeof(RectTransform), typeof(Text));
            result.transform.SetParent(parent, false);
            Text text = result.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = Color.white;
            return result;
        }
    }

    /// <summary>A small solid circle used only for the local player's position.</summary>
    internal sealed class MinimapMarkerGraphic : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float half = rectTransform.rect.width * 0.5f;
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = Vector3.zero;
            mesh.AddVert(vertex);

            const int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                vertex.position = new Vector3(Mathf.Cos(angle) * half, Mathf.Sin(angle) * half, 0f);
                mesh.AddVert(vertex);
            }

            for (int i = 0; i < segments; i++)
                mesh.AddTriangle(0, i + 1, (i + 1) % segments + 1);
        }
    }
}
