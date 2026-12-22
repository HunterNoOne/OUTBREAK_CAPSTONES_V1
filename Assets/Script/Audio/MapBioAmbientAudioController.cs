using UnityEngine;
using OUTBREAK.Core;
using Outbreak.Minimap;

namespace Outbreak.Audio
{
    /// <summary>
    /// Manages room-aware ambient audio crossfading and shared UI SFX playback for Map_bio_1_V4.
    /// Automatically resolves the active room via MinimapController and respects AudioSettingsController volume preferences.
    /// </summary>
    [DisallowMultipleComponent]
    public class MapBioAmbientAudioController : MonoBehaviour
    {
        public static MapBioAmbientAudioController Instance { get; private set; }

        [Header("Ambient Loops")]
        [SerializeField] private AudioClip ambLabHum;
        [SerializeField] private AudioClip ambGeneratorRoom;
        [SerializeField] private AudioClip ambQuarantineEerie;
        [SerializeField] private AudioClip ambOutdoorHelipadWind;

        [Header("Shared UI Clips")]
        [SerializeField] private AudioClip uiButtonClick;
        [SerializeField] private AudioClip uiButtonHover;
        [SerializeField] private AudioClip uiNotificationTask;
        [SerializeField] private AudioClip uiDangerWarning;

        [Header("Crossfade Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float baseAmbientVolume = 0.35f;
        [SerializeField] private float crossfadeDuration = 1.5f;
        [SerializeField] private float roomPollInterval = 0.35f;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private AudioSource _uiSource;
        private bool _usingA = true;
        private AudioClip _currentTargetClip;
        private float _fadeProgress = 1f;
        private float _pollTimer;
        private Camera _cachedCamera;

        public AudioClip UiButtonClick => uiButtonClick;
        public AudioClip UiButtonHover => uiButtonHover;
        public AudioClip UiNotificationTask => uiNotificationTask;
        public AudioClip UiDangerWarning => uiDangerWarning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sourceA = CreateAmbientSource("AmbientSource_A");
            _sourceB = CreateAmbientSource("AmbientSource_B");
            _uiSource = CreateUiSource("UIAudioSource");
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            AudioClip initialClip = ResolveAmbientClipForCurrentPosition();
            if (initialClip != null)
            {
                _currentTargetClip = initialClip;
                _sourceA.clip = initialClip;
                _sourceA.volume = GetTargetAmbientVolume();
                _sourceA.Play();
                _usingA = true;
                _fadeProgress = 1f;
            }
        }

        private void Update()
        {
            _pollTimer += Time.unscaledDeltaTime;
            if (_pollTimer >= roomPollInterval)
            {
                _pollTimer = 0f;
                AudioClip desired = ResolveAmbientClipForCurrentPosition();
                if (desired != null && desired != _currentTargetClip)
                {
                    CrossfadeTo(desired);
                }
            }

            UpdateCrossfade();
        }

        private AudioSource CreateAmbientSource(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private AudioSource CreateUiSource(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = PlayerPrefs.GetFloat(AudioSettingsController.PREF_SFX_VOLUME, AudioSettingsController.DEFAULT_VOLUME);
            return src;
        }

        private AudioClip ResolveAmbientClipForCurrentPosition()
        {
            if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
            {
                _cachedCamera = Camera.main;
            }
            Camera cam = _cachedCamera;
            if (cam != null && MinimapController.Instance != null)
            {
                string roomId = MinimapController.Instance.GetRoomIdFromPosition(cam.transform.position);
                if (!string.IsNullOrEmpty(roomId))
                {
                    return GetClipForRoomId(roomId);
                }
            }
            return ambLabHum;
        }

        private AudioClip GetClipForRoomId(string roomId)
        {
            string upper = roomId.ToUpperInvariant();
            if (upper.Contains("GEN_MAIN") || upper.Contains("GEN_AUX") || upper.Contains("GENERATOR"))
            {
                return ambGeneratorRoom != null ? ambGeneratorRoom : ambLabHum;
            }
            if (upper.Contains("QUARANTINE") || upper.Contains("SECRET_LAB") || upper.Contains("COLD"))
            {
                return ambQuarantineEerie != null ? ambQuarantineEerie : ambLabHum;
            }
            if (upper.Contains("POI_ALPHA") || upper.Contains("POI_BETA") || upper.Contains("HELIPAD"))
            {
                return ambOutdoorHelipadWind != null ? ambOutdoorHelipadWind : ambLabHum;
            }
            return ambLabHum;
        }

        private void CrossfadeTo(AudioClip nextClip)
        {
            _currentTargetClip = nextClip;
            _usingA = !_usingA;
            AudioSource incoming = _usingA ? _sourceA : _sourceB;
            incoming.clip = nextClip;
            incoming.volume = 0f;
            incoming.Play();
            _fadeProgress = 0f;
        }

        private void UpdateCrossfade()
        {
            float targetVol = GetTargetAmbientVolume();
            AudioSource active = _usingA ? _sourceA : _sourceB;
            AudioSource outgoing = _usingA ? _sourceB : _sourceA;

            if (_fadeProgress < 1f)
            {
                float step = crossfadeDuration > 0.01f ? Time.unscaledDeltaTime / crossfadeDuration : 1f;
                _fadeProgress = Mathf.Clamp01(_fadeProgress + step);
                if (active != null) active.volume = Mathf.Lerp(0f, targetVol, _fadeProgress);
                if (outgoing != null) outgoing.volume = Mathf.Lerp(targetVol, 0f, _fadeProgress);

                if (_fadeProgress >= 1f && outgoing != null && outgoing.isPlaying)
                {
                    outgoing.Stop();
                }
            }
            else if (active != null && active.isPlaying)
            {
                active.volume = targetVol;
            }
        }

        private float GetTargetAmbientVolume()
        {
            float musicPref = PlayerPrefs.GetFloat(AudioSettingsController.PREF_MUSIC_VOLUME, AudioSettingsController.DEFAULT_VOLUME);
            return Mathf.Clamp01(baseAmbientVolume * musicPref);
        }

        public static void PlayUI(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || Instance == null || Instance._uiSource == null) return;
            float sfxPref = PlayerPrefs.GetFloat(AudioSettingsController.PREF_SFX_VOLUME, AudioSettingsController.DEFAULT_VOLUME);
            Instance._uiSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * sfxPref));
        }

        public static void PlayButtonClick() => PlayUI(Instance != null ? Instance.uiButtonClick : null, 0.85f);
        public static void PlayButtonHover() => PlayUI(Instance != null ? Instance.uiButtonHover : null, 0.5f);
        public static void PlayTaskNotification() => PlayUI(Instance != null ? Instance.uiNotificationTask : null, 0.9f);
        public static void PlayDangerWarning() => PlayUI(Instance != null ? Instance.uiDangerWarning : null, 1f);
    }
}
