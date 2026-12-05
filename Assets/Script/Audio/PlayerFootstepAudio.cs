using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.Audio
{
    public class PlayerFootstepAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource footstepSource;
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private float walkStepDistance = 1.9f;
        [SerializeField] private float sprintStepDistance = 2.35f;
        [SerializeField] private float crawlStepDistance = 1.15f;
        [SerializeField] private float walkVolume = 0.85f;
        [SerializeField] private float sprintVolume = 1.0f;
        [SerializeField] private float crawlVolume = 0.45f;
        [SerializeField] private float sprintSpeedThreshold = 5.2f;
        [SerializeField] private float minMoveSpeed = 0.25f;

        private const float TeleportThreshold = 3f;
        private const float PitchMin = 0.93f;
        private const float PitchMax = 1.07f;

        private NetworkObject _networkObject;
        private PlayerState _playerState;
        private CharacterController _characterController;
        private Vector3 _lastPosition;
        private float _accumulatedDistance;
        private int _lastClipIndex = -1;
        private bool _hasLastPosition;

        private void Awake()
        {
            _networkObject = GetComponent<NetworkObject>();
            _playerState = GetComponent<PlayerState>();
            _characterController = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            _lastPosition = transform.position;
            _hasLastPosition = true;
            _accumulatedDistance = 0f;
        }

        private void Update()
        {
            if (footstepSource == null || footstepClips == null || footstepClips.Length == 0)
                return;

            Vector3 currentPos = transform.position;
            if (!_hasLastPosition)
            {
                _lastPosition = currentPos;
                _hasLastPosition = true;
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0.0001f)
                return;

            Vector3 delta = currentPos - _lastPosition;
            _lastPosition = currentPos;

            float horizontalDist = new Vector2(delta.x, delta.z).magnitude;
            if (horizontalDist > TeleportThreshold)
            {
                _accumulatedDistance = 0f;
                return;
            }

            if (_characterController != null && _characterController.enabled && !_characterController.isGrounded)
            {
                _accumulatedDistance = 0f;
                return;
            }

            float speed = horizontalDist / dt;
            if (speed < minMoveSpeed)
            {
                _accumulatedDistance = 0f;
                return;
            }

            bool isCrawling = _playerState != null
                && _playerState.Object != null
                && _playerState.Object.IsValid
                && _playerState.IsIncapacitated
                && !_playerState.IsInfected;

            bool isSprinting = !isCrawling && speed >= sprintSpeedThreshold;

            float stepDistance = isCrawling
                ? crawlStepDistance
                : isSprinting ? sprintStepDistance : walkStepDistance;

            _accumulatedDistance += horizontalDist;
            if (_accumulatedDistance < Mathf.Max(0.1f, stepDistance))
                return;

            _accumulatedDistance %= Mathf.Max(0.1f, stepDistance);

            float volume = isCrawling
                ? crawlVolume
                : isSprinting ? sprintVolume : walkVolume;

            PlayFootstep(volume);
        }

        private void PlayFootstep(float baseVolume)
        {
            float sfxVolume = PlayerPrefs.GetFloat(AudioSettingsController.PREF_SFX_VOLUME, 1f);
            float finalVolume = Mathf.Clamp01(baseVolume * sfxVolume);
            if (finalVolume <= 0.001f)
                return;

            bool isLocalPlayer = _networkObject != null && _networkObject.IsValid && _networkObject.HasInputAuthority;
            footstepSource.spatialBlend = isLocalPlayer ? 0.0f : 1.0f;

            AudioClip clip = PickClip();
            if (clip == null)
                return;

            footstepSource.pitch = Random.Range(PitchMin, PitchMax);
            footstepSource.PlayOneShot(clip, finalVolume);
        }

        private AudioClip PickClip()
        {
            int count = footstepClips.Length;
            if (count == 1)
                return footstepClips[0];

            int index = (_lastClipIndex + 1) % count;
            if (count > 2)
            {
                int candidate = Random.Range(0, count);
                if (candidate != _lastClipIndex)
                    index = candidate;
            }

            _lastClipIndex = index;
            return footstepClips[index];
        }
    }
}
