using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using OUTBREAK.DCA;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Điều khiển bảng đèn nhấp nháy mã Morse cho MG4 (Mã Morse Kho Mật).
    /// Đặt trong góc nhìn của 1 trong 11 Camera An Ninh (CCTV) để người chơi vai DCA quan sát.
    /// 
    /// - Hiển thị 4 ô đèn nhấp nháy tương ứng với 4 chữ số mật khẩu của cửa Kho Mật.
    /// - Nhịp chuẩn Morse:
    ///   • Chấm (Dot): 0.3s
    ///   - Gạch (Dash): 0.9s
    ///   Khoảng cách giữa các tín hiệu: 0.3s
    ///   Khoảng cách giữa 2 chữ số: 1.5s
    ///   Khoảng nghỉ hết chu kỳ 4 chữ số: 3.5s
    /// - Tự động cập nhật mã mới khi cửa đổi mã (sau 3 lần nhập sai).
    /// </summary>
    public class MorseLightTransmitter : MonoBehaviour
    {
        [Header("Target Door Reference")]
        [Tooltip("Cửa Kho Mật cần lấy mật mã. Để trống sẽ tự động tìm trong Scene.")]
        [SerializeField] private BioAutoDoorController targetDoor;

        [Header("Lamp Indicators Setup")]
        [Tooltip("4 bóng đèn tương ứng 4 chữ số (hoặc 1 bóng đèn chớp tuần tự)")]
        [SerializeField] private Light[] indicatorLights;

        [Tooltip("4 Renderer của 4 bóng đèn để đổi màu Emission")]
        [SerializeField] private Renderer[] indicatorRenderers;

        [Header("Colors & Visuals")]
        [SerializeField] private Color emissionOnColor = new Color(0f, 1f, 0.6f, 1f); // Xanh neon / Vàng sáng
        [SerializeField] private Color emissionOffColor = new Color(0.05f, 0.05f, 0.05f, 1f);
        [SerializeField] private float lightIntensityOn = 2.5f;

        [Header("Morse Timing Settings (Giây)")]
        [SerializeField] private float dotDuration = 0.3f;
        [SerializeField] private float dashDuration = 0.9f;
        [SerializeField] private float symbolGap = 0.3f;
        [SerializeField] private float digitGap = 1.5f;
        [SerializeField] private float cycleGap = 3.5f;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxBeep;

        [Header("Procedural Blackboard (Tự tạo nếu Scene chưa có model)")]
        [SerializeField] private bool autoBuildBlackboardIfEmpty = true;
        [SerializeField] private string targetLayerName = "Morse";

        [Tooltip("Tọa độ X bắt đầu của bóng đèn số 1 trên tấm bảng đen")]
        [SerializeField] private float bulbStartX = -0.36f;

        [Tooltip("Khoảng cách giữa các bóng đèn LED (càng nhỏ càng gần nhau)")]
        [SerializeField] private float bulbSpacing = 0.24f;

        // Chuẩn mã Morse quốc tế cho 0 - 9
        private static readonly string[] MorseTable = new string[10]
        {
            "-----", // 0
            "•----", // 1
            "••---", // 2
            "•••--", // 3
            "••••-", // 4
            "•••••", // 5
            "-••••", // 6
            "--•••", // 7
            "---••", // 8
            "----•"  // 9
        };

        private Coroutine _transmissionRoutine;
        private Material[] _instancedMaterials;
        private int _cachedPassword = -1;

        public int CurrentPassword => _cachedPassword;

        public BioAutoDoorController FindTargetDoor()
        {
            var board = UnityEngine.Object.FindFirstObjectByType<DoorPasswordBoard>(FindObjectsInactive.Include);
            if (board != null)
            {
                if (board.TargetDoorController == null)
                    board.FindTargetDoor();

                if (board.TargetDoorController != null)
                    return board.TargetDoorController;
            }

            foreach (var door in UnityEngine.Object.FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None))
            {
                if (door == null) continue;
                if (door.IsPasswordProtected || door.PasswordBoard != null ||
                    door.name.ToUpper().Contains("SECRET") ||
                    door.DoorDisplayName.ToUpper().Contains("SECRET") ||
                    door.DoorDisplayName.ToUpper().Contains("KHO MẬT") ||
                    door.DoorDisplayName.ToUpper().Contains("CHEMICAL"))
                {
                    return door;
                }
            }
            return null;
        }

        private void Awake()
        {
            if (targetDoor == null)
            {
                targetDoor = FindTargetDoor();
            }

            // Tự động kiểm tra hoặc tạo bảng hiển thị 4 đèn
            if (autoBuildBlackboardIfEmpty)
            {
                Transform existingBoard = transform.Find("Procedural_MorseBoard_Backplate");
                if (existingBoard != null)
                {
                    // Đã có sẵn trong scene (từ lần chạy trước) -> Căn chỉnh lại vị trí 4 bóng đèn cho khít đẹp
                    AlignExistingBulbs(existingBoard);
                }
                else if (indicatorLights == null || indicatorLights.Length == 0)
                {
                    BuildProceduralMorseBoard();
                }
            }

            CacheMaterials();
            SetAllLamps(false);
        }

        private void OnEnable()
        {
            BioAutoDoorController.OnMorseCodeChanged += HandleMorseCodeChanged;
            if (_transmissionRoutine != null)
            {
                StopCoroutine(_transmissionRoutine);
                _transmissionRoutine = null;
            }
            _transmissionRoutine = StartCoroutine(TransmitMorseLoop());
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnMorseCodeChanged -= HandleMorseCodeChanged;
            if (_transmissionRoutine != null)
            {
                StopCoroutine(_transmissionRoutine);
                _transmissionRoutine = null;
            }
            SetAllLamps(false);
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }

        private void HandleMorseCodeChanged(BioAutoDoorController door, int newCode)
        {
            if (targetDoor == null && door != null && door.IsPasswordProtected)
            {
                targetDoor = door;
            }
            else if (targetDoor != null && !targetDoor.IsPasswordProtected && door != null && door.IsPasswordProtected)
            {
                targetDoor = door;
            }

            if (targetDoor != null && door != null && door != targetDoor) return;

            _cachedPassword = newCode;
            Debug.Log($"[MorseLightTransmitter] Nhận mã Morse mới cho cửa {door?.DoorDisplayName ?? "target"}: {_cachedPassword:D4}");
        }

        private void CacheMaterials()
        {
            if (indicatorRenderers == null || indicatorRenderers.Length == 0) return;

            _instancedMaterials = new Material[indicatorRenderers.Length];
            for (int i = 0; i < indicatorRenderers.Length; i++)
            {
                if (indicatorRenderers[i] != null)
                {
                    _instancedMaterials[i] = indicatorRenderers[i].material;
                    if (_instancedMaterials[i] != null)
                    {
                        _instancedMaterials[i].EnableKeyword("_EMISSION");
                    }
                }
            }
        }

        /// <summary>
        /// Vòng lặp phát tín hiệu Morse liên tục cho đến khi cửa được mở.
        /// </summary>
        private IEnumerator TransmitMorseLoop()
        {
            // Chờ 0.5s để đồng bộ mạng khởi tạo xong
            yield return new WaitForSeconds(0.5f);

            while (true)
            {
                if (targetDoor == null)
                {
                    targetDoor = FindTargetDoor();
                }

                // Kiểm tra nguồn điện: nếu phòng / cửa chưa có điện, tắt đèn và chờ cấp điện
                if (targetDoor != null && !targetDoor.IsPowered)
                {
                    SetAllLamps(false);
                    yield return new WaitForSeconds(1.0f);
                    continue;
                }

                // Lấy mật mã mới nhất từ cửa
                if (targetDoor != null)
                {
                    if (targetDoor.PasswordCode < 0)
                    {
                        targetDoor.EnsurePasswordGenerated();
                    }

                    if (targetDoor.PasswordCode >= 0)
                    {
                        _cachedPassword = targetDoor.PasswordCode;
                    }
                }
                else if (_cachedPassword < 0)
                {
                    _cachedPassword = 1234; // Giá trị dự phòng khi chưa tìm thấy cửa
                }

                // Nếu cửa đã mở hoàn toàn, giữ sáng đèn xác nhận thành công
                if (targetDoor != null && targetDoor.IsMorseUnlocked)
                {
                    SetAllLamps(true);
                    yield return new WaitForSeconds(2.0f);
                    continue;
                }

                string digits = _cachedPassword.ToString("D4");

                // Phát tín hiệu lần lượt cho từng chữ số (0 đến 3)
                for (int digitIndex = 0; digitIndex < 4; digitIndex++)
                {
                    // Ngắt phát ngay lập tức nếu mất điện giữa chu kỳ
                    if (targetDoor != null && !targetDoor.IsPowered)
                    {
                        SetAllLamps(false);
                        break;
                    }

                    int digitValue = digits[digitIndex] - '0';
                    if (digitValue < 0 || digitValue > 9) digitValue = 0;

                    string morseSequence = MorseTable[digitValue];

                    // Nhấp nháy từng tín hiệu (Chấm • hoặc Gạch -)
                    for (int s = 0; s < morseSequence.Length; s++)
                    {
                        if (targetDoor != null && !targetDoor.IsPowered)
                        {
                            SetAllLamps(false);
                            break;
                        }

                        char symbol = morseSequence[s];
                        bool isDash = (symbol == '-' || symbol == '—');
                        float onTime = isDash ? dashDuration : dotDuration;

                        // Bật đèn
                        SetLamp(digitIndex, true);
                        PlayBeepSound();
                        yield return new WaitForSeconds(onTime);

                        // Tắt đèn
                        SetLamp(digitIndex, false);

                        // Nghỉ giữa các ký tự trong cùng một chữ số
                        if (s < morseSequence.Length - 1)
                        {
                            yield return new WaitForSeconds(symbolGap);
                        }
                    }

                    // Nghỉ giữa 2 chữ số
                    yield return new WaitForSeconds(digitGap);
                }

                // Nghỉ hết chu kỳ 4 chữ số trước khi phát lại từ đầu
                yield return new WaitForSeconds(cycleGap);
            }
        }

        private void SetLamp(int digitIndex, bool on)
        {
            // Trường hợp có 4 bóng đèn riêng biệt
            if (indicatorLights != null && indicatorLights.Length >= 4)
            {
                if (digitIndex >= 0 && digitIndex < indicatorLights.Length && indicatorLights[digitIndex] != null)
                {
                    indicatorLights[digitIndex].enabled = on;
                    indicatorLights[digitIndex].intensity = on ? lightIntensityOn : 0f;
                }
            }
            // Trường hợp chỉ có 1 bóng đèn duy nhất phát chung cho cả 4 số
            else if (indicatorLights != null && indicatorLights.Length > 0 && indicatorLights[0] != null)
            {
                indicatorLights[0].enabled = on;
                indicatorLights[0].intensity = on ? lightIntensityOn : 0f;
            }

            // Cập nhật Material Emission
            if (_instancedMaterials != null && _instancedMaterials.Length >= 4)
            {
                if (digitIndex >= 0 && digitIndex < _instancedMaterials.Length && _instancedMaterials[digitIndex] != null)
                {
                    Color targetColor = on ? emissionOnColor : emissionOffColor;
                    _instancedMaterials[digitIndex].color = targetColor;
                    if (_instancedMaterials[digitIndex].HasProperty("_EmissionColor"))
                    {
                        _instancedMaterials[digitIndex].SetColor("_EmissionColor", on ? emissionOnColor * 2f : Color.black);
                    }
                }
            }
            else if (_instancedMaterials != null && _instancedMaterials.Length > 0 && _instancedMaterials[0] != null)
            {
                Color targetColor = on ? emissionOnColor : emissionOffColor;
                _instancedMaterials[0].color = targetColor;
                if (_instancedMaterials[0].HasProperty("_EmissionColor"))
                {
                    _instancedMaterials[0].SetColor("_EmissionColor", on ? emissionOnColor * 2f : Color.black);
                }
            }
        }

        private void SetAllLamps(bool on)
        {
            if (indicatorLights != null)
            {
                foreach (var l in indicatorLights)
                {
                    if (l != null)
                    {
                        l.enabled = on;
                        l.intensity = on ? lightIntensityOn : 0f;
                    }
                }
            }

            if (_instancedMaterials != null)
            {
                Color col = on ? emissionOnColor : emissionOffColor;
                foreach (var mat in _instancedMaterials)
                {
                    if (mat != null)
                    {
                        mat.color = col;
                        if (mat.HasProperty("_EmissionColor"))
                        {
                            mat.SetColor("_EmissionColor", on ? emissionOnColor * 2f : Color.black);
                        }
                    }
                }
            }
        }

        private void PlayBeepSound()
        {
            if (audioSource != null && sfxBeep != null)
            {
                audioSource.PlayOneShot(sfxBeep);
            }
        }

        /// <summary>
        /// Tự động dựng 1 tấm bảng đen 3D gồm 4 bóng đèn LED nếu scene chưa có 3D model sẵn.
        /// Đảm bảo game chạy là có visual ngay lập tức.
        /// </summary>
        private void BuildProceduralMorseBoard()
        {
            int targetLayer = LayerMask.NameToLayer(targetLayerName);
            if (targetLayer < 0) targetLayer = gameObject.layer;

            // 1. Tạo bảng đen nền
            GameObject boardObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardObj.name = "Procedural_MorseBoard_Backplate";
            boardObj.transform.SetParent(transform, false);
            boardObj.transform.localPosition = Vector3.zero;
            boardObj.transform.localScale = new Vector3(2.4f, 0.8f, 0.08f);
            boardObj.layer = targetLayer;

            var boardRenderer = boardObj.GetComponent<Renderer>();
            if (boardRenderer != null)
            {
                boardRenderer.material.color = new Color(0.08f, 0.09f, 0.11f); // Đen mờ
            }

            // 2. Tạo 4 ô đèn LED
            indicatorLights = new Light[4];
            indicatorRenderers = new Renderer[4];

            float startX = bulbStartX;
            float stepX = bulbSpacing;

            for (int i = 0; i < 4; i++)
            {
                GameObject bulbObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulbObj.name = $"Morse_Bulb_Digit_{i + 1}";
                bulbObj.transform.SetParent(boardObj.transform, false);
                bulbObj.transform.localPosition = new Vector3(startX + i * stepX, 0f, -0.6f);
                bulbObj.transform.localScale = new Vector3(0.08f, 0.25f, 2.0f);
                bulbObj.layer = targetLayer;

                var bulbRenderer = bulbObj.GetComponent<Renderer>();
                indicatorRenderers[i] = bulbRenderer;

                // Point Light
                GameObject lightObj = new GameObject($"PointLight_{i + 1}");
                lightObj.transform.SetParent(bulbObj.transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 0f, -0.2f);

                var pLight = lightObj.AddComponent<Light>();
                pLight.type = LightType.Point;
                pLight.range = 2.0f;
                pLight.color = emissionOnColor;
                pLight.intensity = 0f;
                pLight.enabled = false;
                indicatorLights[i] = pLight;
            }

            Debug.Log("[MorseLightTransmitter] Đã tự động khởi tạo Bảng đen 4 đèn LED Morse Procedural thành công!");
        }

        /// <summary>
        /// Căn chỉnh lại vị trí và kích thước 4 bóng đèn con trên tấm bảng đen đã có sẵn trong Scene.
        /// </summary>
        public void AlignExistingBulbs(Transform boardTr)
        {
            if (boardTr == null) return;

            var lightsList = new List<Light>();
            var rendsList = new List<Renderer>();

            for (int i = 0; i < 4; i++)
            {
                Transform bulbTr = boardTr.Find($"Morse_Bulb_Digit_{i + 1}");
                if (bulbTr != null)
                {
                    bulbTr.localPosition = new Vector3(bulbStartX + i * bulbSpacing, 0f, -0.6f);
                    bulbTr.localScale = new Vector3(0.08f, 0.25f, 2.0f);

                    var r = bulbTr.GetComponent<Renderer>();
                    if (r != null) rendsList.Add(r);

                    var l = bulbTr.GetComponentInChildren<Light>();
                    if (l != null) lightsList.Add(l);
                }
            }

            if (lightsList.Count > 0) indicatorLights = lightsList.ToArray();
            if (rendsList.Count > 0) indicatorRenderers = rendsList.ToArray();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            Transform existingBoard = transform.Find("Procedural_MorseBoard_Backplate");
            if (existingBoard != null)
            {
                AlignExistingBulbs(existingBoard);
            }
        }
#endif
    }
}
