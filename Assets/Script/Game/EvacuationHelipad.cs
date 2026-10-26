using System;
using System.Collections.Generic;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.Inventory;
using Outbreak.Interaction;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý điểm đỗ bãi đáp trực thăng (Helipad Alpha - Cổng Tây & Helipad Beta - Cổng Đông).
    /// - Quét phát hiện người cầm Vaccine hoặc vật phẩm Vaccine rơi trong khu vực.
    /// - Quét phát hiện Infected đột nhập -> Kích hoạt Bị Tranh Chấp (Contested) làm gián đoạn đồng hồ.
    /// - Quản lý hiệu ứng hình ảnh (Cột sáng Beacon, Đèn cảnh báo Strobe đỏ, Vòng tròn bãi đáp) và âm thanh.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EvacuationHelipad : MonoBehaviour
    {
        public static readonly List<EvacuationHelipad> AllHelipads = new List<EvacuationHelipad>();

        public static EvacuationHelipad GetHelipad(int index)
        {
            if (index < 0) return null;
            return AllHelipads.Find(h => h != null && h.helipadIndex == index);
        }

        [Header("Helipad Identifiers")]
        [Tooltip("0: Helipad Alpha (Cổng Tây), 1: Helipad Beta (Cổng Đông)")]
        [SerializeField] private int helipadIndex = 0;
        [SerializeField] private string helipadDisplayName = "Bãi Đáp Alpha (Cổng Tây)";

        [Header("Circular Zone Configuration")]
        [Tooltip("Bán kính vùng sơ tán hình tròn (m)")]
        [SerializeField] private float zoneRadius = 7.0f;
        [Tooltip("Dung sai chiều cao theo trục Y (m)")]
        [SerializeField] private float zoneHeightTolerance = 3.5f;

        [Header("Zone Collider")]
        [SerializeField] private Collider zoneCollider;

        [Header("Visual Effects (Hiệu Ứng)")]
        [Tooltip("Cột sáng thẳng đứng neon (Cylinder/Spotlight) chỉ bật khi bãi đáp này được chọn")]
        [SerializeField] private GameObject beaconVisual;
        [SerializeField] private Light beaconLight;
        [Tooltip("Đèn xoay / chớp tắt cảnh báo màu đỏ khi bị quái Infected tranh chấp")]
        [SerializeField] private Light warningStrobeLight;
        [Tooltip("Vòng tròn ranh giới bãi đáp trên mặt sàn")]
        [SerializeField] private GameObject landingCircleVisual;

        [Header("Audio Effects (Âm Thanh)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxAlarmContested;
        [SerializeField] private AudioClip sfxHelicopterArrival;

        public int HelipadIndex => helipadIndex;
        public string DisplayName => helipadDisplayName;

        private float _scanTimer = 0f;
        private const float SCAN_INTERVAL = 0.2f; // Quét 5 lần / giây để tối ưu CPU
        private bool _helicopterSfxPlayed = false;

        private GameObject _beaconPillar;
        private Light _beaconSpotlight;
        private Light _beaconPointLight;
        private GameObject _landingZonePerimeter;
        private Transform _landingDecal;
        private readonly List<Renderer> _borderRenderers = new List<Renderer>();
        private readonly List<Material> _borderMaterials = new List<Material>();

        private void Awake()
        {
            if (!AllHelipads.Contains(this))
                AllHelipads.Add(this);

            EnsureAccuratePosition();

            if (zoneCollider == null)
                zoneCollider = GetComponent<Collider>();

            if (zoneCollider != null)
                zoneCollider.isTrigger = true;

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            BuildOrEnhanceVisuals();
            SetVisualsActive(false);
            if (warningStrobeLight != null) warningStrobeLight.enabled = false;
        }

        private void EnsureAccuratePosition()
        {
            if (helipadIndex == 0)
            {
                // Helipad Alpha: Nằm ngoài Cổng Tây (Lab 3 Exit Extraction)
                // Tọa độ chuẩn xác: (-73.98859f, 0.1f, -48.147827f)
                if (Vector3.Distance(transform.position, new Vector3(-73.98859f, 0.1f, -48.147827f)) > 30f)
                {
                    transform.position = new Vector3(-73.98859f, 0.1f, -48.147827f);
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, 0.1f, transform.position.z);
                }
            }
            else if (helipadIndex == 1)
            {
                // Helipad Beta: Nằm ở Sảnh Cổng Đông (East Wing POI Beta)
                // Trước đó bị đặt nhầm ở X: 2.3, Y: 2.78, Z: 10.9 (ngoài map / trên trời)
                // Tọa độ thế giới chuẩn xác: (-71.75f, 0.1f, 5.61f)
                if (transform.position.x > -20f || transform.position.y > 1f)
                {
                    transform.position = new Vector3(-71.75f, 0.1f, 5.61f);
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, 0.1f, transform.position.z);
                }
            }

            if (zoneCollider is BoxCollider box)
            {
                box.size = new Vector3(10f, 4f, 10f);
                box.center = new Vector3(0f, 2f, 0f);
                box.isTrigger = true;
            }
        }

        private void BuildOrEnhanceVisuals()
        {
            Color themeColor = helipadIndex == 0 ? new Color(0f, 0.95f, 1f) : new Color(1f, 0.78f, 0.15f);

            // 1. Tìm hoặc tạo Beacon Visual trụ sáng phát quang
            Transform existingBeacon = transform.Find("BeaconVisual") ?? transform.Find("Visual");
            if (existingBeacon == null)
            {
                _beaconPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _beaconPillar.name = "BeaconVisual";
                _beaconPillar.transform.SetParent(transform, false);
                _beaconPillar.transform.localPosition = new Vector3(0f, 3.5f, 0f);
                _beaconPillar.transform.localScale = new Vector3(0.35f, 3.5f, 0.35f);
                var col = _beaconPillar.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            else
            {
                _beaconPillar = existingBeacon.gameObject;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") 
                         ?? Shader.Find("Standard") 
                         ?? Shader.Find("Unlit/Color");
            
            Material pillarMat = new Material(shader);
            pillarMat.name = $"Helipad_{(helipadIndex == 0 ? "Alpha" : "Beta")}_PillarMat";
            pillarMat.color = themeColor;
            pillarMat.SetColor("_BaseColor", themeColor);
            pillarMat.SetColor("_EmissionColor", themeColor * 2.5f);
            pillarMat.EnableKeyword("_EMISSION");
            var rend = _beaconPillar.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = pillarMat;

            // 2. Đèn Spotlight rọi từ trên cao xuống
            Transform spotTr = transform.Find("Spotlight");
            if (spotTr == null)
            {
                GameObject spotGO = new GameObject("Spotlight");
                spotGO.transform.SetParent(transform, false);
                spotGO.transform.localPosition = new Vector3(0f, 8f, 0f);
                spotGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _beaconSpotlight = spotGO.AddComponent<Light>();
                _beaconSpotlight.type = LightType.Spot;
                _beaconSpotlight.range = 14f;
                _beaconSpotlight.spotAngle = 65f;
                _beaconSpotlight.color = themeColor;
                _beaconSpotlight.intensity = 3.5f;
            }
            else
            {
                _beaconSpotlight = spotTr.GetComponent<Light>();
            }

            // 3. Đèn PointLight phát sáng mặt đất
            Transform pointTr = transform.Find("PointLight");
            if (pointTr == null)
            {
                GameObject pointGO = new GameObject("PointLight");
                pointGO.transform.SetParent(transform, false);
                pointGO.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                _beaconPointLight = pointGO.AddComponent<Light>();
                _beaconPointLight.type = LightType.Point;
                _beaconPointLight.range = 10f;
                _beaconPointLight.color = themeColor;
                _beaconPointLight.intensity = 2.5f;
            }
            else
            {
                _beaconPointLight = pointTr.GetComponent<Light>();
            }

            // 4. Tạo Vùng Viền Ranh Giới Nhấp Nháy (LandingZonePerimeter - 4 Border Strips & 4 Corner Pylons)
            Transform perimTr = transform.Find("LandingZonePerimeter");
            if (perimTr == null)
            {
                _landingZonePerimeter = new GameObject("LandingZonePerimeter");
                _landingZonePerimeter.transform.SetParent(transform, false);
                _landingZonePerimeter.transform.localPosition = Vector3.zero;

                Material borderMat = new Material(shader);
                borderMat.name = $"Helipad_{(helipadIndex == 0 ? "Alpha" : "Beta")}_BorderMat";
                borderMat.color = themeColor;
                borderMat.SetColor("_BaseColor", themeColor);
                borderMat.SetColor("_EmissionColor", themeColor * 2.0f);
                borderMat.EnableKeyword("_EMISSION");

                float size = 3.8f;
                float thickness = 0.18f;
                float height = 0.04f;

                CreateBorderStrip("Border_N", new Vector3(0f, 0.03f, size), new Vector3(size * 2f, height, thickness), borderMat);
                CreateBorderStrip("Border_S", new Vector3(0f, 0.03f, -size), new Vector3(size * 2f, height, thickness), borderMat);
                CreateBorderStrip("Border_E", new Vector3(size, 0.03f, 0f), new Vector3(thickness, height, size * 2f), borderMat);
                CreateBorderStrip("Border_W", new Vector3(-size, 0.03f, 0f), new Vector3(thickness, height, size * 2f), borderMat);

                CreateCornerPylon("Corner_NE", new Vector3(size, 0.15f, size), borderMat);
                CreateCornerPylon("Corner_NW", new Vector3(-size, 0.15f, size), borderMat);
                CreateCornerPylon("Corner_SE", new Vector3(size, 0.15f, -size), borderMat);
                CreateCornerPylon("Corner_SW", new Vector3(-size, 0.15f, -size), borderMat);

                // Tâm bãi đáp Hologram
                GameObject decalGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                decalGO.name = "LandingDecal";
                decalGO.transform.SetParent(_landingZonePerimeter.transform, false);
                decalGO.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                decalGO.transform.localScale = new Vector3(2.4f, 0.02f, 2.4f);
                var decalCol = decalGO.GetComponent<Collider>();
                if (decalCol != null) Destroy(decalCol);
                var decalRend = decalGO.GetComponent<Renderer>();
                if (decalRend != null) decalRend.sharedMaterial = borderMat;
                _landingDecal = decalGO.transform;
            }
            else
            {
                _landingZonePerimeter = perimTr.gameObject;
                _landingDecal = perimTr.Find("LandingDecal");
                var renderers = _landingZonePerimeter.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    if (r != null)
                    {
                        _borderRenderers.Add(r);
                        if (!_borderMaterials.Contains(r.material))
                            _borderMaterials.Add(r.material);
                    }
                }
            }
        }

        private void CreateBorderStrip(string stripName, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = stripName;
            strip.transform.SetParent(_landingZonePerimeter.transform, false);
            strip.transform.localPosition = pos;
            strip.transform.localScale = scale;
            var col = strip.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = strip.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
                _borderRenderers.Add(rend);
                if (!_borderMaterials.Contains(rend.material)) _borderMaterials.Add(rend.material);
            }
        }

        private void CreateCornerPylon(string pylonName, Vector3 pos, Material mat)
        {
            GameObject pylon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylon.name = pylonName;
            pylon.transform.SetParent(_landingZonePerimeter.transform, false);
            pylon.transform.localPosition = pos;
            pylon.transform.localScale = new Vector3(0.25f, 0.3f, 0.25f);
            var col = pylon.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = pylon.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
                _borderRenderers.Add(rend);
                if (!_borderMaterials.Contains(rend.material)) _borderMaterials.Add(rend.material);
            }
        }

        private void ApplyBorderColor(Color col)
        {
            for (int i = 0; i < _borderMaterials.Count; i++)
            {
                var mat = _borderMaterials[i];
                if (mat != null)
                {
                    mat.color = col;
                    mat.SetColor("_BaseColor", col);
                    mat.SetColor("_EmissionColor", col * 2f);
                }
            }
        }

        private void Update()
        {
            var tm = TaskManager.Instance;
            if (tm == null || tm.CurrentAct != MatchAct.Evacuation)
            {
                SetVisualsActive(false);
                return;
            }

            bool isChosen = (tm.SelectedHelipadIndex == helipadIndex);
            bool isWaitingChoice = (tm.SelectedHelipadIndex == -1);

            if (!isChosen && !isWaitingChoice)
            {
                // Bãi khác đã được chọn -> Bãi này tắt hoàn toàn
                SetVisualsActive(false);
                _helicopterSfxPlayed = false;
                if (warningStrobeLight != null) warningStrobeLight.enabled = false;
                return;
            }

            SetVisualsActive(true);

            // Cập nhật hiệu ứng ánh sáng & viền nhấp nháy
            UpdateVisualEffects(tm, isChosen, isWaitingChoice);

            // Xử lý hiệu ứng âm thanh trực thăng hạ cánh khi mở 15s Boarding
            if (isChosen && tm.CurrentEvacState == EvacSubState.BoardingWindow && !_helicopterSfxPlayed)
            {
                _helicopterSfxPlayed = true;
                if (audioSource != null && sfxHelicopterArrival != null)
                {
                    audioSource.PlayOneShot(sfxHelicopterArrival, 1.0f);
                }
            }

            // Quét định kỳ trên Host (StateAuthority)
            if (isChosen && tm.Object != null && tm.Object.IsValid && tm.HasStateAuthority)
            {
                _scanTimer += Time.deltaTime;
                if (_scanTimer >= SCAN_INTERVAL)
                {
                    _scanTimer = 0f;
                    PerformZoneScan(tm);
                }
            }
        }

        private void UpdateVisualEffects(TaskManager tm, bool isChosen, bool isWaitingChoice)
        {
            Color baseColor = helipadIndex == 0 ? new Color(0f, 0.95f, 1f) : new Color(1f, 0.78f, 0.15f);

            if (isWaitingChoice)
            {
                // Chế độ chờ DCA chỉ định: Nhấp nháy thở nhẹ nhàng (Breathing glow)
                float breath = (Mathf.Sin(Time.time * 2.5f) + 1f) * 0.5f;
                Color standbyColor = Color.Lerp(baseColor * 0.35f, baseColor * 0.95f, breath);
                ApplyBorderColor(standbyColor);
                if (_beaconSpotlight != null) _beaconSpotlight.intensity = 1.5f * breath;
                if (_beaconPointLight != null) _beaconPointLight.intensity = 1.0f * breath;
                return;
            }

            // Bãi đáp ĐƯỢC CHỌN:
            if (tm.IsEvacContested)
            {
                // BỊ TRANH CHẤP: Chớp đỏ dồn dập (Red Alert 9Hz)
                bool strobeOn = (Mathf.Sin(Time.time * 18f) > 0f);
                Color alertColor = strobeOn ? new Color(1f, 0.1f, 0.1f) : new Color(0.15f, 0f, 0f);
                ApplyBorderColor(alertColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = Color.red;
                    _beaconSpotlight.intensity = strobeOn ? 4.5f : 0.5f;
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = Color.red;
                    _beaconPointLight.intensity = strobeOn ? 3.0f : 0.2f;
                }
            }
            else if (!tm.IsVaccineInZone)
            {
                // VẮC-XIN RƠI NGOÀI BÃI: Chớp cam cảnh báo (4Hz)
                bool strobeOn = (Mathf.Sin(Time.time * 8f) > 0f);
                Color warnColor = strobeOn ? new Color(1f, 0.5f, 0f) : new Color(0.2f, 0.1f, 0f);
                ApplyBorderColor(warnColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = new Color(1f, 0.6f, 0f);
                    _beaconSpotlight.intensity = strobeOn ? 3.5f : 1f;
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = new Color(1f, 0.6f, 0f);
                    _beaconPointLight.intensity = strobeOn ? 2.5f : 0.5f;
                }
            }
            else if (tm.CurrentEvacState == EvacSubState.BoardingWindow)
            {
                // LÊN TRỰC THĂNG: Chớp xung điện Cyber Cyan nhanh (6Hz)
                bool strobeOn = (Mathf.Sin(Time.time * 12f) > 0f);
                Color boardColor = strobeOn ? Color.white : new Color(0f, 0.95f, 1f);
                ApplyBorderColor(boardColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = boardColor;
                    _beaconSpotlight.intensity = strobeOn ? 5f : 2f;
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = boardColor;
                    _beaconPointLight.intensity = strobeOn ? 3.5f : 1.5f;
                }
            }
            else
            {
                // PHÒNG THỦ AN TOÀN: Sóng Neon mượt mà (Wave pulse)
                float pulse = (Mathf.Sin(Time.time * 4f) + 1f) * 0.5f;
                Color pulseColor = Color.Lerp(baseColor * 0.8f, baseColor * 1.8f, pulse);
                ApplyBorderColor(pulseColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = baseColor;
                    _beaconSpotlight.intensity = Mathf.Lerp(2.5f, 4.0f, pulse);
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = baseColor;
                    _beaconPointLight.intensity = Mathf.Lerp(1.8f, 3.0f, pulse);
                }
            }

            if (_landingDecal != null)
            {
                _landingDecal.Rotate(Vector3.up, 18f * Time.deltaTime, Space.Self);
            }
        }

        /// <summary>
        /// Kiểm tra xem một tọa độ thế giới có nằm trong vùng sơ tán hình tròn XZ hay không.
        /// Sử dụng khoảng cách bình phương XZ và dung sai chiều cao Y để tối ưu hiệu năng.
        /// </summary>
        public bool IsPositionInCircularZone(Vector3 worldPos)
        {
            Vector3 center = transform.position;
            // Kiểm tra dung sai chiều cao Y
            if (Mathf.Abs(worldPos.y - center.y) > zoneHeightTolerance)
            {
                return false;
            }

            float dx = worldPos.x - center.x;
            float dz = worldPos.z - center.z;
            return (dx * dx + dz * dz) <= (zoneRadius * zoneRadius);
        }

        private void PerformZoneScan(TaskManager tm)
        {
            bool vaccineFound = false;
            bool infectedFound = false;

            // 1. Quét tất cả PlayerState
            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in allPlayers)
            {
                if (ps == null || ps.gameObject == null || !ps.gameObject.activeInHierarchy) continue;

                if (IsPositionInCircularZone(ps.transform.position))
                {
                    // Phát hiện Infected còn sống trong bãi đáp -> Tranh chấp
                    if (ps.IsInfected && !ps.IsIncapacitated)
                    {
                        infectedFound = true;
                    }

                    // Phát hiện Survivor hoặc DCA đang giữ Vaccine
                    if ((ps.IsSurvivor || ps.IsDCA) && HasVaccineInInventory(ps))
                    {
                        vaccineFound = true;
                    }
                }
            }

            // 2. Nếu chưa thấy Vaccine trên người ai, quét xem Vaccine có bị rơi tự do trên sàn bãi đáp không
            if (!vaccineFound)
            {
                var allPickups = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
                foreach (var pickup in allPickups)
                {
                    if (pickup == null || !pickup.gameObject.activeInHierarchy) continue;
                    if (IsPositionInCircularZone(pickup.transform.position))
                    {
                        if (IsVaccineItemId(pickup.ItemId))
                        {
                            vaccineFound = true;
                            break;
                        }
                    }
                }
            }

            // Cập nhật lên TaskManager mạng
            tm.ReportVaccineInZone(vaccineFound);
            tm.ReportEvacContested(infectedFound);
        }

        public bool HasExtractableSurvivor()
        {
            bool hasSurvivorWithVaccine = false;
            bool hasGroundVaccine = false;
            bool hasLivingSurvivor = false;

            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in allPlayers)
            {
                if (ps != null && (ps.IsSurvivor || ps.IsDCA) && !ps.IsIncapacitated)
                {
                    if (IsPositionInCircularZone(ps.transform.position))
                    {
                        hasLivingSurvivor = true;
                        if (HasVaccineInInventory(ps))
                        {
                            hasSurvivorWithVaccine = true;
                            break;
                        }
                    }
                }
            }

            if (hasSurvivorWithVaccine) return true;

            // Nếu vaccine nằm trên mặt đất của bãi đáp và có ít nhất 1 Survivor sống đứng trong vùng tròn
            if (hasLivingSurvivor)
            {
                var allPickups = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
                foreach (var pickup in allPickups)
                {
                    if (pickup != null && IsPositionInCircularZone(pickup.transform.position))
                    {
                        if (IsVaccineItemId(pickup.ItemId))
                        {
                            hasGroundVaccine = true;
                            break;
                        }
                    }
                }
            }

            return hasLivingSurvivor && hasGroundVaccine;
        }

        /// <summary>
        /// Kiểm tra người chơi cụ thể (theo PlayerRef) có phải là Survivor còn sống và đứng trong vùng tròn hay không.
        /// </summary>
        public bool IsPlayerInZone(Fusion.PlayerRef targetPlayerRef)
        {
            if (targetPlayerRef == Fusion.PlayerRef.None) return false;

            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in allPlayers)
            {
                if (ps != null && ps.Object != null && ps.Object.IsValid)
                {
                    if (ps.Object.InputAuthority == targetPlayerRef)
                    {
                        if ((ps.IsSurvivor || ps.IsDCA) && !ps.IsIncapacitated && !ps.IsInfected)
                        {
                            return IsPositionInCircularZone(ps.transform.position);
                        }
                    }
                }
            }
            return false;
        }

        public static bool HasVaccineInInventory(PlayerState ps)
        {
            if (ps == null) return false;

            var inv = ps.GetComponent<InventoryManager>();
            if (inv == null || !inv.IsNetworkReady) return false;

            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                var item = inv.Items[i];
                if (!item.IsEmpty && IsVaccineItemId(item.ItemId.ToString()))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsVaccineItemId(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return string.Equals(itemId, "item_vaccine_fever", StringComparison.OrdinalIgnoreCase);
        }

        private void SetVisualsActive(bool active)
        {
            if (beaconVisual != null && beaconVisual.activeSelf != active)
                beaconVisual.SetActive(active);

            if (beaconLight != null && beaconLight.enabled != active)
                beaconLight.enabled = active;

            if (landingCircleVisual != null && landingCircleVisual.activeSelf != active)
                landingCircleVisual.SetActive(active);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = helipadIndex == 0 ? new Color(0f, 0.9f, 1f, 0.35f) : new Color(1f, 0.7f, 0.1f, 0.35f);
            Vector3 center = transform.position;
            // Vẽ vòng tròn đại diện bán kính XZ
            int segments = 36;
            Vector3 prevPoint = center + new Vector3(zoneRadius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle) * zoneRadius, 0f, Mathf.Sin(angle) * zoneRadius);
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }
        }
    }
}
