using UnityEngine;

namespace OUTBREAK.Lobby
{
    public class CharacterPreviewStudio : MonoBehaviour
    {
        private static readonly Vector3 StudioOrigin = new Vector3(0f, -500f, 0f);

        private Camera _studioCamera;
        private RenderTexture _renderTexture;
        private Transform _turntable;
        private GameObject _currentModel;
        private GameObject _backgroundQuad;
        private Texture _backgroundTexture;
        private float _idleRotateSpeed = 12f;
        private bool _isDragging;

        public RenderTexture Texture => _renderTexture;

        private void Awake()
        {
            InitializeStudio();
        }

        private void Update()
        {
            if (_turntable != null && _currentModel != null && !_isDragging)
            {
                _turntable.Rotate(Vector3.up, _idleRotateSpeed * Time.deltaTime, Space.Self);
            }
        }

        private void OnDestroy()
        {
            Clear();
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }

        public void SetBackgroundTexture(Texture texture)
        {
            _backgroundTexture = texture;
            InitializeStudio();
            ApplyBackgroundTexture();
        }

        public void SetDragging(bool dragging)
        {
            _isDragging = dragging;
        }

        public void RotateBy(float deltaX)
        {
            if (_turntable != null)
            {
                _turntable.Rotate(Vector3.up, -deltaX * 0.45f, Space.Self);
            }
        }

        public void ShowCharacter(GameObject visualPrefab)
        {
            InitializeStudio();
            Clear();

            if (visualPrefab == null) return;

            GameObject tempHolder = new GameObject("_PreviewHolder");
            tempHolder.SetActive(false);

            _currentModel = Instantiate(visualPrefab, tempHolder.transform);
            SanitizePreviewInstance(_currentModel);

            _turntable.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _currentModel.transform.SetParent(_turntable, false);
            _currentModel.transform.localPosition = Vector3.zero;
            _currentModel.transform.localRotation = Quaternion.identity;
            _currentModel.transform.localScale = Vector3.one;

            Destroy(tempHolder);
            FrameModel(_currentModel);
        }

        public void Clear()
        {
            if (_currentModel != null)
            {
                Destroy(_currentModel);
                _currentModel = null;
            }
        }

        private void InitializeStudio()
        {
            if (_studioCamera != null) return;

            transform.position = StudioOrigin;
            transform.rotation = Quaternion.identity;

            _renderTexture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4,
                name = "CharacterPreviewFullScreenRT"
            };
            _renderTexture.Create();

            GameObject turntableObj = new GameObject("Turntable");
            turntableObj.transform.SetParent(transform, false);
            turntableObj.transform.localPosition = Vector3.zero;
            _turntable = turntableObj.transform;

            GameObject camObj = new GameObject("StudioCamera");
            camObj.transform.SetParent(transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.0f, 3.8f);
            camObj.transform.LookAt(transform.position + new Vector3(0f, 0.92f, 0f));

            _studioCamera = camObj.AddComponent<Camera>();
            _studioCamera.clearFlags = CameraClearFlags.SolidColor;
            _studioCamera.backgroundColor = new Color(0.02f, 0.055f, 0.095f, 1f);
            _studioCamera.allowHDR = false;
            _studioCamera.fieldOfView = 32f;
            _studioCamera.nearClipPlane = 0.1f;
            _studioCamera.farClipPlane = 30f;
            _studioCamera.targetTexture = _renderTexture;

            CreateBackgroundQuad(camObj.transform);
            CreateLight("KeyLight", new Vector3(1.8f, 2.6f, 3.0f), Color.white, 2.2f);
            CreateLight("FillLight", new Vector3(-2.0f, 1.6f, 2.4f), new Color(0.98f, 0.98f, 1f), 1.3f);
            CreateLight("RimLight", new Vector3(0f, 2.2f, -2.4f), Color.white, 0.8f);
        }

        private void CreateBackgroundQuad(Transform cameraTransform)
        {
            _backgroundQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _backgroundQuad.name = "StudioBackgroundQuad";
            Destroy(_backgroundQuad.GetComponent<Collider>());
            _backgroundQuad.transform.SetParent(cameraTransform, false);

            float bgDist = 12f;
            float frustumHeight = 2f * bgDist * Mathf.Tan(_studioCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float frustumWidth = frustumHeight * (16f / 9f);

            _backgroundQuad.transform.localPosition = new Vector3(0f, 0f, bgDist);
            _backgroundQuad.transform.localRotation = Quaternion.identity;
            _backgroundQuad.transform.localScale = new Vector3(frustumWidth, frustumHeight, 1f);

            ApplyBackgroundTexture();
        }

        private void ApplyBackgroundTexture()
        {
            if (_backgroundQuad == null) return;
            var renderer = _backgroundQuad.GetComponent<Renderer>();
            if (renderer == null) return;

            Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            if (shader == null) return;

            var mat = new Material(shader);
            if (_backgroundTexture != null)
            {
                if (mat.HasProperty("_UnlitColorMap")) mat.SetTexture("_UnlitColorMap", _backgroundTexture);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _backgroundTexture);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", _backgroundTexture);
            }
            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", Color.white);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);

            renderer.sharedMaterial = mat;
        }

        private void CreateLight(string lightName, Vector3 localPos, Color color, float intensity)
        {
            GameObject lightObj = new GameObject(lightName);
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = localPos;
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 12f;
            light.color = color;
            light.intensity = intensity;
        }

        private void FrameModel(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0 || _studioCamera == null) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            Vector3 centerOffset = bounds.center - _turntable.position;
            float height = Mathf.Max(bounds.size.y, 1.5f);
            float distance = height * 2.15f;

            _studioCamera.transform.position = _turntable.position + new Vector3(0f, centerOffset.y + 0.08f, distance);
            _studioCamera.transform.LookAt(_turntable.position + new Vector3(0f, centerOffset.y + 0.02f, 0f));
        }

        private static void SanitizePreviewInstance(GameObject instance)
        {
            if (instance == null) return;

            foreach (var cam in instance.GetComponentsInChildren<Camera>(true)) Destroy(cam);
            foreach (var listener in instance.GetComponentsInChildren<AudioListener>(true)) Destroy(listener);
            foreach (var cc in instance.GetComponentsInChildren<CharacterController>(true)) Destroy(cc);
            foreach (var rb in instance.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var col in instance.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var canvas in instance.GetComponentsInChildren<Canvas>(true)) Destroy(canvas.gameObject);

            foreach (var mb in instance.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null)
                {
                    mb.enabled = false;
                }
            }
        }
    }
}
