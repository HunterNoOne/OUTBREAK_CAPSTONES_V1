using System;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;

namespace OUTBREAK.Audio
{
    public class PlayerItemAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource itemAudioSource;
        [SerializeField] private AudioClip injectClip;
        [SerializeField] private AudioClip healClip;
        [SerializeField] private AudioClip pillsClip;
        [SerializeField] private AudioClip genericUseClip;
        [SerializeField] private float volume = 0.9f;

        private NetworkObject _networkObject;

        private void Awake()
        {
            _networkObject = GetComponent<NetworkObject>();
        }

        public void PlayForItem(string itemId)
        {
            if (itemAudioSource == null) return;

            AudioClip clip = ResolveClip(itemId);
            if (clip == null) return;

            float sfxVolume = PlayerPrefs.GetFloat(AudioSettingsController.PREF_SFX_VOLUME, 1f);
            float finalVolume = Mathf.Clamp01(volume * sfxVolume);
            if (finalVolume <= 0.001f) return;

            bool isLocalPlayer = _networkObject == null || !_networkObject.IsValid || _networkObject.HasInputAuthority;
            itemAudioSource.spatialBlend = isLocalPlayer ? 0.0f : 1.0f;
            itemAudioSource.pitch = 1.0f;
            itemAudioSource.PlayOneShot(clip, finalVolume);
        }

        private AudioClip ResolveClip(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return genericUseClip;

            if (ContainsAny(itemId, "vaccine", "adrenaline", "sedative", "syringe", "inject"))
                return injectClip != null ? injectClip : genericUseClip;

            if (ContainsAny(itemId, "medkit", "heal", "bandage"))
                return healClip != null ? healClip : genericUseClip;

            if (ContainsAny(itemId, "paracetamol", "vitamin", "pill"))
                return pillsClip != null ? pillsClip : genericUseClip;

            return genericUseClip;
        }

        private static bool ContainsAny(string value, params string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (value.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }
    }
}
