using UnityEngine;
using OUTBREAK.Game;
using Outbreak.Interaction.Implementations;

namespace Outbreak.Test
{
    public enum DummyScenario
    {
        Incapacitated,       // Đồng đội gục ngã (30s timer) -> Test Tiêm Vaccine hồi sinh & Sơ cứu
        Infected_Paralysis,  // Đồng đội nhiễm virus Tê Liệt -> Test Tiêm Vaccine giải độc
        Injured_Bleeding     // Đồng đội bị thương & Chảy máu -> Test Dùng Medkit băng bó
    }

    /// <summary>
    /// Gắn trên mô hình người chơi giả lập (Test Dummy) để test các tương tác Item đồng đội:
    /// - Tiêm Vaccine cứu người gục ngã
    /// - Tiêm Vaccine giải độc lây nhiễm
    /// - Dùng Medkit băng bó cầm máu
    /// Tự động cập nhật bảng thông tin 3D trên đầu và tự động hồi phục/reset trạng thái để test nhiều lần.
    /// </summary>
    [RequireComponent(typeof(PlayerState))]
    public class TeammateTestDummy : MonoBehaviour
    {
        [Header("Test Scenario Configuration")]
        [SerializeField] private DummyScenario scenario = DummyScenario.Incapacitated;
        [SerializeField] private string dummyName = "Đồng Đội Test";
        [SerializeField] private bool autoResetAfterCured = true;
        [SerializeField] private float resetDelay = 10f;

        private PlayerState _playerState;
        private RescueInteractable _rescueInteractable;
        private TextMesh _statusTextMesh;
        private MeshRenderer _bodyRenderer;
        private Color _originalColor = Color.white;

        private bool _wasCured = false;
        private float _resetTimer = 0f;

        private void Awake()
        {
            _playerState = GetComponent<PlayerState>();
            _rescueInteractable = GetComponent<RescueInteractable>();
            _bodyRenderer = GetComponentInChildren<MeshRenderer>();

            if (_bodyRenderer != null && _bodyRenderer.material != null)
            {
                _originalColor = _bodyRenderer.material.color;
            }

            CreateOverheadText();
        }

        private void Start()
        {
            ApplyScenario();
        }

        public void SetupScenario(DummyScenario newScenario, string name)
        {
            scenario = newScenario;
            dummyName = name;
            ApplyScenario();
        }

        public void ApplyScenario()
        {
            _wasCured = false;
            _resetTimer = 0f;

            if (_playerState == null) _playerState = GetComponent<PlayerState>();
            if (_playerState == null) return;

            // Đảm bảo là Survivor
            _playerState.CurrentRole = OUTBREAK.Core.PlayerRole.Survivor;

            switch (scenario)
            {
                case DummyScenario.Incapacitated:
                    _playerState.IsIncapacitated = true;
                    _playerState.IncapacitationTimer = 120f; // Cho 120s thoải mái test
                    _playerState.DamagePercentage = 95f;
                    _playerState.CurrentDisease = DiseaseType.None;

                    // Dáng người nằm ngang trên sàn
                    transform.rotation = Quaternion.Euler(85f, transform.eulerAngles.y, 0f);
                    SetColor(new Color(0.95f, 0.35f, 0.2f)); // Màu đỏ cam cảnh báo
                    break;

                case DummyScenario.Infected_Paralysis:
                    _playerState.IsIncapacitated = false;
                    _playerState.IncapacitationTimer = 0f;
                    _playerState.DamagePercentage = 45f;
                    _playerState.CurrentDisease = DiseaseType.Paralysis;

                    transform.rotation = Quaternion.identity;
                    SetColor(new Color(0.2f, 0.9f, 0.8f)); // Màu xanh ngọc / tím nhiễm độc
                    break;

                case DummyScenario.Injured_Bleeding:
                    _playerState.IsIncapacitated = false;
                    _playerState.IncapacitationTimer = 0f;
                    _playerState.DamagePercentage = 65f;
                    _playerState.CurrentDisease = DiseaseType.Bleeding;

                    transform.rotation = Quaternion.identity;
                    SetColor(new Color(0.9f, 0.2f, 0.2f)); // Màu đỏ máu
                    break;
            }

            UpdateStatusDisplay();
        }

