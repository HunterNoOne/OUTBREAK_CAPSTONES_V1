using UnityEngine;
using Fusion;
using Outbreak.Inventory;

namespace Outbreak.Player
{
    public class FlashlightController : NetworkBehaviour
    {
        [Header("Settings")]
        [SerializeField] private string flashlightItemId = "item_flashlight";

        [Header("Battery & Light Settings")]
        [SerializeField] private float _maxBattery = 100f;
#pragma warning disable CS0414
        [SerializeField] private float _drainRate = 0f;
        [SerializeField] private float _lowBatteryThreshold = 20f;
#pragma warning restore CS0414
        [SerializeField] private float _spotAngle = 55f;
        [SerializeField] private float _range = 25f;
        [SerializeField] private float _defaultIntensity = 2f;

        [Header("Audio Settings")]
#pragma warning disable CS0414
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _lowBatteryClip;
        [SerializeField] private float _warningInterval = 5f;
#pragma warning restore CS0414

        [Header("Light Stabilization (Chống rung lắc khi chạy)")]
        [Tooltip("Ổn định hướng chiếu sáng để không bị rung lắc theo animation vung tay")]
        [SerializeField] private bool _stabilizeLight = true;
        [Tooltip("Khóa góc xoay của ánh sáng theo hướng nhìn Camera (Local Player)")]
        [SerializeField] private bool _lockRotationToCamera = true;
        [Tooltip("Đưa vị trí nguồn sáng lên gần tầm nhìn camera (Local Player) để không bị thụt lùi ra sau thân khi chạy")]
        [SerializeField] private bool _stabilizePositionForLocal = true;
        [Tooltip("Offset vị trí nguồn sáng so với camera của Local Player (X: phải, Y: lên, Z: tới)")]
        [SerializeField] private Vector3 _localCameraOffset = new Vector3(0.18f, -0.12f, 0.2f);
        [Tooltip("Tốc độ xoay mượt theo camera. Đặt 0 để khóa cứng 100% không trễ (tâm sáng cố định giữa màn hình)")]
        [SerializeField] private float _smoothRotationSpeed = 0f;

        private PlayerController _player;
        private PlayerCamera _playerCamera;
        private InventoryManager _inventory;
        private HeldItemController _heldItem;

        private bool _isOn = false;
        private bool _hasFlashlight = false;
        private Light _currentLight = null;

        private float _currentBattery;
        
        private int _activeSlot = -1;
        private Transform _cachedHoldPoint = null;

        [Networked, OnChangedRender(nameof(OnFlashlightStateChanged))]
        public NetworkBool IsOnNetworked { get; set; }

        private void OnFlashlightStateChanged()
        {
            _isOn = IsOnNetworked;
            if (_currentLight != null)
                _currentLight.enabled = _isOn;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void Rpc_ToggleFlashlight(NetworkBool on)
        {
            IsOnNetworked = on;
        }

        private void Awake()
        {
            _player = GetComponentInParent<PlayerController>();
            _inventory = GetComponentInParent<InventoryManager>();
            _heldItem = GetComponentInParent<HeldItemController>();
            _playerCamera = GetComponentInParent<PlayerCamera>();
            if (_playerCamera == null)
                _playerCamera = GetComponent<PlayerCamera>();
        }

        private void LateUpdate()
        {
            StabilizeFlashlightBeam();
        }

        private void Update()
        {
            RefreshLightReference();

            if (_player == null || !_player.HasInputAuthority) return;

            bool hadFlashlight = _hasFlashlight;
            
            _activeSlot = -1;
            if (_inventory != null)
            {
                int sel = _inventory.SelectedSlotIndex;
                if (sel >= 0 && sel < InventoryManager.INVENTORY_SIZE)
                {
                    var selItem = _inventory.Items[sel];
                    if (!selItem.IsEmpty && selItem.ItemId.ToString() == flashlightItemId)
                    {
                        _activeSlot = sel;
                    }
                }
                
                if (_activeSlot == -1)
                {
                    _inventory.HasItem(flashlightItemId, out _activeSlot);
                }
            }

            _hasFlashlight = _activeSlot != -1;

            if (_hasFlashlight && !hadFlashlight)
            {
                _currentBattery = _inventory.Items[_activeSlot].Durability;
            }

            if (hadFlashlight && !_hasFlashlight)
                SetFlashlight(false);

            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame)
            {
                if (_hasFlashlight)
                {
                    SetFlashlight(!_isOn);
                }
            }

            HandleBattery();
        }

        private void HandleBattery()
        {
            if (!_isOn || !_hasFlashlight) return;

            _currentBattery = _maxBattery;

            if (_currentLight != null && Mathf.Abs(_currentLight.intensity - _defaultIntensity) > 0.01f)
            {
                _currentLight.intensity = _defaultIntensity;
            }
        }

        private void RefreshLightReference()
        {
            if (_heldItem == null) return;

            Transform holdPoint = _heldItem.itemHoldPoint;
            if (holdPoint == null) return;

            if (holdPoint == _cachedHoldPoint && _currentLight != null) return;
            _cachedHoldPoint = holdPoint;

            Light found = holdPoint.GetComponentInChildren<Light>();

            if (found != _currentLight)
            {
                _currentLight = found;
                if (_currentLight != null)
                {
                    _currentLight.type = LightType.Spot;
                    _currentLight.spotAngle = _spotAngle;
                    _currentLight.range = _range;
                    _currentLight.intensity = _defaultIntensity;
                    _currentLight.enabled = _isOn;
                }
            }
        }

        private void StabilizeFlashlightBeam()
        {
            if (!_stabilizeLight || _currentLight == null || !_isOn) return;

            if (_player != null && _player.HasInputAuthority)
            {
                if (_playerCamera == null)
                {
                    _playerCamera = _player.GetComponent<PlayerCamera>();
                    if (_playerCamera == null)
                        _playerCamera = _player.GetComponentInChildren<PlayerCamera>(true);
                }

                Camera cam = (_playerCamera != null && _playerCamera.Camera != null) ? _playerCamera.Camera : Camera.main;
                if (cam != null)
                {
                    if (_lockRotationToCamera)
                    {
                        Quaternion targetRot = cam.transform.rotation;
                        if (_smoothRotationSpeed > 0f)
                        {
                            _currentLight.transform.rotation = Quaternion.Slerp(_currentLight.transform.rotation, targetRot, Time.deltaTime * _smoothRotationSpeed);
                        }
                        else
                        {
                            _currentLight.transform.rotation = targetRot;
                        }
                    }

                    if (_stabilizePositionForLocal)
                    {
                        Vector3 targetPos = cam.transform.position +
                                            cam.transform.right * _localCameraOffset.x +
                                            cam.transform.up * _localCameraOffset.y +
                                            cam.transform.forward * _localCameraOffset.z;
                        _currentLight.transform.position = targetPos;
                    }
                }
            }
            else
            {
                Transform rootT = _player != null ? _player.transform : transform;
                _currentLight.transform.rotation = rootT.rotation;
            }
        }

        private void SetFlashlight(bool on)
        {
            _isOn = on;
            if (_currentLight != null)
                _currentLight.enabled = on;

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                    IsOnNetworked = on;
                else if (HasInputAuthority)
                    Rpc_ToggleFlashlight(on);
            }
        }

        public void RechargeBattery(float amount)
        {
            _currentBattery += amount;
            _currentBattery = Mathf.Clamp(_currentBattery, 0, _maxBattery);
            if (_inventory != null && _activeSlot != -1)
                _inventory.UpdateItemDurability(_activeSlot, _currentBattery);
        }
        
        public void RechargeBatteryFull()
        {
            _currentBattery = _maxBattery;
            if (_inventory != null && _activeSlot != -1)
                _inventory.UpdateItemDurability(_activeSlot, _currentBattery);
        }

        public bool IsFlashlightOn => _isOn;
        public bool HasFlashlight => _hasFlashlight;
        public float CurrentBattery => _currentBattery;
        public float MaxBattery => _maxBattery;
    }
}