        private void Update()
        {
            if (_playerState == null) return;

            // Kiểm tra xem dummy đã được chữa khỏi / cứu sống chưa
            bool isNowHealthy = !_playerState.IsIncapacitated 
                             && _playerState.CurrentDisease == DiseaseType.None 
                             && _playerState.DamagePercentage < 20f;

            if (!_wasCured && isNowHealthy)
            {
                _wasCured = true;
                _resetTimer = resetDelay;
                transform.rotation = Quaternion.identity; // Đứng thẳng dậy
                SetColor(new Color(0.2f, 0.95f, 0.4f)); // Xanh lá khỏe mạnh
                Debug.Log($"<color=#00FF88>[TeammateTestDummy] '{dummyName}' đã được điều trị thành công!</color>");
            }

            if (_wasCured && autoResetAfterCured)
            {
                _resetTimer -= Time.deltaTime;
                if (_resetTimer <= 0f)
                {
                    ApplyScenario();
                }
            }

            UpdateStatusDisplay();
            RotateTextToCamera();
        }

        private void UpdateStatusDisplay()
        {
            if (_statusTextMesh == null || _playerState == null) return;

            if (_wasCured)
            {
                _statusTextMesh.text = $"<b><color=#00FF88>{dummyName}</color></b>\n" +
                                       $"<color=#FFFFFF>Trạng thái: KHỎE MẠNH (Đã hồi phục 100%)</color>\n" +
                                       $"<size=16><color=#AAAAAA>(Tự reset sau {_resetTimer:F0}s để test tiếp)</color></size>";
                return;
            }

            string info = "";
            switch (scenario)
            {
                case DummyScenario.Incapacitated:
                    info = $"<b><color=#FF5533>[ĐỒNG ĐỘI GỤC NGÃ]</color> {dummyName}</b>\n" +
                           $"Thời gian gục: <color=#FFDD44>{_playerState.IncapacitationTimer:F0}s</color> | Máu: <color=#FF4444>5%</color>\n" +
                           $"<size=18><color=#00FFCC>• Có Vaccine: Giữ [E] 2s để Tiêm Hồi Sinh</color>\n" +
                           $"<color=#FFCC00>• Không có: Giữ [E] 5s để Sơ Cứu</color></size>";
                    break;

                case DummyScenario.Infected_Paralysis:
                    info = $"<b><color=#00FFCC>[ĐỒNG ĐỘI NHIỄM VIRUS]</color> {dummyName}</b>\n" +
                           $"Bệnh: <color=#FF66FF>TÊ LIỆT (Paralysis)</color> | Mất máu: {_playerState.DamagePercentage:F0}%\n" +
                           $"<size=18><color=#00FFCC>• Cầm Vaccine đến gần: Giữ [E] 1.5s để Tiêm Giải Độc</color></size>";
                    break;

                case DummyScenario.Injured_Bleeding:
                    info = $"<b><color=#FF3333>[ĐỒNG ĐỘI BỊ THƯƠNG]</color> {dummyName}</b>\n" +
                           $"Mất máu: <color=#FF4444>{_playerState.DamagePercentage:F0}%</color> | Vết thương: <color=#FF2222>CHẢY MÁU</color>\n" +
                           $"<size=18><color=#FFCC00>• Cầm Medkit: Giữ [E] 2.5s để Băng Bó & Cầm Máu</color></size>";
                    break;
            }

            _statusTextMesh.text = info;
        }

        private void RotateTextToCamera()
        {
            if (_statusTextMesh == null) return;
            Camera cam = Camera.main;
            if (cam != null)
            {
                _statusTextMesh.transform.rotation = Quaternion.LookRotation(_statusTextMesh.transform.position - cam.transform.position);
            }
        }

        private void CreateOverheadText()
        {
            if (_statusTextMesh != null) return;

            GameObject textObj = new GameObject("Overhead_Status_Text");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 2.3f, 0f);

            _statusTextMesh = textObj.AddComponent<TextMesh>();
            _statusTextMesh.fontSize = 24;
            _statusTextMesh.characterSize = 0.045f;
            _statusTextMesh.anchor = TextAnchor.MiddleCenter;
            _statusTextMesh.alignment = TextAlignment.Center;
            _statusTextMesh.color = Color.white;
        }

        private void SetColor(Color col)
        {
            if (_bodyRenderer != null && _bodyRenderer.material != null)
            {
                _bodyRenderer.material.color = col;
            }
        }
    }
}
